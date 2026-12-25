using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Unity.Burst.Intrinsics;
using Unity.Collections;
using Unity.Jobs;

namespace Unity.Entities
{
    [Flags]
    public enum EntityQueryOptions
    {
        Default = 0,
        IncludePrefab = 1,
        IncludeDisabledEntities = 2,
        FilterWriteGroup = 4,
        IgnoreComponentEnabledState = 8,
        IncludeSystems = 16,
        IncludeMetaChunks = 32,
    }

    public class EntityQueryDesc
    {
        public ComponentType[] Any = Array.Empty<ComponentType>();
        public ComponentType[] None = Array.Empty<ComponentType>();
        public ComponentType[] All = Array.Empty<ComponentType>();
        public ComponentType[] Disabled = Array.Empty<ComponentType>();
        public ComponentType[] Absent = Array.Empty<ComponentType>();
        public ComponentType[] Present = Array.Empty<ComponentType>();
        public EntityQueryOptions Options = EntityQueryOptions.Default;
    }

    internal sealed unsafe class QueryPart
    {
        public int[] All, Any, None, Disabled, Absent, Present;
        public EntityQueryOptions Options;
        public bool IgnoresBits => (Options & EntityQueryOptions.IgnoreComponentEnabledState) != 0;

        static bool Has(ArchetypeData* data, int type) => data->IndexOf(type) >= 0;
        static bool Enableable(int type) => ((TypeIndex)type).IsEnableable;

        public bool Matches(ArchetypeData* data)
        {
            foreach (var type in All) if (!Has(data, type)) return false;
            foreach (var type in Present) if (!Has(data, type)) return false;
            foreach (var type in Disabled) if (!Has(data, type)) return false;
            foreach (var type in Absent) if (Has(data, type)) return false;
            foreach (var type in None) if (Has(data, type) && (!Enableable(type) || IgnoresBits)) return false;
            if (Any.Length != 0)
            {
                var any = false;
                foreach (var type in Any) any |= Has(data, type);
                if (!any) return false;
            }
            if ((Options & EntityQueryOptions.IncludeDisabledEntities) == 0 && Has(data, TypeManager.GetTypeIndex<Disabled>())) return false;
            if ((Options & EntityQueryOptions.IncludePrefab) == 0 && Has(data, TypeManager.GetTypeIndex<Prefab>())) return false;
            if ((Options & EntityQueryOptions.IncludeSystems) == 0 && Has(data, TypeManager.GetTypeIndex<SystemInstance>())) return false;
            return true;
        }

        public bool Bits(Chunk* chunk, out ulong low, out ulong high)
        {
            var count = chunk->Count;
            low = count >= 64 ? ulong.MaxValue : (1ul << count) - 1;
            high = count <= 64 ? 0 : count >= 128 ? ulong.MaxValue : (1ul << (count - 64)) - 1;
            if (IgnoresBits) return false;
            var used = false;
            foreach (var type in All)
            {
                if (!Enableable(type)) continue;
                used = true;
                var bits = chunk->Enabled + chunk->Arch->IndexOf(type) * 2;
                low &= bits[0];
                high &= bits[1];
            }
            foreach (var type in Disabled)
            {
                if (!Enableable(type)) continue;
                used = true;
                var bits = chunk->Enabled + chunk->Arch->IndexOf(type) * 2;
                low &= ~bits[0];
                high &= ~bits[1];
            }
            foreach (var type in None)
            {
                var at = chunk->Arch->IndexOf(type);
                if (at < 0) continue;
                used = true;
                low &= ~chunk->Enabled[at * 2];
                high &= ~chunk->Enabled[at * 2 + 1];
            }
            if (Any.Length != 0)
            {
                ulong a = 0, b = 0;
                var all = false;
                foreach (var type in Any)
                {
                    var at = chunk->Arch->IndexOf(type);
                    if (at < 0) continue;
                    if (!Enableable(type)) { all = true; continue; }
                    a |= chunk->Enabled[at * 2];
                    b |= chunk->Enabled[at * 2 + 1];
                }
                if (!all)
                {
                    used = true;
                    low &= a;
                    high &= b;
                }
            }
            return used;
        }
    }

    internal sealed unsafe class QueryData
    {
        public int Id;
        public EntityStore Store;
        public QueryPart[] Parts;
        public readonly List<Archetype> Archetypes = new List<Archetype>();
        readonly List<ulong> _parts = new List<ulong>();
        public readonly List<int> Changed = new List<int>();
        public bool Order;
        public readonly List<(int Type, int Value)> Shared = new List<(int, int)>();
        public uint RequiredVersion;
        public bool Owned;
        public bool Dead;
        public string Key;
        public bool UsesBits;
        public ComponentType[] ReadTypes;

        public void Consider(Archetype archetype)
        {
            var mask = 0ul;
            for (var i = 0; i < Parts.Length; i++) if (Parts[i].Matches(archetype.Data)) mask |= 1ul << i;
            if (mask == 0) return;
            Archetypes.Add(archetype);
            _parts.Add(mask);
        }

        public void Drop()
        {
            Dead = true;
            Archetypes.Clear();
            _parts.Clear();
        }

        public bool Filtered => Changed.Count != 0 || Order || Shared.Count != 0;

        public bool Passes(Chunk* chunk)
        {
            for (var i = 0; i < Shared.Count; i++)
            {
                var at = chunk->Arch->IndexOf(Shared[i].Type);
                if (chunk->Shared[at - chunk->Arch->FirstShared] != Shared[i].Value) return false;
            }
            if (Changed.Count == 0 && !Order) return true;
            if (Order && ChangeVersionUtility.DidChange(chunk->Versions[0], RequiredVersion)) return true;
            for (var i = 0; i < Changed.Count; i++)
            {
                var at = chunk->Arch->IndexOf(Changed[i]);
                if (at >= 0 && ChangeVersionUtility.DidChange(chunk->Versions[at], RequiredVersion)) return true;
            }
            return false;
        }

        public bool Bits(int archetype, Chunk* chunk, out ulong low, out ulong high)
        {
            low = 0;
            high = 0;
            var used = false;
            for (var parts = _parts[archetype]; parts != 0; parts &= parts - 1)
            {
                used |= Parts[System.Numerics.BitOperations.TrailingZeroCount(parts)].Bits(chunk, out var a, out var b);
                low |= a;
                high |= b;
            }
            return used;
        }
    }

    internal static class QueryTable
    {
        public static QueryData[] All = new QueryData[64];
        static int count = 1;
        static readonly object Gate = new object();
        public static int Add(QueryData data)
        {
            lock (Gate)
            {
                if (count == All.Length) Array.Resize(ref All, count * 2);
                All[count] = data;
                return count++;
            }
        }
    }

    public struct EntityQueryBuilder : IDisposable
    {
        sealed class Draft
        {
            public readonly List<int> All = new List<int>(), Any = new List<int>(), None = new List<int>(), Disabled = new List<int>(), Absent = new List<int>(), Present = new List<int>();
            public EntityQueryOptions Options;
            public bool Open;
        }
        List<Draft> m_Parts;
        public EntityQueryBuilder(AllocatorManager.AllocatorHandle allocator) => m_Parts = new List<Draft> { new Draft { Open = true } };
        readonly Draft Now => m_Parts != null ? m_Parts[m_Parts.Count - 1] : throw new InvalidOperationException("The EntityQueryBuilder was not made with an allocator");
        readonly EntityQueryBuilder Put(List<int> list, TypeIndex type) { if (!list.Contains(type)) list.Add(type); return this; }
        static TypeIndex I<T>() => TypeManager.GetTypeIndex<T>();
        static TypeIndex C<T>() => TypeManager.MakeChunkComponentTypeIndex(TypeManager.GetTypeIndex<T>());
        public readonly EntityQueryBuilder WithAll<T1>() { Put(Now.All, I<T1>()); return this; }
        public readonly EntityQueryBuilder WithAll<T1, T2>() { Put(Now.All, I<T1>()); Put(Now.All, I<T2>()); return this; }
        public readonly EntityQueryBuilder WithAll<T1, T2, T3>() { Put(Now.All, I<T1>()); Put(Now.All, I<T2>()); Put(Now.All, I<T3>()); return this; }
        public readonly EntityQueryBuilder WithAll<T1, T2, T3, T4>() { Put(Now.All, I<T1>()); Put(Now.All, I<T2>()); Put(Now.All, I<T3>()); Put(Now.All, I<T4>()); return this; }
        public readonly EntityQueryBuilder WithAll<T1, T2, T3, T4, T5>() { Put(Now.All, I<T1>()); Put(Now.All, I<T2>()); Put(Now.All, I<T3>()); Put(Now.All, I<T4>()); Put(Now.All, I<T5>()); return this; }
        public readonly EntityQueryBuilder WithAll<T1, T2, T3, T4, T5, T6>() { Put(Now.All, I<T1>()); Put(Now.All, I<T2>()); Put(Now.All, I<T3>()); Put(Now.All, I<T4>()); Put(Now.All, I<T5>()); Put(Now.All, I<T6>()); return this; }
        public readonly EntityQueryBuilder WithAll<T1, T2, T3, T4, T5, T6, T7>() { Put(Now.All, I<T1>()); Put(Now.All, I<T2>()); Put(Now.All, I<T3>()); Put(Now.All, I<T4>()); Put(Now.All, I<T5>()); Put(Now.All, I<T6>()); Put(Now.All, I<T7>()); return this; }
        public readonly EntityQueryBuilder WithAllRW<T1>() { Put(Now.All, I<T1>()); return this; }
        public readonly EntityQueryBuilder WithAllRW<T1, T2>() { Put(Now.All, I<T1>()); Put(Now.All, I<T2>()); return this; }
        public readonly EntityQueryBuilder WithAll<T>(ref T types) where T : INativeList<ComponentType> { for (var i = 0; i < types.Length; i++) Put(Now.All, types[i].TypeIndex); return this; }
        public readonly EntityQueryBuilder WithAny<T1>() { Put(Now.Any, I<T1>()); return this; }
        public readonly EntityQueryBuilder WithAny<T1, T2>() { Put(Now.Any, I<T1>()); Put(Now.Any, I<T2>()); return this; }
        public readonly EntityQueryBuilder WithAny<T1, T2, T3>() { Put(Now.Any, I<T1>()); Put(Now.Any, I<T2>()); Put(Now.Any, I<T3>()); return this; }
        public readonly EntityQueryBuilder WithAny<T1, T2, T3, T4>() { Put(Now.Any, I<T1>()); Put(Now.Any, I<T2>()); Put(Now.Any, I<T3>()); Put(Now.Any, I<T4>()); return this; }
        public readonly EntityQueryBuilder WithAny<T1, T2, T3, T4, T5>() { Put(Now.Any, I<T1>()); Put(Now.Any, I<T2>()); Put(Now.Any, I<T3>()); Put(Now.Any, I<T4>()); Put(Now.Any, I<T5>()); return this; }
        public readonly EntityQueryBuilder WithAny<T1, T2, T3, T4, T5, T6>() { Put(Now.Any, I<T1>()); Put(Now.Any, I<T2>()); Put(Now.Any, I<T3>()); Put(Now.Any, I<T4>()); Put(Now.Any, I<T5>()); Put(Now.Any, I<T6>()); return this; }
        public readonly EntityQueryBuilder WithAny<T1, T2, T3, T4, T5, T6, T7>() { Put(Now.Any, I<T1>()); Put(Now.Any, I<T2>()); Put(Now.Any, I<T3>()); Put(Now.Any, I<T4>()); Put(Now.Any, I<T5>()); Put(Now.Any, I<T6>()); Put(Now.Any, I<T7>()); return this; }
        public readonly EntityQueryBuilder WithAnyRW<T1>() { Put(Now.Any, I<T1>()); return this; }
        public readonly EntityQueryBuilder WithAnyRW<T1, T2>() { Put(Now.Any, I<T1>()); Put(Now.Any, I<T2>()); return this; }
        public readonly EntityQueryBuilder WithAny<T>(ref T types) where T : INativeList<ComponentType> { for (var i = 0; i < types.Length; i++) Put(Now.Any, types[i].TypeIndex); return this; }
        public readonly EntityQueryBuilder WithNone<T1>() { Put(Now.None, I<T1>()); return this; }
        public readonly EntityQueryBuilder WithNone<T1, T2>() { Put(Now.None, I<T1>()); Put(Now.None, I<T2>()); return this; }
        public readonly EntityQueryBuilder WithNone<T1, T2, T3>() { Put(Now.None, I<T1>()); Put(Now.None, I<T2>()); Put(Now.None, I<T3>()); return this; }
        public readonly EntityQueryBuilder WithNone<T1, T2, T3, T4>() { Put(Now.None, I<T1>()); Put(Now.None, I<T2>()); Put(Now.None, I<T3>()); Put(Now.None, I<T4>()); return this; }
        public readonly EntityQueryBuilder WithNone<T1, T2, T3, T4, T5>() { Put(Now.None, I<T1>()); Put(Now.None, I<T2>()); Put(Now.None, I<T3>()); Put(Now.None, I<T4>()); Put(Now.None, I<T5>()); return this; }
        public readonly EntityQueryBuilder WithNone<T1, T2, T3, T4, T5, T6>() { Put(Now.None, I<T1>()); Put(Now.None, I<T2>()); Put(Now.None, I<T3>()); Put(Now.None, I<T4>()); Put(Now.None, I<T5>()); Put(Now.None, I<T6>()); return this; }
        public readonly EntityQueryBuilder WithNone<T1, T2, T3, T4, T5, T6, T7>() { Put(Now.None, I<T1>()); Put(Now.None, I<T2>()); Put(Now.None, I<T3>()); Put(Now.None, I<T4>()); Put(Now.None, I<T5>()); Put(Now.None, I<T6>()); Put(Now.None, I<T7>()); return this; }
        public readonly EntityQueryBuilder WithNone<T>(ref T types) where T : INativeList<ComponentType> { for (var i = 0; i < types.Length; i++) Put(Now.None, types[i].TypeIndex); return this; }
        public readonly EntityQueryBuilder WithDisabled<T1>() { Put(Now.Disabled, I<T1>()); return this; }
        public readonly EntityQueryBuilder WithDisabled<T1, T2>() { Put(Now.Disabled, I<T1>()); Put(Now.Disabled, I<T2>()); return this; }
        public readonly EntityQueryBuilder WithDisabled<T1, T2, T3>() { Put(Now.Disabled, I<T1>()); Put(Now.Disabled, I<T2>()); Put(Now.Disabled, I<T3>()); return this; }
        public readonly EntityQueryBuilder WithDisabled<T1, T2, T3, T4>() { Put(Now.Disabled, I<T1>()); Put(Now.Disabled, I<T2>()); Put(Now.Disabled, I<T3>()); Put(Now.Disabled, I<T4>()); return this; }
        public readonly EntityQueryBuilder WithDisabled<T1, T2, T3, T4, T5>() { Put(Now.Disabled, I<T1>()); Put(Now.Disabled, I<T2>()); Put(Now.Disabled, I<T3>()); Put(Now.Disabled, I<T4>()); Put(Now.Disabled, I<T5>()); return this; }
        public readonly EntityQueryBuilder WithDisabled<T1, T2, T3, T4, T5, T6>() { Put(Now.Disabled, I<T1>()); Put(Now.Disabled, I<T2>()); Put(Now.Disabled, I<T3>()); Put(Now.Disabled, I<T4>()); Put(Now.Disabled, I<T5>()); Put(Now.Disabled, I<T6>()); return this; }
        public readonly EntityQueryBuilder WithDisabled<T1, T2, T3, T4, T5, T6, T7>() { Put(Now.Disabled, I<T1>()); Put(Now.Disabled, I<T2>()); Put(Now.Disabled, I<T3>()); Put(Now.Disabled, I<T4>()); Put(Now.Disabled, I<T5>()); Put(Now.Disabled, I<T6>()); Put(Now.Disabled, I<T7>()); return this; }
        public readonly EntityQueryBuilder WithDisabledRW<T1>() { Put(Now.Disabled, I<T1>()); return this; }
        public readonly EntityQueryBuilder WithDisabledRW<T1, T2>() { Put(Now.Disabled, I<T1>()); Put(Now.Disabled, I<T2>()); return this; }
        public readonly EntityQueryBuilder WithDisabled<T>(ref T types) where T : INativeList<ComponentType> { for (var i = 0; i < types.Length; i++) Put(Now.Disabled, types[i].TypeIndex); return this; }
        public readonly EntityQueryBuilder WithAbsent<T1>() { Put(Now.Absent, I<T1>()); return this; }
        public readonly EntityQueryBuilder WithAbsent<T1, T2>() { Put(Now.Absent, I<T1>()); Put(Now.Absent, I<T2>()); return this; }
        public readonly EntityQueryBuilder WithAbsent<T1, T2, T3>() { Put(Now.Absent, I<T1>()); Put(Now.Absent, I<T2>()); Put(Now.Absent, I<T3>()); return this; }
        public readonly EntityQueryBuilder WithAbsent<T1, T2, T3, T4>() { Put(Now.Absent, I<T1>()); Put(Now.Absent, I<T2>()); Put(Now.Absent, I<T3>()); Put(Now.Absent, I<T4>()); return this; }
        public readonly EntityQueryBuilder WithAbsent<T1, T2, T3, T4, T5>() { Put(Now.Absent, I<T1>()); Put(Now.Absent, I<T2>()); Put(Now.Absent, I<T3>()); Put(Now.Absent, I<T4>()); Put(Now.Absent, I<T5>()); return this; }
        public readonly EntityQueryBuilder WithAbsent<T1, T2, T3, T4, T5, T6>() { Put(Now.Absent, I<T1>()); Put(Now.Absent, I<T2>()); Put(Now.Absent, I<T3>()); Put(Now.Absent, I<T4>()); Put(Now.Absent, I<T5>()); Put(Now.Absent, I<T6>()); return this; }
        public readonly EntityQueryBuilder WithAbsent<T1, T2, T3, T4, T5, T6, T7>() { Put(Now.Absent, I<T1>()); Put(Now.Absent, I<T2>()); Put(Now.Absent, I<T3>()); Put(Now.Absent, I<T4>()); Put(Now.Absent, I<T5>()); Put(Now.Absent, I<T6>()); Put(Now.Absent, I<T7>()); return this; }
        public readonly EntityQueryBuilder WithAbsent<T>(ref T types) where T : INativeList<ComponentType> { for (var i = 0; i < types.Length; i++) Put(Now.Absent, types[i].TypeIndex); return this; }
        public readonly EntityQueryBuilder WithPresent<T1>() { Put(Now.Present, I<T1>()); return this; }
        public readonly EntityQueryBuilder WithPresent<T1, T2>() { Put(Now.Present, I<T1>()); Put(Now.Present, I<T2>()); return this; }
        public readonly EntityQueryBuilder WithPresent<T1, T2, T3>() { Put(Now.Present, I<T1>()); Put(Now.Present, I<T2>()); Put(Now.Present, I<T3>()); return this; }
        public readonly EntityQueryBuilder WithPresent<T1, T2, T3, T4>() { Put(Now.Present, I<T1>()); Put(Now.Present, I<T2>()); Put(Now.Present, I<T3>()); Put(Now.Present, I<T4>()); return this; }
        public readonly EntityQueryBuilder WithPresent<T1, T2, T3, T4, T5>() { Put(Now.Present, I<T1>()); Put(Now.Present, I<T2>()); Put(Now.Present, I<T3>()); Put(Now.Present, I<T4>()); Put(Now.Present, I<T5>()); return this; }
        public readonly EntityQueryBuilder WithPresent<T1, T2, T3, T4, T5, T6>() { Put(Now.Present, I<T1>()); Put(Now.Present, I<T2>()); Put(Now.Present, I<T3>()); Put(Now.Present, I<T4>()); Put(Now.Present, I<T5>()); Put(Now.Present, I<T6>()); return this; }
        public readonly EntityQueryBuilder WithPresent<T1, T2, T3, T4, T5, T6, T7>() { Put(Now.Present, I<T1>()); Put(Now.Present, I<T2>()); Put(Now.Present, I<T3>()); Put(Now.Present, I<T4>()); Put(Now.Present, I<T5>()); Put(Now.Present, I<T6>()); Put(Now.Present, I<T7>()); return this; }
        public readonly EntityQueryBuilder WithPresentRW<T1>() { Put(Now.Present, I<T1>()); return this; }
        public readonly EntityQueryBuilder WithPresentRW<T1, T2>() { Put(Now.Present, I<T1>()); Put(Now.Present, I<T2>()); return this; }
        public readonly EntityQueryBuilder WithPresent<T>(ref T types) where T : INativeList<ComponentType> { for (var i = 0; i < types.Length; i++) Put(Now.Present, types[i].TypeIndex); return this; }
        public readonly EntityQueryBuilder WithAllChunkComponent<T>() => Put(Now.All, C<T>());
        public readonly EntityQueryBuilder WithAllChunkComponentRW<T>() => Put(Now.All, C<T>());
        public readonly EntityQueryBuilder WithAnyChunkComponent<T>() => Put(Now.Any, C<T>());
        public readonly EntityQueryBuilder WithNoneChunkComponent<T>() => Put(Now.None, C<T>());
        public readonly EntityQueryBuilder WithAbsentChunkComponent<T>() => Put(Now.Absent, C<T>());
        public readonly EntityQueryBuilder WithPresentChunkComponent<T>() => Put(Now.Present, C<T>());
        public readonly EntityQueryBuilder WithOptions(EntityQueryOptions options) { Now.Options |= options; return this; }
        public readonly EntityQueryBuilder AddAdditionalQuery() { m_Parts.Add(new Draft { Open = true }); return this; }

        internal readonly QueryPart[] Parts()
        {
            var result = new QueryPart[m_Parts.Count];
            for (var i = 0; i < result.Length; i++)
            {
                var part = m_Parts[i];
                var options = part.Options;
                foreach (var list in new[] { part.All, part.Any, part.Disabled, part.Present })
                {
                    if (list.Contains(I<Disabled>())) options |= EntityQueryOptions.IncludeDisabledEntities;
                    if (list.Contains(I<Prefab>())) options |= EntityQueryOptions.IncludePrefab;
                    if (list.Contains(I<SystemInstance>())) options |= EntityQueryOptions.IncludeSystems;
                }
                foreach (var list in new[] { part.None, part.Absent })
                    foreach (var type in part.All)
                        if (list.Contains(type)) throw new ArgumentException("EntityQueryDesc contains a filter with duplicate component type " + TypeManager.GetType(type).Name);
                result[i] = new QueryPart { All = Sorted(part.All), Any = Sorted(part.Any), None = Sorted(part.None), Disabled = Sorted(part.Disabled), Absent = Sorted(part.Absent), Present = Sorted(part.Present), Options = options };
            }
            return result;
        }
        static int[] Sorted(List<int> list) { var result = list.ToArray(); Array.Sort(result); return result; }

        public EntityQuery Build(ref SystemState state) => state.Record.Query(Parts());
        public EntityQuery Build(EntityManager manager) => manager.Store.NewQuery(Parts(), true);
        public EntityQuery Build(SystemBase system) => Build(ref system.CheckedStateRef);
        public void Reset() { m_Parts.Clear(); m_Parts.Add(new Draft { Open = true }); }
        public void Dispose() => m_Parts = null;

        internal static EntityQueryBuilder Of(ComponentType[] types)
        {
            var builder = new EntityQueryBuilder(Allocator.Temp);
            foreach (var type in types)
                builder.Put(type.AccessModeType == ComponentType.AccessMode.Exclude ? builder.Now.None : builder.Now.All, type.TypeIndex);
            return builder;
        }

        internal static EntityQueryBuilder Of(EntityQueryDesc[] descs)
        {
            var builder = new EntityQueryBuilder(Allocator.Temp);
            for (var i = 0; i < descs.Length; i++)
            {
                if (i > 0) builder.AddAdditionalQuery();
                foreach (var type in descs[i].All) builder.Put(builder.Now.All, type.TypeIndex);
                foreach (var type in descs[i].Any) builder.Put(builder.Now.Any, type.TypeIndex);
                foreach (var type in descs[i].None) builder.Put(builder.Now.None, type.TypeIndex);
                foreach (var type in descs[i].Disabled) builder.Put(builder.Now.Disabled, type.TypeIndex);
                foreach (var type in descs[i].Absent) builder.Put(builder.Now.Absent, type.TypeIndex);
                foreach (var type in descs[i].Present) builder.Put(builder.Now.Present, type.TypeIndex);
                builder.WithOptions(descs[i].Options);
            }
            return builder;
        }
    }

    internal static class QueryMaking
    {
        public static EntityQuery NewQuery(this EntityStore store, QueryPart[] parts, bool owned)
        {
            var data = new QueryData { Store = store, Parts = parts, Owned = owned };
            var enableable = new HashSet<int>();
            foreach (var part in parts)
                foreach (var list in new[] { part.All, part.Any, part.None, part.Disabled })
                    foreach (var type in list) if (((TypeIndex)type).IsEnableable) enableable.Add(type);
            if (enableable.Count > 8) throw new ArgumentException("EntityQuery objects may not reference more than 8 enableable components");
            foreach (var part in parts)
            {
                if (part.IgnoresBits) continue;
                foreach (var list in new[] { part.All, part.Any, part.None, part.Disabled })
                    foreach (var type in list) data.UsesBits |= ((TypeIndex)type).IsEnableable;
            }
            foreach (var archetype in store.Archetypes) data.Consider(archetype);
            var slot = store.Queries.IndexOf(null);
            if (slot < 0) store.Queries.Add(data);
            else store.Queries[slot] = data;
            data.Id = QueryTable.Add(data);
            return new EntityQuery { m_Id = data.Id };
        }

        public static string KeyOf(QueryPart[] parts)
        {
            var text = new System.Text.StringBuilder();
            foreach (var part in parts)
            {
                foreach (var list in new[] { part.All, part.Any, part.None, part.Disabled, part.Absent, part.Present }) text.Append(string.Join(',', list)).Append('|');
                text.Append((int)part.Options).Append(';');
            }
            return text.ToString();
        }
    }

    public unsafe struct EntityQuery : IDisposable, IEquatable<EntityQuery>
    {
        internal int m_Id;
        internal readonly QueryData Data
        {
            get
            {
                var data = m_Id == 0 ? null : QueryTable.All[m_Id];
                if (data == null || data.Dead) throw new ObjectDisposedException("EntityQuery", "The EntityQuery is not valid: it was never made, or it or its World was disposed.");
                return data;
            }
        }

        public readonly bool Equals(EntityQuery other) => m_Id == other.m_Id;
        public override readonly bool Equals(object obj) => obj is EntityQuery other && Equals(other);
        public override readonly int GetHashCode() => m_Id;
        public static bool operator ==(EntityQuery a, EntityQuery b) => a.m_Id == b.m_Id;
        public static bool operator !=(EntityQuery a, EntityQuery b) => a.m_Id != b.m_Id;

        public readonly bool IsEmptyIgnoreFilter
        {
            get
            {
                var archetypes = Data.Archetypes;
                for (var i = 0; i < archetypes.Count; i++) if (archetypes[i].EntityCount != 0) return false;
                return true;
            }
        }

        public readonly bool IsEmpty
        {
            get
            {
                var data = Data;
                if (!data.Filtered && !data.UsesBits) return IsEmptyIgnoreFilter;
                var walk = new ChunkWalk(data);
                return !walk.Next();
            }
        }

        public readonly void CompleteDependency() { _ = Data; }
        public readonly JobHandle GetDependency() => default;
        public readonly void AddDependency(JobHandle job) { }

        public void Dispose()
        {
            var data = Data;
            if (!data.Owned) throw new InvalidOperationException("EntityQuery.Dispose() may not be called on a query that a system owns");
            data.Store.Queries[data.Store.Queries.IndexOf(data)] = null;
            data.Drop();
            QueryTable.All[m_Id] = null;
            m_Id = 0;
        }

        public readonly int CalculateChunkCount() { var count = 0; var walk = new ChunkWalk(Data); while (walk.Next()) count++; return count; }
        public readonly int CalculateChunkCountWithoutFiltering() { var count = 0; foreach (var archetype in Data.Archetypes) count += archetype.Chunks.Count; return count; }
        public readonly int CalculateEntityCountWithoutFiltering() { var count = 0; foreach (var archetype in Data.Archetypes) count += archetype.EntityCount; return count; }
        public readonly int CalculateEntityCount()
        {
            var count = 0;
            var walk = new ChunkWalk(Data);
            while (walk.Next()) count += walk.Enabled;
            return count;
        }

        public readonly NativeArray<ArchetypeChunk> ToArchetypeChunkArray(AllocatorManager.AllocatorHandle allocator)
        {
            var result = new NativeArray<ArchetypeChunk>(CalculateChunkCount(), allocator.ToAllocator);
            var at = 0;
            var walk = new ChunkWalk(Data);
            while (walk.Next()) result[at++] = new ArchetypeChunk { m_Chunk = walk.Chunk };
            return result;
        }
        public readonly NativeList<ArchetypeChunk> ToArchetypeChunkListAsync(AllocatorManager.AllocatorHandle allocator, out JobHandle handle)
        {
            handle = default;
            var result = new NativeList<ArchetypeChunk>(16, allocator);
            var walk = new ChunkWalk(Data);
            while (walk.Next()) result.Add(new ArchetypeChunk { m_Chunk = walk.Chunk });
            return result;
        }
        public readonly NativeArray<Entity> ToEntityArray(AllocatorManager.AllocatorHandle allocator)
        {
            var result = new NativeArray<Entity>(CalculateEntityCount(), allocator.ToAllocator);
            var at = 0;
            var walk = new ChunkWalk(Data);
            while (walk.Next())
                for (var row = 0; row < walk.Chunk->Count; row++)
                    if (walk.Has(row)) result[at++] = walk.Chunk->Entities[row];
            return result;
        }
        public readonly NativeArray<T> ToComponentDataArray<T>(AllocatorManager.AllocatorHandle allocator) where T : unmanaged, IComponentData
        {
            var result = new NativeArray<T>(CalculateEntityCount(), allocator.ToAllocator);
            var at = 0;
            var walk = new ChunkWalk(Data);
            while (walk.Next())
            {
                var data = (T*)(walk.Chunk->Buffer + walk.Chunk->Arch->Offsets[walk.Chunk->Arch->IndexOf(TypeManager.GetTypeIndex<T>())]);
                for (var row = 0; row < walk.Chunk->Count; row++) if (walk.Has(row)) result[at++] = data[row];
            }
            return result;
        }

        readonly Chunk* Single(out int row, Type type, bool must = true)
        {
            row = -1;
            Chunk* found = null;
            var count = 0;
            var walk = new ChunkWalk(Data);
            while (walk.Next())
                for (var i = 0; i < walk.Chunk->Count; i++)
                    if (walk.Has(i))
                    {
                        count++;
                        found = walk.Chunk;
                        row = i;
                    }
            if (count == 1) return found;
            if (count == 0 && !must) return null;
            throw new InvalidOperationException("GetSingleton<" + (type == null ? "Entity" : type.Name) + ">() requires that exactly one entity exists that matches this query, but there are " + count + ".");
        }

        static byte* Field(Chunk* chunk, int row, int type)
        {
            var at = chunk->Arch->IndexOf(type);
            if (at < 0) throw new InvalidOperationException("The query's entity does not have " + TypeManager.GetType(type).Name);
            return chunk->Buffer + chunk->Arch->Offsets[at] + (long)row * chunk->Arch->Sizes[at];
        }

        public readonly Entity GetSingletonEntity() { var chunk = Single(out var row, null); return chunk->Entities[row]; }
        public readonly T GetSingleton<T>() where T : unmanaged, IComponentData { var chunk = Single(out var row, typeof(T)); return *(T*)Field(chunk, row, TypeManager.GetTypeIndex<T>()); }
        public readonly bool TryGetSingleton<T>(out T value) where T : unmanaged, IComponentData
        {
            var chunk = Single(out var row, typeof(T), false);
            value = chunk == null ? default : *(T*)Field(chunk, row, TypeManager.GetTypeIndex<T>());
            return chunk != null;
        }
        public readonly bool TryGetSingletonEntity<T>(out Entity value)
        {
            var chunk = Single(out var row, typeof(T), false);
            value = chunk == null ? default : chunk->Entities[row];
            return chunk != null;
        }
        public readonly bool HasSingleton<T>() => CalculateEntityCount() == 1;
        public readonly RefRW<T> GetSingletonRW<T>() where T : unmanaged, IComponentData
        {
            var chunk = Single(out var row, typeof(T));
            var type = TypeManager.GetTypeIndex<T>();
            chunk->Versions[chunk->Arch->IndexOf(type)] = Data.Store.GlobalSystemVersion;
            return new RefRW<T>((T*)Field(chunk, row, type));
        }
        public readonly void SetSingleton<T>(T value) where T : unmanaged, IComponentData => GetSingletonRW<T>().ValueRW = value;
        public readonly DynamicBuffer<T> GetSingletonBuffer<T>(bool isReadOnly = false) where T : unmanaged, IBufferElementData => new EntityManager { m_Store = Data.Store.Id }.GetBuffer<T>(GetSingletonEntity(), isReadOnly);

        public readonly void SetChangedVersionFilter(ComponentType type) { Data.Changed.Clear(); Data.Order = false; Data.Changed.Add(type.TypeIndex); }
        public readonly void SetChangedVersionFilter<T>() => SetChangedVersionFilter(ComponentType.ReadWrite<T>());
        public readonly void SetChangedVersionFilter(ComponentType[] types) { Data.Changed.Clear(); Data.Order = false; foreach (var type in types) Data.Changed.Add(type.TypeIndex); }
        public readonly void AddChangedVersionFilter(ComponentType type) { if (Data.Changed.Count == 2) throw new InvalidOperationException("Changed filters are limited to 2 types"); Data.Changed.Add(type.TypeIndex); }
        public readonly void AddChangedVersionFilter<T>() => AddChangedVersionFilter(ComponentType.ReadWrite<T>());
        public readonly void SetOrderVersionFilter() { Data.Changed.Clear(); Data.Order = true; }
        public readonly void AddOrderVersionFilter() => Data.Order = true;
        public readonly bool HasFilter() => Data.Filtered;
        public readonly void ResetFilter() { Data.Changed.Clear(); Data.Order = false; Data.Shared.Clear(); }
        public readonly void SetSharedComponentFilter<T>(T value) where T : unmanaged, ISharedComponentData { ResetFilter(); AddSharedComponentFilter(value); }
        public readonly void AddSharedComponentFilter<T>(T value) where T : unmanaged, ISharedComponentData { var type = TypeManager.GetTypeIndex<T>(); Data.Shared.Add((type, Data.Store.SharedOf(type).IndexOf(value))); }
        public readonly int GetCombinedComponentOrderVersion(bool includeEntityType = false) { var sum = 0; foreach (var part in Data.Parts) foreach (var type in part.All) sum += Data.Store.TypeOrder(type); return sum; }
        public readonly bool Matches(Entity entity)
        {
            var store = Data.Store;
            if (!store.Exists(entity)) return false;
            var walk = new ChunkWalk(Data);
            while (walk.Next()) if (walk.Chunk == store.Chunks[entity.Index]) return walk.Has(store.Rows[entity.Index]);
            return false;
        }
        public readonly EntityQueryDesc GetEntityQueryDesc() => throw new NotSupportedException();
        public readonly EntityQueryMask GetEntityQueryMask() => new EntityQueryMask { m_Query = this };
        internal readonly void SetRequiredVersion(uint version) => Data.RequiredVersion = version;
    }

    public unsafe struct EntityQueryMask
    {
        internal EntityQuery m_Query;
        public readonly bool MatchesIgnoreFilter(ArchetypeChunk chunk) => m_Query.Data.Archetypes.Contains(m_Query.Data.Store.Of(chunk.m_Chunk->Arch));
        public readonly bool MatchesIgnoreFilter(Entity entity) => m_Query.Data.Store.Exists(entity) && MatchesIgnoreFilter(new ArchetypeChunk { m_Chunk = m_Query.Data.Store.ChunkOf(entity) });
    }

    internal unsafe struct ChunkWalk
    {
        readonly QueryData _data;
        int _archetype, _chunk;
        public int Index;
        public Chunk* Chunk;
        public ulong Low, High;
        public bool UsesBits;
        public int Enabled;

        public ChunkWalk(QueryData data)
        {
            this = default;
            _data = data;
            _chunk = -1;
            Index = -1;
        }

        public readonly bool Has(int row) => ((row < 64 ? Low : High) >> (row & 63) & 1) != 0;

        public bool Next()
        {
            while (true)
            {
                if (_archetype == _data.Archetypes.Count) return false;
                var chunks = _data.Archetypes[_archetype].Chunks;
                if (++_chunk >= chunks.Count)
                {
                    _archetype++;
                    _chunk = -1;
                    continue;
                }
                Index++;
                Chunk = (Chunk*)chunks[_chunk];
                if (_data.Filtered && !_data.Passes(Chunk)) continue;
                UsesBits = _data.Bits(_archetype, Chunk, out Low, out High);
                Enabled = System.Numerics.BitOperations.PopCount(Low) + System.Numerics.BitOperations.PopCount(High);
                if (Enabled == 0) continue;
                return true;
            }
        }
    }

    public interface IJobChunk
    {
        void Execute(in ArchetypeChunk chunk, int unfilteredChunkIndex, bool useEnabledMask, in v128 chunkEnabledMask);
    }

    public interface IJobEntityChunkBeginEnd
    {
        bool OnChunkBegin(in ArchetypeChunk chunk, int unfilteredChunkIndex, bool useEnabledMask, in v128 chunkEnabledMask);
        void OnChunkEnd(in ArchetypeChunk chunk, int unfilteredChunkIndex, bool useEnabledMask, in v128 chunkEnabledMask, bool chunkWasExecuted);
    }

    public interface IJobEntity { }

    public static unsafe class JobChunkExtensions
    {
        public static JobHandle Schedule<T>(this T job, EntityQuery query, JobHandle dependsOn) where T : struct, IJobChunk { Go(ref job, query, false); return JobHandle.Done(); }
        public static JobHandle ScheduleByRef<T>(this ref T job, EntityQuery query, JobHandle dependsOn) where T : struct, IJobChunk { var copy = job; Go(ref copy, query, false); return JobHandle.Done(); }
        public static JobHandle ScheduleParallel<T>(this T job, EntityQuery query, JobHandle dependsOn) where T : struct, IJobChunk { Go(ref job, query, true); return JobHandle.Done(); }
        public static JobHandle ScheduleParallelByRef<T>(this ref T job, EntityQuery query, JobHandle dependsOn) where T : struct, IJobChunk { var copy = job; Go(ref copy, query, true); return JobHandle.Done(); }
        public static void Run<T>(this T job, EntityQuery query) where T : struct, IJobChunk => Go(ref job, query, false);
        public static void RunByRef<T>(this ref T job, EntityQuery query) where T : struct, IJobChunk => Go(ref job, query, false);
        public static void RunWithoutJobs<T>(this T job, EntityQuery query) where T : struct, IJobChunk => Go(ref job, query, false);
        public static void RunByRefWithoutJobs<T>(this ref T job, EntityQuery query) where T : struct, IJobChunk => Go(ref job, query, false);

        static void Go<T>(ref T job, EntityQuery query, bool parallel) where T : struct, IJobChunk
        {
            var data = query.Data;
            StandIn.ThreadIndexOf<T>.Prepare(ref job, StandIn.Threads.Index);
            var before = SystemState.InJob;
            SystemState.InJob = true;
            try
            {
                if (parallel && StandIn.Threads.Shuffled) Shuffled(ref job, data);
                else
                {
                    var walk = new ChunkWalk(data);
                    while (walk.Next()) One(ref job, ref walk);
                }
            }
            finally { SystemState.InJob = before; }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        static void One<T>(ref T job, ref ChunkWalk walk) where T : struct, IJobChunk
        {
            var chunk = new ArchetypeChunk { m_Chunk = walk.Chunk };
            var mask = new v128(walk.Low, walk.High);
            job.Execute(in chunk, walk.Index, walk.UsesBits && walk.Enabled != walk.Chunk->Count, in mask);
        }

        static class Kept<T>
        {
            public static readonly List<ChunkWalk> Walks = new List<ChunkWalk>();
            public static readonly T[] Copies = new T[StandIn.Threads.Count];
        }

        static void Shuffled<T>(ref T job, QueryData data) where T : struct, IJobChunk
        {
            var walks = Kept<T>.Walks;
            walks.Clear();
            var walk = new ChunkWalk(data);
            while (walk.Next()) walks.Add(walk);
            for (var i = walks.Count - 1; i > 0; i--)
            {
                var j = (int)(StandIn.Threads.Next() % (uint)(i + 1));
                (walks[i], walks[j]) = (walks[j], walks[i]);
            }
            var copies = Kept<T>.Copies;
            for (var i = 0; i < copies.Length; i++)
            {
                copies[i] = job;
                StandIn.ThreadIndexOf<T>.Set(ref copies[i], i);
            }
            foreach (var item in walks)
            {
                var one = item;
                One(ref copies[StandIn.Threads.Next() % (uint)copies.Length], ref one);
            }
        }
    }

    public unsafe struct ChunkEntityEnumerator
    {
        ulong _low, _high;
        public ChunkEntityEnumerator(bool useEnabledMask, v128 chunkEnabledMask, int chunkEntityCount)
        {
            _low = chunkEntityCount >= 64 ? ulong.MaxValue : (1ul << chunkEntityCount) - 1;
            _high = chunkEntityCount <= 64 ? 0 : chunkEntityCount >= 128 ? ulong.MaxValue : (1ul << (chunkEntityCount - 64)) - 1;
            if (!useEnabledMask) return;
            _low &= chunkEnabledMask.ULong0;
            _high &= chunkEnabledMask.ULong1;
        }
        public bool NextEntityIndex(out int index)
        {
            if (_low != 0) { index = System.Numerics.BitOperations.TrailingZeroCount(_low); _low &= _low - 1; return true; }
            if (_high != 0) { index = 64 + System.Numerics.BitOperations.TrailingZeroCount(_high); _high &= _high - 1; return true; }
            index = 0;
            return false;
        }
    }
}
