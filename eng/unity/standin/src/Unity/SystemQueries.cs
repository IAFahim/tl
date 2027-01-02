using System;
using System.Collections.Generic;
using System.Reflection;

namespace Unity.Entities
{
    readonly struct QueryRow
    {
        internal readonly nint Chunk;
        internal readonly int Row;
        internal QueryRow(nint chunk, int row) => (Chunk, Row) = (chunk, row);
    }

    static unsafe class QueryField<T>
    {
        public static readonly ComponentType Type;
        public static readonly Func<QueryRow, T> Of;

        static QueryField()
        {
            var shape = typeof(T).IsGenericType ? typeof(T).GetGenericTypeDefinition() : null;
            var name = shape == typeof(RefRW<>) ? nameof(QueryFields.Write) : shape == typeof(RefRO<>) ? nameof(QueryFields.Read)
                : shape == typeof(EnabledRefRW<>) ? nameof(QueryFields.EnabledWrite) : shape == typeof(EnabledRefRO<>) ? nameof(QueryFields.EnabledRead)
                : shape == typeof(DynamicBuffer<>) ? nameof(QueryFields.Buffer) : nameof(QueryFields.Value);
            var component = name == nameof(QueryFields.Value) ? typeof(T) : typeof(T).GetGenericArguments()[0];
            Type = component;
            Of = typeof(QueryFields).GetMethod(name, BindingFlags.Static | BindingFlags.Public).MakeGenericMethod(component).CreateDelegate<Func<QueryRow, T>>();
        }
    }

    static unsafe class QueryFields
    {
        static int Touch<T>(QueryRow at)
        {
            var chunk = (Chunk*)at.Chunk;
            var column = chunk->Arch->IndexOf(TypeManager.GetTypeIndex<T>());
            chunk->Versions[column] = Stores.All[chunk->StoreId].GlobalSystemVersion;
            return column;
        }

        static T* At<T>(QueryRow at, bool write) where T : unmanaged
        {
            var chunk = (Chunk*)at.Chunk;
            var column = write ? Touch<T>(at) : chunk->Arch->IndexOf(TypeManager.GetTypeIndex<T>());
            return chunk->Arch->Sizes[column] == 0 ? null : (T*)(chunk->Buffer + chunk->Arch->Offsets[column]) + at.Row;
        }

        static ulong* Bits<T>(QueryRow at) => ((Chunk*)at.Chunk)->Enabled + ((Chunk*)at.Chunk)->Arch->IndexOf(TypeManager.GetTypeIndex<T>()) * 2;

        public static RefRW<T> Write<T>(QueryRow at) where T : unmanaged, IComponentData => new RefRW<T>(At<T>(at, true));
        public static RefRO<T> Read<T>(QueryRow at) where T : unmanaged, IComponentData => new RefRO<T>(At<T>(at, false));
        public static EnabledRefRW<T> EnabledWrite<T>(QueryRow at) where T : unmanaged, IEnableableComponent
        {
            Touch<T>(at);
            return new EnabledRefRW<T> { m_Bits = Bits<T>(at), m_Index = at.Row };
        }

        public static EnabledRefRO<T> EnabledRead<T>(QueryRow at) where T : unmanaged, IEnableableComponent => new EnabledRefRO<T> { m_Bits = Bits<T>(at), m_Index = at.Row };
        public static T Value<T>(QueryRow at) where T : unmanaged, IComponentData { var data = At<T>(at, false); return data == null ? default : *data; }
        public static DynamicBuffer<T> Buffer<T>(QueryRow at) where T : unmanaged, IBufferElementData
            => new EntityManager { m_Store = ((Chunk*)at.Chunk)->StoreId }.GetBuffer<T>(((Chunk*)at.Chunk)->Entities[at.Row]);
        public static Entity Entity(QueryRow at) => ((Chunk*)at.Chunk)->Entities[at.Row];
    }

    public abstract unsafe class QueryChain<TSelf> where TSelf : QueryChain<TSelf>
    {
        readonly List<ComponentType> _fields = new List<ComponentType>(), _all = new List<ComponentType>(), _any = new List<ComponentType>(), _none = new List<ComponentType>(), _disabled = new List<ComponentType>(), _absent = new List<ComponentType>(), _present = new List<ComponentType>();
        readonly List<ComponentType> _changed = new List<ComponentType>();
        EntityQueryOptions _options;

        protected QueryChain(params ComponentType[] fields) => _fields.AddRange(fields);

        TSelf Add(List<ComponentType> list, params ComponentType[] types) { list.AddRange(types); return (TSelf)this; }
        public TSelf WithAll<T1>() => Add(_all, typeof(T1));
        public TSelf WithAll<T1, T2>() => Add(_all, typeof(T1), typeof(T2));
        public TSelf WithAll<T1, T2, T3>() => Add(_all, typeof(T1), typeof(T2), typeof(T3));
        public TSelf WithAll<T1, T2, T3, T4>() => Add(_all, typeof(T1), typeof(T2), typeof(T3), typeof(T4));
        public TSelf WithAny<T1>() => Add(_any, typeof(T1));
        public TSelf WithAny<T1, T2>() => Add(_any, typeof(T1), typeof(T2));
        public TSelf WithAny<T1, T2, T3>() => Add(_any, typeof(T1), typeof(T2), typeof(T3));
        public TSelf WithAny<T1, T2, T3, T4>() => Add(_any, typeof(T1), typeof(T2), typeof(T3), typeof(T4));
        public TSelf WithNone<T1>() => Add(_none, typeof(T1));
        public TSelf WithNone<T1, T2>() => Add(_none, typeof(T1), typeof(T2));
        public TSelf WithNone<T1, T2, T3>() => Add(_none, typeof(T1), typeof(T2), typeof(T3));
        public TSelf WithNone<T1, T2, T3, T4>() => Add(_none, typeof(T1), typeof(T2), typeof(T3), typeof(T4));
        public TSelf WithDisabled<T1>() => Add(_disabled, typeof(T1));
        public TSelf WithDisabled<T1, T2>() => Add(_disabled, typeof(T1), typeof(T2));
        public TSelf WithDisabled<T1, T2, T3>() => Add(_disabled, typeof(T1), typeof(T2), typeof(T3));
        public TSelf WithDisabled<T1, T2, T3, T4>() => Add(_disabled, typeof(T1), typeof(T2), typeof(T3), typeof(T4));
        public TSelf WithAbsent<T1>() => Add(_absent, typeof(T1));
        public TSelf WithAbsent<T1, T2>() => Add(_absent, typeof(T1), typeof(T2));
        public TSelf WithAbsent<T1, T2, T3>() => Add(_absent, typeof(T1), typeof(T2), typeof(T3));
        public TSelf WithAbsent<T1, T2, T3, T4>() => Add(_absent, typeof(T1), typeof(T2), typeof(T3), typeof(T4));
        public TSelf WithPresent<T1>() => Add(_present, typeof(T1));
        public TSelf WithPresent<T1, T2>() => Add(_present, typeof(T1), typeof(T2));
        public TSelf WithPresent<T1, T2, T3>() => Add(_present, typeof(T1), typeof(T2), typeof(T3));
        public TSelf WithPresent<T1, T2, T3, T4>() => Add(_present, typeof(T1), typeof(T2), typeof(T3), typeof(T4));
        public TSelf WithChangeFilter<T1>() => Add(_changed, typeof(T1));
        public TSelf WithChangeFilter<T1, T2>() => Add(_changed, typeof(T1), typeof(T2));
        public TSelf WithOptions(EntityQueryOptions options) { _options |= options; return (TSelf)this; }

        internal IEnumerable<QueryRow> Rows()
        {
            foreach (var type in _changed) if (!_fields.Contains(type)) _all.Add(type);
            foreach (var type in _fields) if (!_disabled.Contains(type) && !_present.Contains(type)) _all.Add(type);
            var query = Query(new EntityQueryDesc { All = _all.ToArray(), Any = _any.ToArray(), None = _none.ToArray(), Disabled = _disabled.ToArray(), Absent = _absent.ToArray(), Present = _present.ToArray(), Options = _options });
            query.ResetFilter();
            foreach (var type in _changed) query.AddChangedVersionFilter(type);
            var rows = new List<QueryRow>();
            var walk = new ChunkWalk(query.Data);
            while (walk.Next())
                for (var row = 0; row < walk.Chunk->Count; row++)
                    if (walk.Has(row)) rows.Add(new QueryRow((nint)walk.Chunk, row));
            return rows;
        }

        static EntityQuery Query(EntityQueryDesc desc)
        {
            if (SystemState.Current == null) throw new InvalidOperationException("SystemAPI.Query can only be used inside a system's OnCreate, OnUpdate or OnDestroy");
            return SystemState.Current->GetEntityQuery(desc);
        }
    }

    public sealed class QueryEnumerable<T1> : QueryChain<QueryEnumerable<T1>>
    {
        internal QueryEnumerable() : base(QueryField<T1>.Type) { }
        public QueryEnumerableWithEntity<T1> WithEntityAccess() => new QueryEnumerableWithEntity<T1>(this);
        public IEnumerator<T1> GetEnumerator() { foreach (var at in Rows()) yield return QueryField<T1>.Of(at); }
    }

    public readonly struct QueryEnumerableWithEntity<T1>
    {
        readonly QueryEnumerable<T1> _query;
        internal QueryEnumerableWithEntity(QueryEnumerable<T1> query) => _query = query;
        public IEnumerator<(T1, Entity)> GetEnumerator() { foreach (var at in _query.Rows()) yield return (QueryField<T1>.Of(at), QueryFields.Entity(at)); }
    }

    public sealed class QueryEnumerable<T1, T2> : QueryChain<QueryEnumerable<T1, T2>>
    {
        internal QueryEnumerable() : base(QueryField<T1>.Type, QueryField<T2>.Type) { }
        public QueryEnumerableWithEntity<T1, T2> WithEntityAccess() => new QueryEnumerableWithEntity<T1, T2>(this);
        public IEnumerator<(T1, T2)> GetEnumerator() { foreach (var at in Rows()) yield return (QueryField<T1>.Of(at), QueryField<T2>.Of(at)); }
    }

    public readonly struct QueryEnumerableWithEntity<T1, T2>
    {
        readonly QueryEnumerable<T1, T2> _query;
        internal QueryEnumerableWithEntity(QueryEnumerable<T1, T2> query) => _query = query;
        public IEnumerator<(T1, T2, Entity)> GetEnumerator() { foreach (var at in _query.Rows()) yield return (QueryField<T1>.Of(at), QueryField<T2>.Of(at), QueryFields.Entity(at)); }
    }

    public sealed class QueryEnumerable<T1, T2, T3> : QueryChain<QueryEnumerable<T1, T2, T3>>
    {
        internal QueryEnumerable() : base(QueryField<T1>.Type, QueryField<T2>.Type, QueryField<T3>.Type) { }
        public QueryEnumerableWithEntity<T1, T2, T3> WithEntityAccess() => new QueryEnumerableWithEntity<T1, T2, T3>(this);
        public IEnumerator<(T1, T2, T3)> GetEnumerator() { foreach (var at in Rows()) yield return (QueryField<T1>.Of(at), QueryField<T2>.Of(at), QueryField<T3>.Of(at)); }
    }

    public readonly struct QueryEnumerableWithEntity<T1, T2, T3>
    {
        readonly QueryEnumerable<T1, T2, T3> _query;
        internal QueryEnumerableWithEntity(QueryEnumerable<T1, T2, T3> query) => _query = query;
        public IEnumerator<(T1, T2, T3, Entity)> GetEnumerator() { foreach (var at in _query.Rows()) yield return (QueryField<T1>.Of(at), QueryField<T2>.Of(at), QueryField<T3>.Of(at), QueryFields.Entity(at)); }
    }

    public sealed class QueryEnumerable<T1, T2, T3, T4> : QueryChain<QueryEnumerable<T1, T2, T3, T4>>
    {
        internal QueryEnumerable() : base(QueryField<T1>.Type, QueryField<T2>.Type, QueryField<T3>.Type, QueryField<T4>.Type) { }
        public QueryEnumerableWithEntity<T1, T2, T3, T4> WithEntityAccess() => new QueryEnumerableWithEntity<T1, T2, T3, T4>(this);
        public IEnumerator<(T1, T2, T3, T4)> GetEnumerator() { foreach (var at in Rows()) yield return (QueryField<T1>.Of(at), QueryField<T2>.Of(at), QueryField<T3>.Of(at), QueryField<T4>.Of(at)); }
    }

    public readonly struct QueryEnumerableWithEntity<T1, T2, T3, T4>
    {
        readonly QueryEnumerable<T1, T2, T3, T4> _query;
        internal QueryEnumerableWithEntity(QueryEnumerable<T1, T2, T3, T4> query) => _query = query;
        public IEnumerator<(T1, T2, T3, T4, Entity)> GetEnumerator() { foreach (var at in _query.Rows()) yield return (QueryField<T1>.Of(at), QueryField<T2>.Of(at), QueryField<T3>.Of(at), QueryField<T4>.Of(at), QueryFields.Entity(at)); }
    }

    public sealed class QueryEnumerable<T1, T2, T3, T4, T5> : QueryChain<QueryEnumerable<T1, T2, T3, T4, T5>>
    {
        internal QueryEnumerable() : base(QueryField<T1>.Type, QueryField<T2>.Type, QueryField<T3>.Type, QueryField<T4>.Type, QueryField<T5>.Type) { }
        public QueryEnumerableWithEntity<T1, T2, T3, T4, T5> WithEntityAccess() => new QueryEnumerableWithEntity<T1, T2, T3, T4, T5>(this);
        public IEnumerator<(T1, T2, T3, T4, T5)> GetEnumerator() { foreach (var at in Rows()) yield return (QueryField<T1>.Of(at), QueryField<T2>.Of(at), QueryField<T3>.Of(at), QueryField<T4>.Of(at), QueryField<T5>.Of(at)); }
    }

    public readonly struct QueryEnumerableWithEntity<T1, T2, T3, T4, T5>
    {
        readonly QueryEnumerable<T1, T2, T3, T4, T5> _query;
        internal QueryEnumerableWithEntity(QueryEnumerable<T1, T2, T3, T4, T5> query) => _query = query;
        public IEnumerator<(T1, T2, T3, T4, T5, Entity)> GetEnumerator() { foreach (var at in _query.Rows()) yield return (QueryField<T1>.Of(at), QueryField<T2>.Of(at), QueryField<T3>.Of(at), QueryField<T4>.Of(at), QueryField<T5>.Of(at), QueryFields.Entity(at)); }
    }

    public sealed class QueryEnumerable<T1, T2, T3, T4, T5, T6> : QueryChain<QueryEnumerable<T1, T2, T3, T4, T5, T6>>
    {
        internal QueryEnumerable() : base(QueryField<T1>.Type, QueryField<T2>.Type, QueryField<T3>.Type, QueryField<T4>.Type, QueryField<T5>.Type, QueryField<T6>.Type) { }
        public QueryEnumerableWithEntity<T1, T2, T3, T4, T5, T6> WithEntityAccess() => new QueryEnumerableWithEntity<T1, T2, T3, T4, T5, T6>(this);
        public IEnumerator<(T1, T2, T3, T4, T5, T6)> GetEnumerator() { foreach (var at in Rows()) yield return (QueryField<T1>.Of(at), QueryField<T2>.Of(at), QueryField<T3>.Of(at), QueryField<T4>.Of(at), QueryField<T5>.Of(at), QueryField<T6>.Of(at)); }
    }

    public readonly struct QueryEnumerableWithEntity<T1, T2, T3, T4, T5, T6>
    {
        readonly QueryEnumerable<T1, T2, T3, T4, T5, T6> _query;
        internal QueryEnumerableWithEntity(QueryEnumerable<T1, T2, T3, T4, T5, T6> query) => _query = query;
        public IEnumerator<(T1, T2, T3, T4, T5, T6, Entity)> GetEnumerator() { foreach (var at in _query.Rows()) yield return (QueryField<T1>.Of(at), QueryField<T2>.Of(at), QueryField<T3>.Of(at), QueryField<T4>.Of(at), QueryField<T5>.Of(at), QueryField<T6>.Of(at), QueryFields.Entity(at)); }
    }

    public sealed class QueryEnumerable<T1, T2, T3, T4, T5, T6, T7> : QueryChain<QueryEnumerable<T1, T2, T3, T4, T5, T6, T7>>
    {
        internal QueryEnumerable() : base(QueryField<T1>.Type, QueryField<T2>.Type, QueryField<T3>.Type, QueryField<T4>.Type, QueryField<T5>.Type, QueryField<T6>.Type, QueryField<T7>.Type) { }
        public QueryEnumerableWithEntity<T1, T2, T3, T4, T5, T6, T7> WithEntityAccess() => new QueryEnumerableWithEntity<T1, T2, T3, T4, T5, T6, T7>(this);
        public IEnumerator<(T1, T2, T3, T4, T5, T6, T7)> GetEnumerator() { foreach (var at in Rows()) yield return (QueryField<T1>.Of(at), QueryField<T2>.Of(at), QueryField<T3>.Of(at), QueryField<T4>.Of(at), QueryField<T5>.Of(at), QueryField<T6>.Of(at), QueryField<T7>.Of(at)); }
    }

    public readonly struct QueryEnumerableWithEntity<T1, T2, T3, T4, T5, T6, T7>
    {
        readonly QueryEnumerable<T1, T2, T3, T4, T5, T6, T7> _query;
        internal QueryEnumerableWithEntity(QueryEnumerable<T1, T2, T3, T4, T5, T6, T7> query) => _query = query;
        public IEnumerator<(T1, T2, T3, T4, T5, T6, T7, Entity)> GetEnumerator() { foreach (var at in _query.Rows()) yield return (QueryField<T1>.Of(at), QueryField<T2>.Of(at), QueryField<T3>.Of(at), QueryField<T4>.Of(at), QueryField<T5>.Of(at), QueryField<T6>.Of(at), QueryField<T7>.Of(at), QueryFields.Entity(at)); }
    }

    public static unsafe partial class SystemAPI
    {
        public static QueryEnumerable<T1> Query<T1>() => new QueryEnumerable<T1>();
        public static QueryEnumerable<T1, T2> Query<T1, T2>() => new QueryEnumerable<T1, T2>();
        public static QueryEnumerable<T1, T2, T3> Query<T1, T2, T3>() => new QueryEnumerable<T1, T2, T3>();
        public static QueryEnumerable<T1, T2, T3, T4> Query<T1, T2, T3, T4>() => new QueryEnumerable<T1, T2, T3, T4>();
        public static QueryEnumerable<T1, T2, T3, T4, T5> Query<T1, T2, T3, T4, T5>() => new QueryEnumerable<T1, T2, T3, T4, T5>();
        public static QueryEnumerable<T1, T2, T3, T4, T5, T6> Query<T1, T2, T3, T4, T5, T6>() => new QueryEnumerable<T1, T2, T3, T4, T5, T6>();
        public static QueryEnumerable<T1, T2, T3, T4, T5, T6, T7> Query<T1, T2, T3, T4, T5, T6, T7>() => new QueryEnumerable<T1, T2, T3, T4, T5, T6, T7>();
    }
}
