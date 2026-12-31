using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using Tl.Unity;
using Unity.Burst;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Profiling;

namespace RouteCostCapability
{
    public static unsafe class Bench
    {
        const ushort Cue=1;
        const int Warm=12;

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

        struct Identity
        {
            public Entity Actor, Owner, Found;
            public int Slot, Set;
            public ushort Timeline;
        }

        struct Pool
        {
            public long Used, Reserved, Unused;
        }

        sealed class Result
        {
            public Identity[] Map;
            public ulong Raw=14695981039346656037UL, Canonical=14695981039346656037UL;
            public long Managed;
            public Pool[] Pools=new Pool[4];
            public Result(int rows) { Map=new Identity[rows]; }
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

        static Pool Snapshot()
        {
            var p=new Pool { Used=Profiler.GetTotalAllocatedMemoryLong(),
                             Reserved=Profiler.GetTotalReservedMemoryLong(),
                             Unused=Profiler.GetTotalUnusedReservedMemoryLong() };
            Require(p.Used>0 && p.Reserved>0 && p.Unused>=0,"Unity allocator pool counters unavailable");
            return p;
        }

        static Identity IdentityOf(EntityManager em,Entity actor,Entity owner)
        {
            Require(actor!=Entity.Null && owner!=Entity.Null && em.Exists(actor) && em.Exists(owner),
                    "fixture entities unavailable");
            var picks=em.GetBuffer<TlPickedActor>(owner,true);
            var set=em.GetBuffer<TlTimelineSet>(owner,true);
            Require(picks.Length==1 && set.Length==1,"fixture pick/set count changed");
            var p=picks[0];
            Require(p.Found==actor && p.Slot==0 && p.Set==0 && set[0].Id==Cue,"fixture binding changed");
            return new Identity { Actor=actor,Owner=owner,Found=p.Found,Slot=p.Slot,Set=p.Set,Timeline=set[0].Id };
        }

        static bool Same(Identity a,Identity b) =>
            a.Actor==b.Actor && a.Owner==b.Owner && a.Found==b.Found &&
            a.Slot==b.Slot && a.Set==b.Set && a.Timeline==b.Timeline;

        static void FoldStop(ref ulong h,int ownerRow,int actorRow,int runCount,int live)
        {
            h=Fold(h,1); h=Fold(h,(uint)ownerRow); h=Fold(h,(uint)actorRow);
            h=Fold(h,(uint)runCount); h=Fold(h,(uint)live);
        }

        static void FoldPending(ref ulong h,int ownerRow,int actorRow,int runCount,int pendingCount,
                                in TlPickedRun run,in TimelineRequest pending)
        {
            h=Fold(h,2); h=Fold(h,(uint)ownerRow); h=Fold(h,(uint)actorRow);
            h=Fold(h,(uint)runCount); h=Fold(h,(uint)pendingCount); h=Fold(h,(uint)run.Pick);
            h=Fold(h,run.Timeline); h=Fold(h,run.OwnerKey);
            h=Fold(h,(uint)pending.Op); h=Fold(h,pending.Timeline); h=Fold(h,pending.At);
        }

        static void FoldLive(ref ulong h,int ownerRow,int actorRow,int runCount,
                             in TlPickedRun run,int live,int matches,ushort actualTimeline)
        {
            h=Fold(h,3); h=Fold(h,(uint)ownerRow); h=Fold(h,(uint)actorRow);
            h=Fold(h,(uint)runCount); h=Fold(h,(uint)run.Pick); h=Fold(h,run.Timeline);
            h=Fold(h,run.OwnerKey); h=Fold(h,(uint)live); h=Fold(h,(uint)matches);
            h=Fold(h,actualTimeline);
        }

        static Result Probe(Shape shape)
        {
            var selected=Selected(shape);
            var result=new Result(shape.Rows);
            global::Tl.LibraryTimeline* timelines=stackalloc global::Tl.LibraryTimeline[1];
            timelines[0]=new global::Tl.LibraryTimeline { Id=Cue,Loop=1,Duration=200000,Channel=0 };
            using(var world=new World("picked-route-allocator-capability"))
            {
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
                var actorRows=new Dictionary<Entity,int>(shape.Rows);
                var ownerRows=new Dictionary<Entity,int>(shape.Rows);
                var identities=new HashSet<Entity>();
                for(int i=0;i<shape.Rows;i++)
                {
                    var m=IdentityOf(em,actors[i],owners[i]);
                    Require(identities.Add(m.Actor) && identities.Add(m.Owner),"nonunique fixture identity");
                    actorRows.Add(m.Actor,i); ownerRows.Add(m.Owner,i);
                    result.Map[i]=m;
                }
                var pick=world.CreateSystem<TlPickRequestSystem>();
                var requests=world.CreateSystem<TimelineRequestSystem>();
                var advance=world.CreateSystem<TimelineAdvanceSystem>();
                void Pick(){ pick.Update(world.Unmanaged); em.CompleteAllTrackedJobs(); }
                void Apply(){ requests.Update(world.Unmanaged); advance.Update(world.Unmanaged); em.CompleteAllTrackedJobs(); }
                Pick(); Apply();
                for(int i=0;i<actors.Length;i++)
                    Require(Live(em,actors[i])==1 && HasKey(em,actors[i],Preferred(owners[i],keys[i])),"initial preferred route mismatch");
                for(int round=-Warm;round<shape.Rounds;round++)
                {
                    if(round==0) { _=GC.GetAllocatedBytesForCurrentThread(); result.Pools[0]=Snapshot(); }
                    if(round>=0) result.Canonical=Fold(result.Canonical,(uint)round);
                    foreach(int i in selected)
                        em.GetBuffer<TimelineRequest>(owners[i],false).Add(TimelineRequest.StopInstance(-1,keys[i]));
                    Pick(); Apply();
                    foreach(int i in selected)
                    {
                        int live=Live(em,actors[i]);
                        int runs=em.GetBuffer<TlPickedRun>(owners[i],true).Length;
                        Require(live==0 && runs==0,"ordinary owner stop failed");
                        if(round>=0) FoldStop(ref result.Canonical,ownerRows[owners[i]],actorRows[actors[i]],runs,live);
                    }
                    foreach(int i in selected)
                    {
                        keys[i]++;
                        em.GetBuffer<TimelineRequest>(owners[i],false).Add(TimelineRequest.Start(-1,Cue,0,keys[i]));
                    }
                    if(round<0) Pick();
                    else
                    {
                        long before=GC.GetAllocatedBytesForCurrentThread();
                        Pick();
                        long managed=GC.GetAllocatedBytesForCurrentThread()-before;
                        Require(managed==0,"managed allocation during ordinary warmed Pick");
                        result.Managed+=managed;
                    }
                    foreach(int i in selected)
                    {
                        var runs=em.GetBuffer<TlPickedRun>(owners[i],true);
                        var pending=em.GetBuffer<TimelineRequest>(actors[i],true);
                        var preferred=Preferred(owners[i],keys[i]);
                        Require(runs.Length==1 && pending.Length==1 &&
                            runs[0].Actor==actors[i] && runs[0].OwnerKey==keys[i] && runs[0].Key==preferred &&
                            runs[0].Pick==0 && runs[0].Timeline==Cue &&
                            pending[0].Op==global::Tl.RequestOp.Start && pending[0].Timeline==Cue &&
                            pending[0].InstanceKey==preferred && pending[0].At==0,"ordinary forwarded route mismatch");
                        if(round>=0)
                        {
                            result.Raw=Fold(result.Raw,(uint)actors[i].Index);
                            result.Raw=Fold(result.Raw,(uint)actors[i].Version);
                            result.Raw=Fold(result.Raw,(uint)owners[i].Index);
                            result.Raw=Fold(result.Raw,(uint)owners[i].Version);
                            result.Raw=Fold(result.Raw,keys[i]); result.Raw=Fold(result.Raw,preferred);
                            FoldPending(ref result.Canonical,ownerRows[owners[i]],actorRows[runs[0].Actor],
                                        runs.Length,pending.Length,runs[0],pending[0]);
                        }
                    }
                    Apply();
                    for(int i=0;i<actors.Length;i++)
                    {
                        int live=Live(em,actors[i]);
                        var preferred=Preferred(owners[i],keys[i]);
                        Require(live==1 && HasKey(em,actors[i],preferred),"ordinary live route mismatch");
                        var runs=em.GetBuffer<TlPickedRun>(owners[i],true);
                        Require(runs.Length==1 && runs[0].Actor==actors[i] && runs[0].OwnerKey==keys[i] &&
                                runs[0].Pick==0 && runs[0].Timeline==Cue && runs[0].Key==preferred,
                                "ordinary owner route mismatch");
                        var slots=em.GetBuffer<Playback>(actors[i],true);
                        int matches=0; ushort actualTimeline=0;
                        foreach(var side in em.GetBuffer<PlaybackSideState>(actors[i],true))
                            if(side.InstanceKey==runs[0].Key && side.Slot<slots.Length &&
                               slots[side.Slot].Timeline==Cue &&
                               (slots[side.Slot].Flags&global::Tl.PlaybackFlags.Stopping)==0)
                            { matches++; actualTimeline=slots[side.Slot].Timeline; }
                        Require(matches==1 && actualTimeline==Cue,"ordinary side membership mismatch");
                        if(round>=0)
                        {
                            result.Raw=Fold(result.Raw,1u);
                            FoldLive(ref result.Canonical,ownerRows[owners[i]],actorRows[runs[0].Actor],
                                     runs.Length,runs[0],live,matches,actualTimeline);
                        }
                    }
                    if(round+1==shape.Rounds/2) result.Pools[1]=Snapshot();
                    if(round+1==shape.Rounds) result.Pools[2]=Snapshot();
                }
                for(int i=0;i<shape.Rows;i++)
                    Require(Same(result.Map[i],IdentityOf(em,actors[i],owners[i])),"fixture identity changed");
                em.CompleteAllTrackedJobs();
            }
            result.Pools[3]=Snapshot();
            return result;
        }

        public static void Run()
        {
            Require(Arg("-routeCapabilityResolver")=="67985c9b6cc96f0f3194c1d8e2ace41979c6666a","wrong stock resolver");
            Require(Application.unityVersion=="7000.0.0b2","wrong Unity editor");
            Require(BurstCompiler.IsEnabled,"Burst is not enabled");
            BurstCompiler.Options.EnableBurstCompileSynchronously=true;
            BurstCompiler.Options.EnableBurstSafetyChecks=false;
            Unity.Jobs.LowLevel.Unsafe.JobsUtility.JobDebuggerEnabled=false;
            NativeLeakDetection.Mode=NativeLeakDetectionMode.Disabled;
            using var writer=new StreamWriter(new FileStream(Arg("-routeCapabilityOut"),FileMode.CreateNew,FileAccess.Write));
            Row(writer,$"ENV method=session-memory-capability-v1 arm=stock resolver={Arg("-routeCapabilityResolver")} unity={Application.unityVersion} burst={BurstCompiler.IsEnabled} safety={BurstCompiler.Options.EnableBurstSafetyChecks} jobDebugger={Unity.Jobs.LowLevel.Unsafe.JobsUtility.JobDebuggerEnabled} leaks={NativeLeakDetection.Mode} workers={Unity.Jobs.LowLevel.Unsafe.JobsUtility.JobWorkerCount} warm={Warm} runtime64={Encode(RuntimeInformation.FrameworkDescription)} cpu64={Encode(SystemInfo.processorType)} processors={SystemInfo.processorCount} envProcessors={Environment.ProcessorCount} architecture={RuntimeInformation.ProcessArchitecture} pointerBytes={IntPtr.Size}");
            AssemblyIdentity(writer,"product",typeof(TlPickRequestSystem));
            AssemblyIdentity(writer,"bench",typeof(Bench));
            var start=Snapshot();
            Row(writer,$"SESSION used={start.Used} reserved={start.Reserved} unused={start.Unused}");
            for(int pass=1;pass<=2;pass++)
            {
                foreach(var shape in Shapes)
                {
                    var result=Probe(shape);
                    Row(writer,$"PROBE pass={pass} shape={shape.Name} rows={shape.Rows} changed={Selected(shape).Length} rounds={shape.Rounds} raw={result.Raw:X16} canonical={result.Canonical:X16} managed={result.Managed}");
                    for(int i=0;i<result.Map.Length;i++)
                    {
                        var m=result.Map[i];
                        Row(writer,$"MAP row={i} ai={m.Actor.Index} av={m.Actor.Version} oi={m.Owner.Index} ov={m.Owner.Version} fi={m.Found.Index} fv={m.Found.Version} slot={m.Slot} set={m.Set} timeline={m.Timeline}");
                    }
                    for(int i=0;i<result.Pools.Length;i++)
                    {
                        var p=result.Pools[i];
                        Row(writer,$"POOL position={i} used={p.Used} reserved={p.Reserved} unused={p.Unused}");
                    }
                }
            }
            writer.WriteLine("COMPLETE_CAPABILITY"); writer.Flush();
        }
    }
}
