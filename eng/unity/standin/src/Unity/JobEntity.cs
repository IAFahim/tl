using System;
using System.Collections.Generic;
using System.Reflection;
using Unity.Collections;
using Unity.Jobs;

namespace Unity.Entities
{
    [AttributeUsage(AttributeTargets.All, AllowMultiple = true)] public class WithAllAttribute : Attribute { public Type[] Types; public WithAllAttribute(params Type[] types) => Types = types; }
    [AttributeUsage(AttributeTargets.All, AllowMultiple = true)] public class WithNoneAttribute : Attribute { public Type[] Types; public WithNoneAttribute(params Type[] types) => Types = types; }
    [AttributeUsage(AttributeTargets.All, AllowMultiple = true)] public class WithAnyAttribute : Attribute { public Type[] Types; public WithAnyAttribute(params Type[] types) => Types = types; }
    [AttributeUsage(AttributeTargets.All, AllowMultiple = true)] public class WithDisabledAttribute : Attribute { public Type[] Types; public WithDisabledAttribute(params Type[] types) => Types = types; }
    [AttributeUsage(AttributeTargets.All, AllowMultiple = true)] public class WithAbsentAttribute : Attribute { public Type[] Types; public WithAbsentAttribute(params Type[] types) => Types = types; }
    [AttributeUsage(AttributeTargets.All, AllowMultiple = true)] public class WithPresentAttribute : Attribute { public Type[] Types; public WithPresentAttribute(params Type[] types) => Types = types; }
    [AttributeUsage(AttributeTargets.All, AllowMultiple = true)] public class WithChangeFilterAttribute : Attribute { public Type[] Types; public WithChangeFilterAttribute(params Type[] types) => Types = types; }
    [AttributeUsage(AttributeTargets.All, AllowMultiple = true)] public class WithOptionsAttribute : Attribute { public EntityQueryOptions Options; public WithOptionsAttribute(params EntityQueryOptions[] options) { foreach (var option in options) Options |= option; } }

    public static unsafe class JobEntityExtensions
    {
        public static JobHandle Schedule<T>(this T job, JobHandle dependsOn = default) where T : struct, IJobEntity { Run(job); return JobHandle.Done(); }
        public static JobHandle ScheduleParallel<T>(this T job, JobHandle dependsOn = default) where T : struct, IJobEntity { Run(job); return JobHandle.Done(); }
        public static JobHandle Schedule<T>(this T job, EntityQuery query, JobHandle dependsOn = default) where T : struct, IJobEntity { Run(job, query); return JobHandle.Done(); }
        public static JobHandle ScheduleParallel<T>(this T job, EntityQuery query, JobHandle dependsOn = default) where T : struct, IJobEntity { Run(job, query); return JobHandle.Done(); }

        static MethodInfo Execute(Type type) => type.GetMethod("Execute", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic) ?? throw new InvalidOperationException(type + " has no Execute");

        public static void Run<T>(this T job) where T : struct, IJobEntity
        {
            var builder = new EntityQueryBuilder(Allocator.Temp);
            var draft = new EntityQueryDesc();
            var all = new List<ComponentType>();
            foreach (var parameter in Execute(typeof(T)).GetParameters())
            {
                var type = parameter.ParameterType.IsByRef ? parameter.ParameterType.GetElementType() : parameter.ParameterType;
                if (type == typeof(Entity) || type == typeof(int)) continue;
                all.Add(type.IsGenericType ? type.GetGenericArguments()[0] : type);
            }
            Type[] Of<A>(Func<A, Type[]> types) where A : Attribute { var list = new List<Type>(); foreach (var attribute in typeof(T).GetCustomAttributes<A>()) list.AddRange(types(attribute)); return list.ToArray(); }
            ComponentType[] C(Type[] types) => Array.ConvertAll(types, static t => (ComponentType)t);
            all.AddRange(C(Of<WithAllAttribute>(static a => a.Types)));
            draft.All = all.ToArray();
            draft.None = C(Of<WithNoneAttribute>(static a => a.Types));
            draft.Any = C(Of<WithAnyAttribute>(static a => a.Types));
            draft.Disabled = C(Of<WithDisabledAttribute>(static a => a.Types));
            draft.Absent = C(Of<WithAbsentAttribute>(static a => a.Types));
            draft.Present = C(Of<WithPresentAttribute>(static a => a.Types));
            foreach (var option in typeof(T).GetCustomAttributes<WithOptionsAttribute>()) draft.Options |= option.Options;
            if (SystemState.Current == null) throw new InvalidOperationException("IJobEntity without a query can only be scheduled inside a system");
            var query = SystemState.Current->GetEntityQuery(draft);
            foreach (var type in Of<WithChangeFilterAttribute>(static a => a.Types)) query.AddChangedVersionFilter(type);
            Run(job, query);
        }

        public static void Run<T>(this T job, EntityQuery query) where T : struct, IJobEntity
        {
            var method = Execute(typeof(T));
            var parameters = method.GetParameters();
            object boxed = job;
            var walk = new ChunkWalk(query.Data);
            var index = 0;
            while (walk.Next())
                for (var row = 0; row < walk.Chunk->Count; row++)
                {
                    if (!walk.Has(row)) continue;
                    var arguments = new object[parameters.Length];
                    for (var i = 0; i < parameters.Length; i++)
                    {
                        var type = parameters[i].ParameterType.IsByRef ? parameters[i].ParameterType.GetElementType() : parameters[i].ParameterType;
                        if (type == typeof(Entity)) arguments[i] = walk.Chunk->Entities[row];
                        else if (type == typeof(int)) arguments[i] = parameters[i].IsDefined(typeof(ChunkIndexInQuery)) ? walk.Index : parameters[i].IsDefined(typeof(EntityIndexInChunk)) ? row : index;
                        else arguments[i] = typeof(JobEntityExtensions).GetMethod(type.IsGenericType ? nameof(Rows) : nameof(Read), BindingFlags.Static | BindingFlags.NonPublic).MakeGenericMethod(type.IsGenericType ? type.GetGenericArguments()[0] : type).Invoke(null, new object[] { new ArchetypeChunk { m_Chunk = walk.Chunk }, row, parameters[i].IsIn });
                    }
                    index++;
                    method.Invoke(boxed, arguments);
                    for (var i = 0; i < parameters.Length; i++)
                    {
                        var type = parameters[i].ParameterType;
                        if (!type.IsByRef || parameters[i].IsIn || type.GetElementType().IsGenericType) continue;
                        typeof(JobEntityExtensions).GetMethod(nameof(Write), BindingFlags.Static | BindingFlags.NonPublic).MakeGenericMethod(type.GetElementType()).Invoke(null, new object[] { new ArchetypeChunk { m_Chunk = walk.Chunk }, row, arguments[i] });
                    }
                }
        }

        static object Read<C>(ArchetypeChunk chunk, int row, bool readOnly) where C : unmanaged, IComponentData
        {
            var at = chunk.m_Chunk->Arch->IndexOf(TypeManager.GetTypeIndex<C>());
            if (!readOnly) chunk.m_Chunk->Versions[at] = Stores.All[chunk.m_Chunk->StoreId].GlobalSystemVersion;
            return chunk.m_Chunk->Arch->Sizes[at] == 0 ? default : ((C*)(chunk.m_Chunk->Buffer + chunk.m_Chunk->Arch->Offsets[at]))[row];
        }
        static object Write<C>(ArchetypeChunk chunk, int row, object value) where C : unmanaged, IComponentData
        {
            var at = chunk.m_Chunk->Arch->IndexOf(TypeManager.GetTypeIndex<C>());
            if (chunk.m_Chunk->Arch->Sizes[at] != 0) ((C*)(chunk.m_Chunk->Buffer + chunk.m_Chunk->Arch->Offsets[at]))[row] = (C)value;
            return null;
        }
        static object Rows<C>(ArchetypeChunk chunk, int row, bool readOnly) where C : unmanaged, IBufferElementData
        {
            var store = Stores.All[chunk.m_Chunk->StoreId];
            return new EntityManager { m_Store = store.Id }.GetBuffer<C>(chunk.m_Chunk->Entities[row], readOnly);
        }
    }
}
