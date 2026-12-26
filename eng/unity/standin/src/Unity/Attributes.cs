using System;

namespace Unity.Burst
{
    public enum FloatMode { Default, Strict, Deterministic, Fast }
    public enum FloatPrecision { Standard, High, Medium, Low }
    public enum OptimizeFor { Default, Performance, Size, FastCompilation, Balanced }

    [AttributeUsage(AttributeTargets.All)]
    public class BurstCompileAttribute : Attribute
    {
        public BurstCompileAttribute() { }
        public BurstCompileAttribute(FloatPrecision floatPrecision, FloatMode floatMode) { FloatPrecision = floatPrecision; FloatMode = floatMode; }
        public FloatMode FloatMode { get; set; }
        public FloatPrecision FloatPrecision { get; set; }
        public bool CompileSynchronously { get; set; }
        public bool DisableSafetyChecks { get; set; }
        public bool DisableDirectCall { get; set; }
        public bool Debug { get; set; }
        public OptimizeFor OptimizeFor { get; set; }
    }

    [AttributeUsage(AttributeTargets.Method | AttributeTargets.Property)]
    public class BurstDiscardAttribute : Attribute { }

    [AttributeUsage(AttributeTargets.All)]
    public class NoAliasAttribute : Attribute { }

    [AttributeUsage(AttributeTargets.Method)]
    public class BurstAuthorizedExternalMethodAttribute : Attribute { }
}

namespace Unity.Burst.CompilerServices
{
    [AttributeUsage(AttributeTargets.Method)]
    public class SkipLocalsInitAttribute : Attribute { }

    [AttributeUsage(AttributeTargets.Parameter | AttributeTargets.ReturnValue)]
    public class AssumeRangeAttribute : Attribute
    {
        public AssumeRangeAttribute(long min, long max) { }
        public AssumeRangeAttribute(ulong min, ulong max) { }
    }

    [AttributeUsage(AttributeTargets.Method)]
    public class IgnoreWarningAttribute : Attribute { public IgnoreWarningAttribute(int id) { } }

    public static class Hint
    {
        public static bool Likely(bool condition) => condition;
        public static bool Unlikely(bool condition) => condition;
        public static void Assume(bool condition)
        {
            if (!condition) throw new InvalidOperationException("Hint.Assume was given a false condition; Burst would produce undefined behaviour here.");
        }
    }

    public static class Constant
    {
        public static bool IsConstantExpression<T>(T value) where T : unmanaged => false;
        public static unsafe bool IsConstantExpression(void* value) => false;
    }

    public static class Loop
    {
        public static void ExpectVectorized() { }
        public static void ExpectNotVectorized() { }
    }

    public static class Aliasing
    {
        public static unsafe void ExpectAliased(void* a, void* b) { }
        public static unsafe void ExpectNotAliased(void* a, void* b) { }
        public static void ExpectAliased<A, B>(in A a, in B b) where A : struct where B : struct { }
        public static void ExpectNotAliased<A, B>(in A a, in B b) where A : struct where B : struct { }
    }
}

namespace Unity.Collections
{
    [AttributeUsage(AttributeTargets.All)]
    public sealed class ReadOnlyAttribute : Attribute { }

    [AttributeUsage(AttributeTargets.Field)]
    public sealed class WriteOnlyAttribute : Attribute { }

    [AttributeUsage(AttributeTargets.Field)]
    public sealed class DeallocateOnJobCompletionAttribute : Attribute { }

    [AttributeUsage(AttributeTargets.Field)]
    public sealed class NativeDisableParallelForRestrictionAttribute : Attribute { }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = true)]
    public class GenerateTestsForBurstCompatibilityAttribute : Attribute
    {
        public Type[] GenericTypeArguments { get; set; }
        public string RequiredUnityDefine;
    }

    public enum NativeLeakDetectionMode { Disabled = 1, Enabled = 2, EnabledWithStackTrace = 3 }

    public static class NativeLeakDetection
    {
        public static NativeLeakDetectionMode Mode { get; set; } = NativeLeakDetectionMode.Disabled;
    }
}

namespace Unity.Collections.LowLevel.Unsafe
{
    [AttributeUsage(AttributeTargets.All)]
    public sealed class NativeDisableUnsafePtrRestrictionAttribute : Attribute { }

    [AttributeUsage(AttributeTargets.All)]
    public sealed class NativeDisableContainerSafetyRestrictionAttribute : Attribute { }

    [AttributeUsage(AttributeTargets.Field)]
    public sealed class NativeSetThreadIndexAttribute : Attribute { }

    [AttributeUsage(AttributeTargets.Struct)]
    public sealed class NativeContainerAttribute : Attribute { }

    [AttributeUsage(AttributeTargets.Struct)]
    public sealed class NativeContainerIsReadOnlyAttribute : Attribute { }

    [AttributeUsage(AttributeTargets.Struct)]
    public sealed class NativeContainerIsAtomicWriteOnlyAttribute : Attribute { }

    [AttributeUsage(AttributeTargets.Struct)]
    public sealed class NativeContainerSupportsMinMaxWriteRestrictionAttribute : Attribute { }

    [AttributeUsage(AttributeTargets.Struct)]
    public sealed class NativeContainerNeedsThreadIndexAttribute : Attribute { }
}

namespace Unity.Jobs.LowLevel.Unsafe
{
    [AttributeUsage(AttributeTargets.Interface)]
    public sealed class JobProducerTypeAttribute : Attribute { public JobProducerTypeAttribute(Type type) { } }
}

namespace Unity.Jobs
{
    [AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true)]
    public sealed class RegisterGenericJobTypeAttribute : Attribute { public RegisterGenericJobTypeAttribute(Type type) { } }
}

namespace Unity.Properties
{
    [AttributeUsage(AttributeTargets.All)]
    public class CreatePropertyAttribute : Attribute { }
    [AttributeUsage(AttributeTargets.All)]
    public class DontCreatePropertyAttribute : Attribute { }
}

namespace Unity.Scripting.LifecycleManagement
{
    [AttributeUsage(AttributeTargets.All)]
    public sealed class NoAutoStaticsCleanupAttribute : Attribute { }
    [AttributeUsage(AttributeTargets.All)]
    public sealed class AutoStaticsCleanupAttribute : Attribute { }
}

namespace Unity.Entities
{
    public interface IComponentData { }
    public interface IBufferElementData { }
    public interface ISharedComponentData { }
    public interface ICleanupComponentData : IComponentData { }
    public interface ICleanupBufferElementData : IBufferElementData { }
    public interface ICleanupSharedComponentData : ISharedComponentData { }
    public interface IEnableableComponent { }
    public interface IQueryTypeParameter { }
    public interface IAspect { }

    [AttributeUsage(AttributeTargets.Struct)]
    public sealed class InternalBufferCapacityAttribute : Attribute
    {
        public readonly int Capacity;
        public InternalBufferCapacityAttribute(int capacity) { Capacity = capacity; }
    }

    [AttributeUsage(AttributeTargets.Struct)]
    public sealed class MaximumChunkCapacityAttribute : Attribute
    {
        public readonly int Capacity;
        public MaximumChunkCapacityAttribute(int capacity) { Capacity = capacity; }
    }

    [AttributeUsage(AttributeTargets.Struct)]
    public sealed class ChunkSerializableAttribute : Attribute { }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = true)]
    public class WriteGroupAttribute : Attribute { public WriteGroupAttribute(Type type) { } }

    [AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true)]
    public sealed class RegisterGenericComponentTypeAttribute : Attribute
    {
        public Type ConcreteType;
        public RegisterGenericComponentTypeAttribute(Type type) { ConcreteType = type; }
    }

    [AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true)]
    public sealed class RegisterGenericSystemTypeAttribute : Attribute
    {
        public Type ConcreteType;
        public RegisterGenericSystemTypeAttribute(Type type) { ConcreteType = type; }
    }

    [AttributeUsage(AttributeTargets.All)]
    public sealed class DisableAutoCreationAttribute : Attribute { }

    [AttributeUsage(AttributeTargets.All)]
    public sealed class TemporaryBakingTypeAttribute : Attribute { }

    [AttributeUsage(AttributeTargets.All)]
    public sealed class BakingTypeAttribute : Attribute { }

    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct, AllowMultiple = true)]
    public class UpdateBeforeAttribute : Attribute
    {
        public Type SystemType { get; }
        public UpdateBeforeAttribute(Type type) { SystemType = type; }
    }

    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct, AllowMultiple = true)]
    public class UpdateAfterAttribute : Attribute
    {
        public Type SystemType { get; }
        public UpdateAfterAttribute(Type type) { SystemType = type; }
    }

    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct, AllowMultiple = true)]
    public class CreateAfterAttribute : Attribute { public CreateAfterAttribute(Type type) { } }

    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct, AllowMultiple = true)]
    public class CreateBeforeAttribute : Attribute { public CreateBeforeAttribute(Type type) { } }

    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct, AllowMultiple = true)]
    public class UpdateInGroupAttribute : Attribute
    {
        public bool OrderFirst;
        public bool OrderLast;
        public Type GroupType { get; }
        public UpdateInGroupAttribute(Type type) { GroupType = type; }
    }

    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct)]
    public class RequireMatchingQueriesForUpdateAttribute : Attribute { }

    [Flags]
    public enum WorldSystemFilterFlags : uint { Default = 1u << 31, LocalSimulation = 1, ServerSimulation = 2, ClientSimulation = 4, ThinClientSimulation = 8, Presentation = 16, BakingSystem = 64, EntitySceneOptimizations = 128, ProcessAfterLoad = 256, Editor = 512, All = uint.MaxValue }

    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct)]
    public class WorldSystemFilterAttribute : Attribute
    {
        public WorldSystemFilterFlags FilterFlags;
        public WorldSystemFilterFlags ChildDefaultFilterFlags;
        public WorldSystemFilterAttribute(WorldSystemFilterFlags flags, WorldSystemFilterFlags child = WorldSystemFilterFlags.Default) { FilterFlags = flags; ChildDefaultFilterFlags = child; }
    }

    [AttributeUsage(AttributeTargets.Parameter)]
    public sealed class ChunkIndexInQuery : Attribute { }
    [AttributeUsage(AttributeTargets.Parameter)]
    public sealed class EntityIndexInChunk : Attribute { }
    [AttributeUsage(AttributeTargets.Parameter)]
    public sealed class EntityIndexInQuery : Attribute { }
}

namespace Unity.Transforms
{
    [Unity.Entities.UpdateInGroup(typeof(Unity.Entities.SimulationSystemGroup))]
    public class TransformSystemGroup : Unity.Entities.ComponentSystemGroup { }
    public struct LocalToWorld : Unity.Entities.IComponentData { public Unity.Mathematics.float4x4 Value; }
    public struct LocalTransform : Unity.Entities.IComponentData
    {
        public Unity.Mathematics.float3 Position;
        public float Scale;
        public Unity.Mathematics.quaternion Rotation;
        public static readonly LocalTransform Identity = new LocalTransform { Scale = 1, Rotation = Unity.Mathematics.quaternion.identity };
        public static LocalTransform FromPosition(Unity.Mathematics.float3 position) => new LocalTransform { Position = position, Scale = 1, Rotation = Unity.Mathematics.quaternion.identity };
        public static LocalTransform FromPosition(float x, float y, float z) => FromPosition(new Unity.Mathematics.float3(x, y, z));
    }
}
