using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;

namespace StandIn
{
    public static class Threads
    {
        [ThreadStatic] public static int Index;
        public static readonly int Count = int.TryParse(Environment.GetEnvironmentVariable("STANDIN_THREADS"), out var n) && n > 0 ? n : 4;
        static readonly int Shuffle = int.TryParse(Environment.GetEnvironmentVariable("STANDIN_SHUFFLE"), out var n) ? n : 0;
        public static bool Shuffled => Shuffle != 0;
        static uint state = (uint)Shuffle | 1;
        public static uint Next()
        {
            state ^= state << 13;
            state ^= state >> 17;
            state ^= state << 5;
            return state;
        }
    }

    static unsafe class ThreadIndexOf<T> where T : struct
    {
        struct Container
        {
            public int Offset;
            public int Safety;
            public bool Required, ReadOnly, Off;
            public string Name;
        }

        static readonly List<int> Threads = new List<int>();
        static readonly List<Container> Containers = new List<Container>();
        static readonly int[] Offsets;
        static readonly Container[] Checks;

        static ThreadIndexOf()
        {
            Find(typeof(T), 0, "", false, false);
            Offsets = Threads.ToArray();
            Checks = Containers.ToArray();
        }

        static int SafetyIn(Type type)
        {
            foreach (var field in type.GetFields(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public))
                if (field.FieldType == typeof(Safety)) return Fields.OffsetOf(field);
            return -1;
        }

        static void Find(Type type, int at, string path, bool off, bool readOnly)
        {
            foreach (var field in type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
            {
                var inner = field.FieldType;
                if (inner == typeof(int) && field.IsDefined(typeof(NativeSetThreadIndexAttribute), false)) Threads.Add(at + Fields.OffsetOf(field));
                if (!inner.IsValueType || inner.IsPrimitive || inner.IsEnum || inner.IsPointer || inner == type) continue;
                var offset = at + Fields.OffsetOf(field);
                var skip = off || field.IsDefined(typeof(NativeDisableContainerSafetyRestrictionAttribute), false);
                var reads = readOnly || field.IsDefined(typeof(ReadOnlyAttribute), false);
                var name = path + field.Name;
                var root = inner;
                while (root.DeclaringType != null) root = root.DeclaringType;
                var simple = root.Name;
                if (root.Namespace == "Unity.Entities" && (simple.Contains("TypeHandle") || simple.Contains("Lookup")) || root.Namespace == "Unity.Collections" && simple.StartsWith("Native", StringComparison.Ordinal))
                {
                    var safety = SafetyIn(inner);
                    var required = !simple.StartsWith("BufferTypeHandle", StringComparison.Ordinal) && !simple.StartsWith("DynamicComponentTypeHandle", StringComparison.Ordinal) && !simple.StartsWith("SharedComponentTypeHandle", StringComparison.Ordinal) && !simple.StartsWith("NativeSlice", StringComparison.Ordinal);
                    Containers.Add(new Container { Offset = offset, Safety = safety < 0 ? -1 : offset + safety, Required = required, ReadOnly = reads, Off = skip, Name = "[" + inner.Namespace + "." + inner.Name + "] " + typeof(T).Name + "." + name });
                    continue;
                }
                if (inner.Namespace != null && inner.Namespace.StartsWith("Unity.", StringComparison.Ordinal)) continue;
                Find(inner, offset, name + ".", skip, reads);
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void Set(ref T job, int thread)
        {
            var offsets = Offsets;
            for (var i = 0; i < offsets.Length; i++)
                System.Runtime.CompilerServices.Unsafe.WriteUnaligned(ref System.Runtime.CompilerServices.Unsafe.Add(ref System.Runtime.CompilerServices.Unsafe.As<T, byte>(ref job), offsets[i]), thread);
        }

        public static void Prepare(ref T job, int thread)
        {
            Set(ref job, thread);
            var checks = Checks;
            ref var start = ref System.Runtime.CompilerServices.Unsafe.As<T, byte>(ref job);
            for (var i = 0; i < checks.Length; i++)
            {
                ref var check = ref checks[i];
                if (check.Safety >= 0)
                {
                    ref var safety = ref System.Runtime.CompilerServices.Unsafe.As<byte, Safety>(ref System.Runtime.CompilerServices.Unsafe.Add(ref start, check.Safety));
                    if (check.Off)
                    {
                        safety = default;
                        continue;
                    }
                    if (safety.Version != null)
                    {
                        if (*safety.Version != safety.Value) throw new InvalidOperationException("The " + check.Name + " has been invalidated by a structural change or its world was disposed; get it again or call Update before the job is scheduled.");
                        safety.ReadOnly |= check.ReadOnly;
                        continue;
                    }
                }
                if (check.Off || !check.Required) continue;
                if (System.Runtime.CompilerServices.Unsafe.ReadUnaligned<long>(ref System.Runtime.CompilerServices.Unsafe.Add(ref start, check.Offset)) == 0)
                    throw new InvalidOperationException("The " + check.Name + " has not been assigned or constructed. All containers must be valid when scheduling a job.");
            }
        }
    }
}

namespace Unity.Jobs
{
    public interface IJob { void Execute(); }
    public interface IJobFor { void Execute(int index); }
    public interface IJobParallelFor { void Execute(int index); }
    public interface IJobParallelForDefer { void Execute(int index); }
    public interface IJobParallelForBatch { void Execute(int startIndex, int count); }
    public interface IJobFilter { bool Execute(int index); }

    public struct JobHandle : IEquatable<JobHandle>
    {
        internal ulong jobGroup;
        internal int version;
        public readonly bool IsCompleted => version != 2 || jobGroup <= finished || (StandIn.Threads.Next() & 1) == 0;
        public readonly void Complete() { }
        public static void ScheduleBatchedJobs() { }
        public static void CompleteAll(ref JobHandle a, ref JobHandle b) { }
        public static void CompleteAll(NativeArray<JobHandle> jobs) { }
        public static JobHandle CombineDependencies(JobHandle a, JobHandle b) => a.jobGroup > b.jobGroup ? a : b;
        public static JobHandle CombineDependencies(JobHandle a, JobHandle b, JobHandle c) => CombineDependencies(CombineDependencies(a, b), c);
        public static JobHandle CombineDependencies(NativeArray<JobHandle> jobs)
        {
            var result = default(JobHandle);
            for (var i = 0; i < jobs.Length; i++) result = CombineDependencies(result, jobs[i]);
            return result;
        }
        public static bool CheckFenceIsDependencyOrDidSyncFence(JobHandle jobHandle, JobHandle dependsOn) => true;
        public readonly bool Equals(JobHandle other) => jobGroup == other.jobGroup;
        public override readonly bool Equals(object obj) => obj is JobHandle other && Equals(other);
        public override readonly int GetHashCode() => jobGroup.GetHashCode();
        public static bool operator ==(JobHandle a, JobHandle b) => a.jobGroup == b.jobGroup;
        public static bool operator !=(JobHandle a, JobHandle b) => a.jobGroup != b.jobGroup;
        static ulong next, finished;
        internal static void Finish() => finished = next;
        internal static JobHandle Done() => new JobHandle { jobGroup = ++next, version = 1 };
        internal static JobHandle Open() => new JobHandle { jobGroup = ++next, version = StandIn.Threads.Shuffled ? 2 : 1 };
    }

    public static class IJobExtensions
    {
        public static JobHandle Schedule<T>(this T job, JobHandle dependsOn = default) where T : struct, IJob { Execute(ref job); return JobHandle.Done(); }
        public static JobHandle ScheduleByRef<T>(this ref T job, JobHandle dependsOn = default) where T : struct, IJob { var copy = job; Execute(ref copy); return JobHandle.Done(); }
        public static void Run<T>(this T job) where T : struct, IJob => Execute(ref job);
        public static void RunByRef<T>(this ref T job) where T : struct, IJob => Execute(ref job);
        static void Execute<T>(ref T job) where T : struct, IJob
        {
            StandIn.ThreadIndexOf<T>.Prepare(ref job, StandIn.Threads.Index);
            job.Execute();
        }
    }

    public static class IJobForExtensions
    {
        public static JobHandle Schedule<T>(this T job, int length, JobHandle dependsOn) where T : struct, IJobFor { Run(job, length); return JobHandle.Done(); }
        public static JobHandle ScheduleParallel<T>(this T job, int length, int batch, JobHandle dependsOn) where T : struct, IJobFor { Run(job, length); return JobHandle.Done(); }
        public static void Run<T>(this T job, int length) where T : struct, IJobFor
        {
            StandIn.ThreadIndexOf<T>.Prepare(ref job, StandIn.Threads.Index);
            for (var i = 0; i < length; i++) job.Execute(i);
        }
    }

    public static class IJobParallelForExtensions
    {
        public static JobHandle Schedule<T>(this T job, int length, int batch, JobHandle dependsOn = default) where T : struct, IJobParallelFor { Run(job, length); return JobHandle.Done(); }
        public static JobHandle ScheduleByRef<T>(this ref T job, int length, int batch, JobHandle dependsOn = default) where T : struct, IJobParallelFor { Run(job, length); return JobHandle.Done(); }
        public static void RunByRef<T>(this ref T job, int length) where T : struct, IJobParallelFor => Run(job, length);
        public static void Run<T>(this T job, int length) where T : struct, IJobParallelFor
        {
            StandIn.ThreadIndexOf<T>.Prepare(ref job, StandIn.Threads.Index);
            for (var i = 0; i < length; i++)
            {
                StandIn.ThreadIndexOf<T>.Set(ref job, StandIn.Threads.Shuffled ? (int)(StandIn.Threads.Next() % (uint)StandIn.Threads.Count) : StandIn.Threads.Index);
                job.Execute(i);
            }
        }
    }

    public static class IJobParallelForBatchExtensions
    {
        public static JobHandle ScheduleBatch<T>(this T job, int length, int batch, JobHandle dependsOn = default) where T : struct, IJobParallelForBatch => ScheduleParallel(job, length, batch, dependsOn);
        public static JobHandle ScheduleParallel<T>(this T job, int length, int batch, JobHandle dependsOn = default) where T : struct, IJobParallelForBatch
        {
            StandIn.ThreadIndexOf<T>.Prepare(ref job, StandIn.Threads.Index);
            for (var i = 0; i < length; i += batch) job.Execute(i, Math.Min(batch, length - i));
            return JobHandle.Done();
        }
        public static void RunBatch<T>(this T job, int length) where T : struct, IJobParallelForBatch => job.Execute(0, length);
    }

    public static unsafe class IJobParallelForDeferExtensions
    {
        public static JobHandle Schedule<T, U>(this T job, NativeList<U> list, int batch, JobHandle dependsOn = default) where T : struct, IJobParallelForDefer where U : unmanaged => Go(ref job, list.Length);
        public static JobHandle Schedule<T>(this T job, int* length, int batch, JobHandle dependsOn = default) where T : struct, IJobParallelForDefer => Go(ref job, *length);
        public static JobHandle ScheduleByRef<T, U>(this ref T job, NativeList<U> list, int batch, JobHandle dependsOn = default) where T : struct, IJobParallelForDefer where U : unmanaged { var copy = job; return Go(ref copy, list.Length); }
        public static JobHandle ScheduleByRef<T>(this ref T job, int* length, int batch, JobHandle dependsOn = default) where T : struct, IJobParallelForDefer { var copy = job; return Go(ref copy, *length); }
        static JobHandle Go<T>(ref T job, int length) where T : struct, IJobParallelForDefer
        {
            StandIn.ThreadIndexOf<T>.Prepare(ref job, StandIn.Threads.Index);
            for (var i = 0; i < length; i++)
            {
                StandIn.ThreadIndexOf<T>.Set(ref job, StandIn.Threads.Shuffled ? (int)(StandIn.Threads.Next() % (uint)StandIn.Threads.Count) : StandIn.Threads.Index);
                job.Execute(i);
            }
            return JobHandle.Done();
        }
    }
}

namespace Unity.Jobs.LowLevel.Unsafe
{
    public static class JobsUtility
    {
        public const int MaxJobThreadCount = 128;
        public const int CacheLineSize = 64;
        public static int JobWorkerCount { get => Math.Max(0, StandIn.Threads.Count - 1); set { } }
        public static int JobWorkerMaximumCount => Math.Max(1, StandIn.Threads.Count - 1);
        public static int ThreadIndexCount => StandIn.Threads.Count;
        public static int ThreadIndex => StandIn.Threads.Index;
        public static bool IsExecutingJob => false;
        public static bool JobDebuggerEnabled { get; set; }
        public static bool JobCompilerEnabled { get; set; } = true;
        public static void ResetJobWorkerCount() { }
    }
}

namespace Unity.Burst
{
    public readonly struct FunctionPointer<T>
    {
        readonly IntPtr _ptr;
        public FunctionPointer(IntPtr ptr) => _ptr = ptr;
        public IntPtr Value => _ptr;
        public bool IsCreated => _ptr != IntPtr.Zero;
        public T Invoke => StandIn.Functions.Of<T>(_ptr);
    }

    public sealed class BurstCompilerOptions
    {
        public bool EnableBurstCompilation { get; set; } = false;
        public bool EnableBurstCompileSynchronously { get; set; }
        public bool EnableBurstSafetyChecks { get; set; } = true;
        public bool EnableBurstTimings { get; set; }
        public bool ForceEnableBurstSafetyChecks { get; set; }
        public bool IsEnabled => EnableBurstCompilation;
    }

    public static class BurstCompiler
    {
        public static readonly BurstCompilerOptions Options = new BurstCompilerOptions();
        public static bool IsEnabled => false;
        public static FunctionPointer<T> CompileFunctionPointer<T>(T delegateMethod) where T : class => new FunctionPointer<T>(StandIn.Functions.Add((Delegate)(object)delegateMethod));
    }

    public static class BurstRuntime
    {
        public static int GetHashCode32<T>() => typeof(T).AssemblyQualifiedName.GetHashCode();
        public static int GetHashCode32(Type type) => type.AssemblyQualifiedName.GetHashCode();
        public static long GetHashCode64<T>() => GetHashCode64(typeof(T));
        public static long GetHashCode64(Type type)
        {
            var hash = 14695981039346656037ul;
            foreach (var c in type.AssemblyQualifiedName) hash = (hash ^ c) * 1099511628211ul;
            return (long)hash;
        }
    }

    public readonly unsafe struct SharedStatic<T> where T : struct
    {
        readonly void* _buffer;
        SharedStatic(void* buffer) => _buffer = buffer;
        public ref T Data => ref System.Runtime.CompilerServices.Unsafe.AsRef<T>(_buffer);
        public void* UnsafeDataPointer => _buffer;
        static class Slot<TContext> { public static readonly IntPtr At = New(); }
        static class Slot<TContext, TSub> { public static readonly IntPtr At = New(); }
        static IntPtr New()
        {
            var size = System.Runtime.CompilerServices.Unsafe.SizeOf<T>();
            return (IntPtr)System.Runtime.InteropServices.NativeMemory.AlignedAlloc((nuint)Math.Max(64, size), 64) is var at ? Clear(at, size) : default;
        }
        static IntPtr Clear(IntPtr at, int size)
        {
            new Span<byte>((void*)at, size).Clear();
            return at;
        }
        public static SharedStatic<T> GetOrCreate<TContext>(uint alignment = 0) => new SharedStatic<T>((void*)Slot<TContext>.At);
        public static SharedStatic<T> GetOrCreate<TContext, TSubContext>(uint alignment = 0) => new SharedStatic<T>((void*)Slot<TContext, TSubContext>.At);
        public static SharedStatic<T> GetOrCreate(Type contextType, uint alignment = 0) => new SharedStatic<T>((void*)(IntPtr)typeof(SharedStatic<T>).GetNestedType("Slot`1", BindingFlags.NonPublic).MakeGenericType(typeof(T), contextType).GetField("At").GetValue(null));
    }
}

namespace StandIn
{
    public static class Functions
    {
        static readonly System.Collections.Concurrent.ConcurrentDictionary<IntPtr, Delegate> Known = new System.Collections.Concurrent.ConcurrentDictionary<IntPtr, Delegate>();
        public static IntPtr Add(Delegate method)
        {
            var at = System.Runtime.InteropServices.Marshal.GetFunctionPointerForDelegate(method);
            Known[at] = method;
            return at;
        }
        public static T Of<T>(IntPtr at) => Known.TryGetValue(at, out var method) && method is T typed ? typed : (T)(object)System.Runtime.InteropServices.Marshal.GetDelegateForFunctionPointer(at, typeof(T));
    }
}

namespace AOT
{
    [AttributeUsage(AttributeTargets.Method)]
    public class MonoPInvokeCallbackAttribute : Attribute { public MonoPInvokeCallbackAttribute(Type type) { } }
}

namespace Unity.Profiling
{
    public struct ProfilerMarker
    {
        public ProfilerMarker(string name) { }
        public ProfilerMarker(ProfilerCategory category, string name) { }
        public void Begin() { }
        public void End() { }
        public AutoScope Auto() => default;
        public struct AutoScope : IDisposable { public void Dispose() { } }
    }
    public struct ProfilerCategory
    {
        public static ProfilerCategory Scripts => default;
        public static ProfilerCategory Internal => default;
        public static ProfilerCategory Memory => default;
    }
}
