using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using Tl.Unity;
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Jobs;
using Unity.Mathematics;
using Unity.Profiling;
using Unity.Profiling.LowLevel.Unsafe;
using UnityEngine;
using UnityEngine.Profiling;

namespace RouteCost
{
    public static unsafe class Bench
    {
        const ushort Cue = 1;
        const int Warm = 12;
        const int RecorderCapacity = 65536;

        [StructLayout(LayoutKind.Sequential)]
        struct Timespec { public long Seconds, Nanoseconds; }

        [DllImport("libc", SetLastError=true)]
        static extern int clock_gettime(int clock, out Timespec value);

        struct Shape
        {
            public string Name;
            public int Rows, Rounds, Selection;
            public Shape(string name, int rows, int rounds, int selection)
            { Name=name; Rows=rows; Rounds=rounds; Selection=selection; }
        }

        static readonly Shape[] Shapes = {
            new Shape("dense32", 32, 128, 0),
            new Shape("dense256", 256, 64, 0),
            new Shape("dense1024", 1024, 32, 0),
            new Shape("sparse1", 1024, 32, 1),
            new Shape("sparse2-adjacent", 1024, 32, 2),
            new Shape("sparse2-far", 1024, 32, 3)
        };

        sealed class Result
        {
            public ulong Digest;
            public long[] Cpu, Wall, Managed, Calls, MarkerNs;
            public long UsedBefore, UsedAfter, ReservedBefore, ReservedAfter;
            public Result(int rounds)
            {
                Cpu=new long[rounds]; Wall=new long[rounds]; Managed=new long[rounds];
                Calls=new long[rounds]; MarkerNs=new long[rounds];
            }
        }

        static void Require(bool ok, string message)
        {
            if (!ok) throw new InvalidOperationException(message);
        }

        static string Arg(string name)
        {
            var args=Environment.GetCommandLineArgs();
            var i=Array.IndexOf(args,name);
            Require(i>=0 && i+1<args.Length,"missing argument "+name);
            return args[i+1];
        }

        static void Row(TextWriter writer, FormattableString text)
        {
            writer.WriteLine(text.ToString(CultureInfo.InvariantCulture));
            writer.Flush();
        }

        static string Encode(string value) => Convert.ToBase64String(Encoding.UTF8.GetBytes(value));

        static void AssemblyIdentity(TextWriter writer,string kind,Type type)
        {
            var path=Path.GetFullPath(type.Assembly.Location);
            Require(File.Exists(path),"loaded assembly path unavailable");
            using var stream=File.OpenRead(path);
            using var sha=SHA256.Create();
            string hash=BitConverter.ToString(sha.ComputeHash(stream)).Replace("-","").ToLowerInvariant();
            Row(writer,$"ASSEMBLY kind={kind} path64={Encode(path)} sha256={hash}");
        }

        static long Cpu()
        {
            Require(clock_gettime(3,out var time)==0,"CLOCK_THREAD_CPUTIME_ID unavailable");
            return checked(time.Seconds*1000000000L+time.Nanoseconds);
        }

        static ulong Fold(ulong h,uint value) => unchecked((h^value)*1099511628211UL);

        static uint Preferred(Entity owner,uint key) =>
            math.max(1u, math.hash(new uint4((uint)owner.Index,(uint)owner.Version,0u,key)));

        static int Live(EntityManager em,Entity actor)
        {
            int count=0;
            foreach(var p in em.GetBuffer<Playback>(actor,true))
                if(p.Timeline==Cue && (p.Flags&global::Tl.PlaybackFlags.Stopping)==0) count++;
            return count;
        }

        static bool HasKey(EntityManager em,Entity actor,uint key)
        {
            var slots=em.GetBuffer<Playback>(actor,true);
            foreach(var side in em.GetBuffer<PlaybackSideState>(actor,true))
                if(side.InstanceKey==key && side.Slot<slots.Length &&
                    slots[side.Slot].Timeline==Cue &&
                    (slots[side.Slot].Flags&global::Tl.PlaybackFlags.Stopping)==0) return true;
            return false;
        }

        static int[] Selected(Shape shape)
        {
            if(shape.Selection==1) return new[]{0};
            if(shape.Selection==2) return new[]{0,1};
            if(shape.Selection==3) return new[]{0,shape.Rows-1};
            var all=new int[shape.Rows];
            for(int i=0;i<all.Length;i++) all[i]=i;
            return all;
        }

        static void Capture(ref ProfilerRecorder recorder,out long count,out long ns)
        {
            Require(recorder.Valid && !recorder.IsRunning && !recorder.WrappedAround &&
                recorder.Count<recorder.Capacity,"native allocation marker samples incomplete");
            count=0; ns=0;
            for(int i=0;i<recorder.Count;i++)
            {
                var sample=recorder.GetSample(i);
                Require(sample.Count>0 && sample.Value>=0,"invalid allocation marker sample");
                count=checked(count+sample.Count);
                ns=checked(ns+sample.Value);
            }
        }

        static Result Measure(Shape shape,bool allocation,ref ProfilerRecorder recorder)
        {
            var selected=Selected(shape);
            var result=new Result(shape.Rounds);
            global::Tl.LibraryTimeline* timelines=stackalloc global::Tl.LibraryTimeline[1];
            timelines[0]=new global::Tl.LibraryTimeline { Id=Cue,Loop=1,Duration=200000,Channel=0 };
            using var world=new World("picked-route-cost");
            var em=world.EntityManager;
            var lib=em.CreateEntity();
            em.AddComponentData(lib,new TimelineLibrary { View=new global::Tl.LibraryView { Version=1,TimelineCount=1,Timelines=timelines } });
            em.AddComponentData(lib,new TimelineStep { Forward=true });
            var actors=new Entity[shape.Rows]; var owners=new Entity[shape.Rows]; var keys=new uint[shape.Rows];
            for(int i=0;i<shape.Rows;i++)
            {
                actors[i]=em.CreateEntity(typeof(TimelineRequest),typeof(Playback),typeof(PlaybackSideState),typeof(TimelinePlaying));
                em.SetComponentEnabled<TimelinePlaying>(actors[i],false);
                owners[i]=em.CreateEntity(typeof(TimelineRequest),typeof(Playback),typeof(PlaybackSideState),typeof(TlPickedActor),typeof(TlTimelineSet),typeof(TlPickedRun));
                em.GetBuffer<TlTimelineSet>(owners[i],false).Add(new TlTimelineSet { Id=Cue });
                em.GetBuffer<TlPickedActor>(owners[i],false).Add(new TlPickedActor { Found=actors[i],Slot=0,Set=0 });
                keys[i]=1;
                em.GetBuffer<TimelineRequest>(owners[i],false).Add(TimelineRequest.Start(-1,Cue,0,keys[i]));
            }
            var pick=world.CreateSystem<TlPickRequestSystem>();
            var requests=world.CreateSystem<TimelineRequestSystem>();
            var advance=world.CreateSystem<TimelineAdvanceSystem>();
            void Pick(){ pick.Update(world.Unmanaged); em.CompleteAllTrackedJobs(); }
            void Apply(){ requests.Update(world.Unmanaged); advance.Update(world.Unmanaged); em.CompleteAllTrackedJobs(); }
            Pick(); Apply();
            for(int i=0;i<actors.Length;i++)
                Require(Live(em,actors[i])==1 && HasKey(em,actors[i],Preferred(owners[i],keys[i])),"initial preferred route mismatch");

            ulong digest=14695981039346656037UL;
            for(int round=-Warm;round<shape.Rounds;round++)
            {
                if(round==0)
                {
                    if(allocation)
                    {
                        result.UsedBefore=Profiler.GetTotalAllocatedMemoryLong();
                        result.ReservedBefore=Profiler.GetTotalReservedMemoryLong();
                        Require(result.UsedBefore>0 && result.ReservedBefore>0,"Unity allocator pool counters unavailable");
                    }
                    else { _=Cpu(); _=Stopwatch.GetTimestamp(); _=GC.GetAllocatedBytesForCurrentThread(); }
                }
                foreach(int i in selected)
                    em.GetBuffer<TimelineRequest>(owners[i],false).Add(TimelineRequest.StopInstance(-1,keys[i]));
                Pick(); Apply();
                foreach(int i in selected) Require(Live(em,actors[i])==0,"ordinary owner stop failed");
                foreach(int i in selected)
                {
                    keys[i]++;
                    em.GetBuffer<TimelineRequest>(owners[i],false).Add(TimelineRequest.Start(-1,Cue,0,keys[i]));
                }
                if(round<0) Pick();
                else if(allocation)
                {
                    recorder.Reset(); recorder.Start();
                    Require(recorder.IsRunning,"allocation recorder did not start");
                    Pick();
                    recorder.Stop();
                    Capture(ref recorder,out result.Calls[round],out result.MarkerNs[round]);
                }
                else
                {
                    long a=GC.GetAllocatedBytesForCurrentThread(), c=Cpu(), w=Stopwatch.GetTimestamp();
                    Pick();
                    long endW=Stopwatch.GetTimestamp(), endC=Cpu(), endA=GC.GetAllocatedBytesForCurrentThread();
                    result.Cpu[round]=endC-c; result.Wall[round]=endW-w; result.Managed[round]=endA-a;
                    Require(result.Cpu[round]>0 && result.Wall[round]>0 && result.Managed[round]>=0,"invalid timing sample");
                }
                foreach(int i in selected)
                {
                    var runs=em.GetBuffer<TlPickedRun>(owners[i],true);
                    var pending=em.GetBuffer<TimelineRequest>(actors[i],true);
                    var preferred=Preferred(owners[i],keys[i]);
                    Require(runs.Length==1 && pending.Length==1 &&
                        runs[0].Actor==actors[i] && runs[0].OwnerKey==keys[i] && runs[0].Key==preferred &&
                        pending[0].Op==global::Tl.RequestOp.Start && pending[0].Timeline==Cue &&
                        pending[0].InstanceKey==preferred,"ordinary forwarded route mismatch");
                    if(round>=0)
                    {
                        digest=Fold(digest,(uint)actors[i].Index);
                        digest=Fold(digest,(uint)actors[i].Version);
                        digest=Fold(digest,(uint)owners[i].Index);
                        digest=Fold(digest,(uint)owners[i].Version);
                        digest=Fold(digest,keys[i]); digest=Fold(digest,preferred);
                    }
                }
                Apply();
                for(int i=0;i<actors.Length;i++)
                {
                    Require(Live(em,actors[i])==1 && HasKey(em,actors[i],Preferred(owners[i],keys[i])),"ordinary live route mismatch");
                    if(round>=0) digest=Fold(digest,1u);
                }
            }
            if(allocation)
            {
                result.UsedAfter=Profiler.GetTotalAllocatedMemoryLong();
                result.ReservedAfter=Profiler.GetTotalReservedMemoryLong();
                Require(result.UsedAfter>0 && result.ReservedAfter>0,"Unity allocator pool counters unavailable");
            }
            result.Digest=digest;
            return result;
        }

        static long Total(long[] values)
        {
            long sum=0;
            foreach(var value in values) sum=checked(sum+value);
            return sum;
        }

        [BurstCompile]
        struct AllocationControl : IJob
        {
            public int Number;
            public NativeArray<ulong> Sink;
            public void Execute()
            {
                for(int i=0;i<Number;i++)
                {
                    var cell=new NativeArray<ulong>(1,Allocator.TempJob);
                    cell[0]=(ulong)(i+1);
                    Sink[0]+=cell[0];
                    cell.Dispose();
                }
            }
        }

        static long Calibrate(ref ProfilerRecorder recorder,NativeArray<ulong> sink,int number)
        {
            sink[0]=0;
            new AllocationControl { Number=number,Sink=sink }.Run();
            sink[0]=0;
            recorder.Reset(); recorder.Start();
            Require(recorder.IsRunning,"calibration recorder did not start");
            new AllocationControl { Number=number,Sink=sink }.Run();
            recorder.Stop();
            Capture(ref recorder,out long count,out _);
            Require(sink[0]==(ulong)(number*(number+1)/2),"allocation calibration result mismatch");
            return count;
        }

        static ProfilerRecorder CreateRecorder(TextWriter writer)
        {
            var available=new List<ProfilerRecorderHandle>();
            ProfilerRecorderHandle.GetAvailable(available);
            var found=default(ProfilerRecorderHandle);
            int matches=0;
            foreach(var handle in available)
            {
                var desc=ProfilerRecorderHandle.GetDescription(handle);
                if(desc.Name=="UnsafeUtility.Malloc"){found=handle;matches++;}
            }
            Require(matches==1 && found.Valid,"exact UnsafeUtility.Malloc marker unavailable or ambiguous");
            var description=ProfilerRecorderHandle.GetDescription(found);
            Require(description.UnitType.ToString()=="TimeNanoseconds","allocation marker has unexpected units");
            Row(writer,$"MARKER name={description.Name} unit={description.UnitType} data={description.DataType} scope=main-thread category={(ushort)description.Category} flags={(uint)description.Flags}");
            var recorder=new ProfilerRecorder(found,RecorderCapacity,ProfilerRecorderOptions.CollectOnlyOnCurrentThread);
            if(!recorder.Valid) { recorder.Dispose(); throw new InvalidOperationException("native allocation recorder unavailable"); }
            return recorder;
        }

        public static void Run()
        {
            var arm=Arg("-routeCostArm");
            Require(arm=="stock" || arm=="shared" || arm=="cached","unknown arm");
            int rep=int.Parse(Arg("-routeCostRep"),CultureInfo.InvariantCulture);
            Require(rep>=1 && rep<=5,"invalid replicate");
            var sha=Arg("-routeCostResolver");
            Require(sha.Length==40,"invalid resolver identity");
            var output=Arg("-routeCostOut");
            using var writer=new StreamWriter(new FileStream(output,FileMode.CreateNew,FileAccess.Write));
            Require(Application.unityVersion=="7000.0.0b2","wrong Unity editor");
            Require(BurstCompiler.IsEnabled,"Burst is not enabled");
            BurstCompiler.Options.EnableBurstCompileSynchronously=true;
            BurstCompiler.Options.EnableBurstSafetyChecks=false;
            Unity.Jobs.LowLevel.Unsafe.JobsUtility.JobDebuggerEnabled=false;
            NativeLeakDetection.Mode=NativeLeakDetectionMode.Disabled;
            Row(writer,$"ENV arm={arm} rep={rep} resolver={sha} unity={Application.unityVersion} burst={BurstCompiler.IsEnabled} safety={BurstCompiler.Options.EnableBurstSafetyChecks} jobDebugger={Unity.Jobs.LowLevel.Unsafe.JobsUtility.JobDebuggerEnabled} leaks={NativeLeakDetection.Mode} workers={Unity.Jobs.LowLevel.Unsafe.JobsUtility.JobWorkerCount} frequency={Stopwatch.Frequency} warm={Warm} runtime64={Encode(RuntimeInformation.FrameworkDescription)} cpu64={Encode(SystemInfo.processorType)} processors={SystemInfo.processorCount} envProcessors={Environment.ProcessorCount} architecture={RuntimeInformation.ProcessArchitecture} pointerBytes={IntPtr.Size}");
            AssemblyIdentity(writer,"product",typeof(TlPickRequestSystem));
            AssemblyIdentity(writer,"bench",typeof(Bench));
            var timed=new ulong[Shapes.Length];
            var unused=default(ProfilerRecorder);
            for(int i=0;i<Shapes.Length;i++)
            {
                var shape=Shapes[i]; var result=Measure(shape,false,ref unused);
                timed[i]=result.Digest;
                int changed=Selected(shape).Length;
                Row(writer,$"TIME shape={shape.Name} rows={shape.Rows} changed={changed} rounds={shape.Rounds} starts={changed*shape.Rounds} digest={result.Digest:X16} cpu_ns={Total(result.Cpu)} wall_ticks={Total(result.Wall)} managed_bytes={Total(result.Managed)}");
                for(int j=0;j<shape.Rounds;j++)
                    Row(writer,$"SAMPLE shape={shape.Name} i={j} cpu_ns={result.Cpu[j]} wall_ticks={result.Wall[j]} managed_bytes={result.Managed[j]}");
                Require(Total(result.Managed)==0,"managed allocation during timed ordinary Pick");
            }

            var recorder=CreateRecorder(writer);
            try
            {
                using var sink=new NativeArray<ulong>(1,Allocator.TempJob);
                long zero=Calibrate(ref recorder,sink,0), one=Calibrate(ref recorder,sink,1), four=Calibrate(ref recorder,sink,4);
                Row(writer,$"CAL zero={zero} one={one} four={four}");
                Require(one>zero && four-zero==4*(one-zero),"native allocation recorder calibration failed");
                for(int i=0;i<Shapes.Length;i++)
                {
                    var shape=Shapes[i]; var result=Measure(shape,true,ref recorder);
                    Row(writer,$"ALLOC shape={shape.Name} rounds={shape.Rounds} digest={result.Digest:X16} calls={Total(result.Calls)} marker_ns={Total(result.MarkerNs)} pool_used_before={result.UsedBefore} pool_used_after={result.UsedAfter} pool_reserved_before={result.ReservedBefore} pool_reserved_after={result.ReservedAfter}");
                    for(int j=0;j<shape.Rounds;j++)
                        Row(writer,$"ASAMPLE shape={shape.Name} i={j} calls={result.Calls[j]} marker_ns={result.MarkerNs[j]}");
                    Require(result.Digest==timed[i],"allocation/timing output differs");
                }
            }
            finally { recorder.Dispose(); }
            writer.WriteLine("COMPLETE"); writer.Flush();
        }
    }
}
