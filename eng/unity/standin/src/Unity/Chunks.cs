using System;
using System.Runtime.CompilerServices;
using Unity.Burst.Intrinsics;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Entities.LowLevel.Unsafe;

namespace Unity.Entities
{
    public static class ChangeVersionUtility
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool DidChange(uint changeVersion, uint requiredVersion) => requiredVersion == 0 || (int)(changeVersion - requiredVersion) > 0;
        public const int InitialGlobalSystemVersion = 2;
    }

    public unsafe struct EntityArchetype : IEquatable<EntityArchetype>
    {
        internal ArchetypeData* m_Data;
        public readonly bool Valid => m_Data != null;
        public readonly int ChunkCapacity => m_Data->Capacity;
        public readonly int ChunkCount => Stores.All[m_Data->StoreId].Archetypes[m_Data->Id].Chunks.Count;
        public readonly int TypesCount => m_Data->TypesCount;
        public readonly ulong StableHash { get { var hash = 14695981039346656037ul; for (var i = 0; i < m_Data->TypesCount; i++) hash = (hash ^ TypeManager.GetTypeInfo(m_Data->Types[i]).StableTypeHash) * 1099511628211ul; return hash; } }
        public readonly NativeArray<ComponentType> GetComponentTypes(Allocator allocator = Allocator.Temp)
        {
            var result = new NativeArray<ComponentType>(m_Data->TypesCount, allocator);
            for (var i = 0; i < result.Length; i++) result[i] = ComponentType.FromTypeIndex(m_Data->Types[i]);
            return result;
        }
        public readonly bool Equals(EntityArchetype other) => m_Data == other.m_Data;
        public override readonly bool Equals(object obj) => obj is EntityArchetype other && Equals(other);
        public override readonly int GetHashCode() => ((IntPtr)m_Data).GetHashCode();
        public static bool operator ==(EntityArchetype a, EntityArchetype b) => a.m_Data == b.m_Data;
        public static bool operator !=(EntityArchetype a, EntityArchetype b) => a.m_Data != b.m_Data;
    }

    internal unsafe struct TypeCache
    {
        ArchetypeData* _data;
        int _index;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int Find(ArchetypeData* data, int type)
        {
            if (data != _data)
            {
                _index = type == 0 ? -1 : data->IndexOf(type);
                _data = data;
            }
            return _index;
        }
    }

    public struct EntityTypeHandle
    {
        internal StandIn.Safety m_Safety;
        internal bool Made;
        public void Update(SystemBase system) => Update(ref system.CheckedStateRef);
        public void Update(ref SystemState state) => m_Safety = state.Store.Safe(true);
    }

    public struct ComponentTypeHandle<T>
    {
        internal int m_Type;
        internal uint m_Global;
        internal bool m_ReadOnly;
        internal TypeCache m_Cache;
        internal TypeCache m_ChunkCache;
        internal StandIn.Safety m_Safety;
        public readonly uint GlobalSystemVersion => m_Global;
        public readonly bool IsReadOnly => m_ReadOnly;
        internal ComponentTypeHandle(EntityStore store, bool readOnly, uint global)
        {
            this = default;
            m_Type = TypeManager.GetTypeIndex<T>();
            m_ReadOnly = readOnly;
            m_Global = global;
            m_Safety = store.Safe(readOnly);
        }
        public void Update(SystemBase system) => Update(ref system.CheckedStateRef);
        public void Update(ref SystemState state)
        {
            if (m_Type == 0) throw new InvalidOperationException("ComponentTypeHandle<" + typeof(T).Name + "> was updated before it was made with GetComponentTypeHandle");
            m_Global = state.GlobalSystemVersion;
            m_Safety = state.Store.Safe(m_ReadOnly);
        }
        public override readonly string ToString() => "ComponentTypeHandle<" + typeof(T).Name + ">";
    }

    public struct BufferTypeHandle<T> where T : unmanaged, IBufferElementData
    {
        internal int m_Type;
        internal uint m_Global;
        internal bool m_ReadOnly;
        internal TypeCache m_Cache;
        internal StandIn.Safety m_Safety;
        public readonly uint GlobalSystemVersion => m_Global;
        public readonly bool IsReadOnly => m_ReadOnly;
        internal BufferTypeHandle(EntityStore store, bool readOnly, uint global)
        {
            this = default;
            m_Type = TypeManager.GetTypeIndex<T>();
            m_ReadOnly = readOnly;
            m_Global = global;
            m_Safety = store.Safe(readOnly);
        }
        public void Update(SystemBase system) => Update(ref system.CheckedStateRef);
        public void Update(ref SystemState state)
        {
            if (m_Type == 0) throw new InvalidOperationException("BufferTypeHandle<" + typeof(T).Name + "> was updated before it was made with GetBufferTypeHandle");
            m_Global = state.GlobalSystemVersion;
            m_Safety = state.Store.Safe(m_ReadOnly);
        }
    }

    public struct DynamicComponentTypeHandle
    {
        internal int m_Type;
        internal uint m_Global;
        internal bool m_ReadOnly;
        internal TypeCache m_Cache;
        internal StandIn.Safety m_Safety;
        public readonly uint GlobalSystemVersion => m_Global;
        public readonly bool IsReadOnly => m_ReadOnly;
        public readonly TypeIndex TypeIndex => m_Type;
        internal DynamicComponentTypeHandle(EntityStore store, ComponentType type, uint global)
        {
            this = default;
            m_Type = type.TypeIndex;
            m_ReadOnly = type.AccessModeType == ComponentType.AccessMode.ReadOnly;
            m_Global = global;
            m_Safety = store.Safe(m_ReadOnly);
        }
        public void Update(SystemBase system) => Update(ref system.CheckedStateRef);
        public void Update(ref SystemState state)
        {
            m_Global = state.GlobalSystemVersion;
            m_Safety = state.Store.Safe(m_ReadOnly);
        }
    }

    public struct SharedComponentTypeHandle<T> where T : struct, ISharedComponentData
    {
        internal int m_Type;
        internal TypeCache m_Cache;
        public void Update(SystemBase system) { }
        public void Update(ref SystemState state) { }
    }

    public unsafe struct EnabledMask
    {
        internal ulong* m_Bits;
        internal bool m_ReadOnly;
        public readonly bool IsCreated => m_Bits != null;
        public readonly bool this[int index]
        {
            get => (m_Bits[index >> 6] >> (index & 63) & 1) != 0;
            set
            {
                if (m_ReadOnly) throw new InvalidOperationException("The EnabledMask was made from a read-only handle, but you are writing to it.");
                if (value) m_Bits[index >> 6] |= 1ul << (index & 63);
                else m_Bits[index >> 6] &= ~(1ul << (index & 63));
            }
        }
        public readonly bool GetBit(int index) => this[index];
        public readonly EnabledRefRW<T> GetEnabledRefRW<T>(int index) where T : unmanaged, IEnableableComponent => new EnabledRefRW<T> { m_Bits = m_Bits, m_Index = index };
        public readonly EnabledRefRO<T> GetEnabledRefRO<T>(int index) where T : unmanaged, IEnableableComponent => new EnabledRefRO<T> { m_Bits = m_Bits, m_Index = index };
    }

    public unsafe struct EnabledRefRW<T> where T : unmanaged, IEnableableComponent
    {
        internal ulong* m_Bits;
        internal int m_Index;
        public bool IsValid => m_Bits != null;
        public bool ValueRO => (m_Bits[m_Index >> 6] >> (m_Index & 63) & 1) != 0;
        public bool ValueRW { get => ValueRO; set { if (value) m_Bits[m_Index >> 6] |= 1ul << (m_Index & 63); else m_Bits[m_Index >> 6] &= ~(1ul << (m_Index & 63)); } }
    }

    public unsafe struct EnabledRefRO<T> where T : unmanaged, IEnableableComponent
    {
        internal ulong* m_Bits;
        internal int m_Index;
        public bool IsValid => m_Bits != null;
        public bool ValueRO => (m_Bits[m_Index >> 6] >> (m_Index & 63) & 1) != 0;
    }

    public readonly unsafe struct RefRW<T> where T : unmanaged
    {
        internal readonly T* Data;
        public RefRW(T* data) => Data = data;
        public bool IsValid => Data != null;
        public ref T ValueRW => ref *Data;
        public ref readonly T ValueRO => ref *Data;
    }

    public readonly unsafe struct RefRO<T> where T : unmanaged
    {
        internal readonly T* Data;
        public RefRO(T* data) => Data = data;
        public bool IsValid => Data != null;
        public ref readonly T ValueRO => ref *Data;
    }

    public unsafe struct ArchetypeChunk : IEquatable<ArchetypeChunk>
    {
        internal Chunk* m_Chunk;

        public readonly int Count => m_Chunk->Count;
        public readonly int ChunkEntityCount => m_Chunk->Count;
        public readonly int Capacity => m_Chunk->Arch->Capacity;
        public readonly bool Full => m_Chunk->Count == m_Chunk->Arch->Capacity;
        public readonly ulong SequenceNumber => m_Chunk->Sequence;
        public readonly EntityArchetype Archetype => new EntityArchetype { m_Data = m_Chunk->Arch };
        public static ArchetypeChunk Null => default;
        public readonly bool Equals(ArchetypeChunk other) => m_Chunk == other.m_Chunk;
        public override readonly bool Equals(object obj) => obj is ArchetypeChunk other && Equals(other);
        public override readonly int GetHashCode() => ((IntPtr)m_Chunk).GetHashCode();
        public static bool operator ==(ArchetypeChunk a, ArchetypeChunk b) => a.m_Chunk == b.m_Chunk;
        public static bool operator !=(ArchetypeChunk a, ArchetypeChunk b) => a.m_Chunk != b.m_Chunk;
        public readonly bool Invalid() => m_Chunk == null || m_Chunk->Arch == null;

        readonly ArchetypeData* Data
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => m_Chunk->Arch;
        }

        public readonly uint GetOrderVersion() => m_Chunk->Versions[0];
        public readonly bool DidOrderChange(uint version) => ChangeVersionUtility.DidChange(GetOrderVersion(), version);

        public readonly bool Has<T>(ref ComponentTypeHandle<T> handle) => handle.m_Cache.Find(Data, handle.m_Type) >= 0;
        public readonly bool Has<T>(ref BufferTypeHandle<T> handle) where T : unmanaged, IBufferElementData => handle.m_Cache.Find(Data, handle.m_Type) >= 0;
        public readonly bool Has<T>(BufferTypeHandle<T> handle) where T : unmanaged, IBufferElementData => handle.m_Cache.Find(Data, handle.m_Type) >= 0;
        public readonly bool Has(ref DynamicComponentTypeHandle handle) => Fresh(ref handle).m_Cache.Find(Data, handle.m_Type) >= 0;
        public readonly bool Has<T>() => Data->IndexOf(TypeManager.GetTypeIndex<T>()) >= 0;
        public readonly bool Has<T>(SharedComponentTypeHandle<T> handle) where T : struct, ISharedComponentData => handle.m_Cache.Find(Data, handle.m_Type) >= 0;
        public readonly bool HasChunkComponent<T>(ref ComponentTypeHandle<T> handle) => handle.m_ChunkCache.Find(Data, handle.m_Type | TypeIndex.ChunkFlag) >= 0;
        public readonly bool HasChunkComponent<T>() => Data->IndexOf(TypeManager.MakeChunkComponentTypeIndex(TypeManager.GetTypeIndex<T>())) >= 0;

        readonly uint Version(int at) => at < 0 ? 0 : m_Chunk->Versions[at];
        public readonly uint GetChangeVersion<T>(ref ComponentTypeHandle<T> handle) => Version(handle.m_Cache.Find(Data, handle.m_Type));
        public readonly uint GetChangeVersion<T>(ref BufferTypeHandle<T> handle) where T : unmanaged, IBufferElementData => Version(handle.m_Cache.Find(Data, handle.m_Type));
        public readonly uint GetChangeVersion(ref DynamicComponentTypeHandle handle) => Version(Fresh(ref handle).m_Cache.Find(Data, handle.m_Type));
        public readonly bool DidChange<T>(ref ComponentTypeHandle<T> handle, uint version) => ChangeVersionUtility.DidChange(GetChangeVersion(ref handle), version);
        public readonly bool DidChange<T>(ref BufferTypeHandle<T> handle, uint version) where T : unmanaged, IBufferElementData => ChangeVersionUtility.DidChange(GetChangeVersion(ref handle), version);
        public readonly bool DidChange(ref DynamicComponentTypeHandle handle, uint version) => ChangeVersionUtility.DidChange(GetChangeVersion(ref handle), version);

        static void Missing(Type type) => throw new ArgumentException("The chunk does not have " + type.Name);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        readonly byte* Column(int at) => m_Chunk->Buffer + m_Chunk->Arch->Offsets[at];

        public readonly NativeArray<Entity> GetNativeArray(EntityTypeHandle handle)
        {
            handle.m_Safety.Read();
            return new NativeArray<Entity> { m_Buffer = m_Chunk->Buffer, m_Length = m_Chunk->Count, m_AllocatorLabel = Allocator.None, m_Safety = handle.m_Safety };
        }
        public readonly Entity* GetEntityDataPtrRO(EntityTypeHandle handle) { handle.m_Safety.Read(); return m_Chunk->Entities; }

        public readonly NativeArray<T> GetNativeArray<T>(ref ComponentTypeHandle<T> handle) where T : unmanaged, IComponentData
        {
            handle.m_Safety.Read();
            var at = handle.m_Cache.Find(Data, handle.m_Type);
            if (at < 0) return new NativeArray<T> { m_AllocatorLabel = Allocator.None };
            if (Data->Sizes[at] == 0) throw new ArgumentException("ArchetypeChunk.GetNativeArray<" + typeof(T).Name + "> cannot be called on zero-sized components");
            if (!handle.m_ReadOnly) m_Chunk->Versions[at] = handle.m_Global;
            return new NativeArray<T> { m_Buffer = Column(at), m_Length = m_Chunk->Count, m_AllocatorLabel = Allocator.None, m_Safety = handle.m_Safety };
        }

        public readonly T* GetComponentDataPtrRO<T>(ref ComponentTypeHandle<T> handle) where T : unmanaged, IComponentData
        {
            handle.m_Safety.Read();
            var at = handle.m_Cache.Find(Data, handle.m_Type);
            return at < 0 ? null : (T*)Column(at);
        }
        public readonly T* GetRequiredComponentDataPtrRO<T>(ref ComponentTypeHandle<T> handle) where T : unmanaged, IComponentData
        {
            var data = GetComponentDataPtrRO(ref handle);
            if (data == null) Missing(typeof(T));
            return data;
        }
        public readonly T* GetComponentDataPtrRW<T>(ref ComponentTypeHandle<T> handle) where T : unmanaged, IComponentData
        {
            handle.m_Safety.Write();
            var at = handle.m_Cache.Find(Data, handle.m_Type);
            if (at < 0) return null;
            m_Chunk->Versions[at] = handle.m_Global;
            return (T*)Column(at);
        }
        public readonly T* GetRequiredComponentDataPtrRW<T>(ref ComponentTypeHandle<T> handle) where T : unmanaged, IComponentData
        {
            var data = GetComponentDataPtrRW(ref handle);
            if (data == null) Missing(typeof(T));
            return data;
        }

        public readonly NativeArray<T> GetDynamicComponentDataArrayReinterpret<T>(ref DynamicComponentTypeHandle handle, int expectedTypeSize) where T : struct
        {
            handle.m_Safety.Read();
            var at = handle.m_Cache.Find(Data, handle.m_Type);
            if (at < 0) return new NativeArray<T> { m_AllocatorLabel = Allocator.None };
            var size = Data->Sizes[at];
            if (((TypeIndex)handle.m_Type).IsBuffer) throw new ArgumentException("GetDynamicComponentDataArrayReinterpret cannot be called for IBufferElementData");
            if (size == 0) throw new ArgumentException("GetDynamicComponentDataArrayReinterpret cannot be called on zero-sized components");
            if (size != expectedTypeSize) throw new InvalidOperationException("The component is " + size + " bytes, but " + expectedTypeSize + " were expected");
            if (!handle.m_ReadOnly) m_Chunk->Versions[at] = handle.m_Global;
            return new NativeArray<T> { m_Buffer = Column(at), m_Length = m_Chunk->Count * size / Unsafe.SizeOf<T>(), m_AllocatorLabel = Allocator.None, m_Safety = handle.m_Safety };
        }

        public readonly BufferAccessor<T> GetBufferAccessor<T>(ref BufferTypeHandle<T> handle) where T : unmanaged, IBufferElementData => Accessor(ref handle, handle.m_ReadOnly);
        public readonly BufferAccessor<T> GetBufferAccessorRO<T>(ref BufferTypeHandle<T> handle) where T : unmanaged, IBufferElementData => Accessor(ref handle, true);
        public readonly BufferAccessor<T> GetBufferAccessorRW<T>(ref BufferTypeHandle<T> handle) where T : unmanaged, IBufferElementData { handle.m_Safety.Write(); return Accessor(ref handle, false); }

        readonly BufferAccessor<T> Accessor<T>(ref BufferTypeHandle<T> handle, bool readOnly) where T : unmanaged, IBufferElementData
        {
            handle.m_Safety.Read();
            var at = handle.m_Cache.Find(Data, handle.m_Type);
            if (at < 0) return default;
            if (!readOnly) m_Chunk->Versions[at] = handle.m_Global;
            var safety = handle.m_Safety;
            safety.ReadOnly = readOnly;
            return new BufferAccessor<T> { m_Base = Column(at), m_Length = m_Chunk->Count, m_Stride = Data->Sizes[at], m_Inline = Data->Inline[at], m_Safety = safety };
        }

        static ref DynamicComponentTypeHandle Fresh(ref DynamicComponentTypeHandle handle) { handle.m_Safety.Read(); return ref handle; }

        public readonly UnsafeUntypedBufferAccessor GetUntypedBufferAccessor(ref DynamicComponentTypeHandle handle)
        {
            handle.m_Safety.Read();
            var at = handle.m_Cache.Find(Data, handle.m_Type);
            if (at < 0) return default;
            if (!((TypeIndex)handle.m_Type).IsBuffer) throw new ArgumentException("GetUntypedBufferAccessor must be called only for IBufferElementData types");
            if (!handle.m_ReadOnly) m_Chunk->Versions[at] = handle.m_Global;
            ref readonly var info = ref TypeManager.GetTypeInfo(handle.m_Type);
            return new UnsafeUntypedBufferAccessor { m_Base = Column(at), m_Length = m_Chunk->Count, m_Stride = Data->Sizes[at], m_Element = info.ElementSize, m_Inline = info.BufferCapacity, m_Align = info.AlignmentInBytes, m_ReadOnly = handle.m_ReadOnly };
        }

        readonly v128 Bits(int at) => at < 0 ? default : *(v128*)(m_Chunk->Enabled + at * 2);
        public readonly v128 GetEnableableBits<T>(ref ComponentTypeHandle<T> handle) { handle.m_Safety.Read(); return Bits(handle.m_Cache.Find(Data, handle.m_Type)); }
        public readonly v128 GetEnableableBits<T>(ref BufferTypeHandle<T> handle) where T : unmanaged, IBufferElementData { handle.m_Safety.Read(); return Bits(handle.m_Cache.Find(Data, handle.m_Type)); }
        public readonly v128 GetEnableableBits(ref DynamicComponentTypeHandle handle) => Bits(Fresh(ref handle).m_Cache.Find(Data, handle.m_Type));

        readonly EnabledMask Mask(int at, bool readOnly, uint global, int type)
        {
            if (at < 0) return default;
            if (!((TypeIndex)type).IsEnableable) throw new ArgumentException(TypeManager.GetType(type) + " is not enableable");
            if (!readOnly) m_Chunk->Versions[at] = global;
            return new EnabledMask { m_Bits = m_Chunk->Enabled + at * 2, m_ReadOnly = readOnly };
        }
        public readonly EnabledMask GetEnabledMask<T>(ref ComponentTypeHandle<T> handle) where T : unmanaged, IEnableableComponent { handle.m_Safety.Read(); return Mask(handle.m_Cache.Find(Data, handle.m_Type), handle.m_ReadOnly, handle.m_Global, handle.m_Type); }
        public readonly EnabledMask GetEnabledMask<T>(ref BufferTypeHandle<T> handle) where T : unmanaged, IBufferElementData, IEnableableComponent { handle.m_Safety.Read(); return Mask(handle.m_Cache.Find(Data, handle.m_Type), handle.m_ReadOnly, handle.m_Global, handle.m_Type); }
        public readonly EnabledMask GetEnabledMask(ref DynamicComponentTypeHandle handle) => Mask(Fresh(ref handle).m_Cache.Find(Data, handle.m_Type), handle.m_ReadOnly, handle.m_Global, handle.m_Type);

        readonly bool Enabled(int at, int index)
        {
            if ((uint)index >= (uint)m_Chunk->Count) throw new ArgumentException("Entity index " + index + " is outside of the chunk's " + m_Chunk->Count + " entities");
            return at >= 0 && (m_Chunk->Enabled[at * 2 + (index >> 6)] >> (index & 63) & 1) != 0;
        }
        public readonly bool IsComponentEnabled<T>(ref ComponentTypeHandle<T> handle, int index) where T : unmanaged, IEnableableComponent => Enabled(handle.m_Cache.Find(Data, handle.m_Type), index);
        public readonly bool IsComponentEnabled(ref DynamicComponentTypeHandle handle, int index) => Enabled(Fresh(ref handle).m_Cache.Find(Data, handle.m_Type), index);
        readonly void Enable(int at, int index, bool value, uint global, bool readOnly)
        {
            if (readOnly) throw new InvalidOperationException("SetComponentEnabled was given a read-only handle");
            if ((uint)index >= (uint)m_Chunk->Count) throw new ArgumentException("Entity index " + index + " is outside of the chunk's " + m_Chunk->Count + " entities");
            if (at < 0) return;
            m_Chunk->Versions[at] = global;
            if (value) m_Chunk->Enabled[at * 2 + (index >> 6)] |= 1ul << (index & 63);
            else m_Chunk->Enabled[at * 2 + (index >> 6)] &= ~(1ul << (index & 63));
        }
        public readonly void SetComponentEnabled<T>(ref ComponentTypeHandle<T> handle, int index, bool value) where T : unmanaged, IEnableableComponent { handle.m_Safety.Write(); Enable(handle.m_Cache.Find(Data, handle.m_Type), index, value, handle.m_Global, handle.m_ReadOnly); }
        public readonly void SetComponentEnabled(ref DynamicComponentTypeHandle handle, int index, bool value) => Enable(Fresh(ref handle).m_Cache.Find(Data, handle.m_Type), index, value, handle.m_Global, handle.m_ReadOnly);

        public readonly T GetChunkComponentData<T>(ref ComponentTypeHandle<T> handle) where T : unmanaged, IComponentData
        {
            handle.m_Safety.Read();
            var at = handle.m_ChunkCache.Find(Data, handle.m_Type | TypeIndex.ChunkFlag);
            if (at < 0) Missing(typeof(T));
            return *(T*)(m_Chunk->Components + Data->ChunkOffsets[at]);
        }
        public readonly ref T GetChunkComponentDataRW<T>(ref ComponentTypeHandle<T> handle) where T : unmanaged, IComponentData
        {
            handle.m_Safety.Write();
            var at = handle.m_ChunkCache.Find(Data, handle.m_Type | TypeIndex.ChunkFlag);
            if (at < 0) Missing(typeof(T));
            m_Chunk->Versions[at] = handle.m_Global;
            return ref *(T*)(m_Chunk->Components + Data->ChunkOffsets[at]);
        }
        public readonly ref readonly T GetChunkComponentRefRO<T>(ref ComponentTypeHandle<T> handle) where T : unmanaged, IComponentData
        {
            var at = handle.m_ChunkCache.Find(Data, handle.m_Type | TypeIndex.ChunkFlag);
            if (at < 0) Missing(typeof(T));
            return ref *(T*)(m_Chunk->Components + Data->ChunkOffsets[at]);
        }
        public readonly void SetChunkComponentData<T>(ref ComponentTypeHandle<T> handle, T value) where T : unmanaged, IComponentData => GetChunkComponentDataRW(ref handle) = value;

        public readonly T GetSharedComponent<T>(SharedComponentTypeHandle<T> handle) where T : struct, ISharedComponentData
        {
            var at = Data->IndexOf(TypeManager.GetTypeIndex<T>());
            var value = m_Chunk->Shared[at - Data->FirstShared];
            return value == 0 ? default : (T)Stores.All[m_Chunk->StoreId].SharedOf(TypeManager.GetTypeIndex<T>()).Values[value];
        }
        public readonly int GetSharedComponentIndex<T>(SharedComponentTypeHandle<T> handle) where T : struct, ISharedComponentData
        {
            var at = Data->IndexOf(TypeManager.GetTypeIndex<T>());
            return at < 0 ? -1 : m_Chunk->Shared[at - Data->FirstShared];
        }
        public readonly T GetSharedComponent<T>() where T : struct, ISharedComponentData => GetSharedComponent(default(SharedComponentTypeHandle<T>));
    }

    public unsafe struct BufferAccessor<T> where T : unmanaged, IBufferElementData
    {
        internal byte* m_Base;
        internal int m_Length, m_Stride, m_Inline;
        internal StandIn.Safety m_Safety;
        public readonly int Length => m_Length;
        public readonly DynamicBuffer<T> this[int index]
        {
            get
            {
                m_Safety.Read();
                if ((uint)index >= (uint)m_Length) throw new InvalidOperationException("index " + index + " out of range in LowLevelBufferAccessor of length " + m_Length);
                return new DynamicBuffer<T> { m_Header = (BufferHeader*)(m_Base + (long)index * m_Stride), m_Inline = m_Inline, m_Safety = m_Safety };
            }
        }
    }

    public unsafe struct DynamicBuffer<T> where T : unmanaged
    {
        internal BufferHeader* m_Header;
        internal int m_Inline;
        internal StandIn.Safety m_Safety;

        public readonly bool IsCreated => m_Header != null;
        public int Length { readonly get { m_Safety.Read(); return m_Header->Length; } set => ResizeUninitialized(value); }
        public readonly bool IsEmpty => !IsCreated || Length == 0;
        public int Capacity
        {
            readonly get { m_Safety.Read(); return m_Header->Capacity; }
            set
            {
                m_Safety.Write();
                if (value < m_Header->Length) throw new InvalidOperationException("Capacity " + value + " can't be set smaller than Length " + m_Header->Length);
                BufferHeader.SetCapacity(m_Header, value, sizeof(T), UnsafeUtility.AlignOf<T>(), m_Inline);
            }
        }

        readonly T* At(int index)
        {
            if ((uint)index >= (uint)m_Header->Length) throw new IndexOutOfRangeException("Index " + index + " is out of range in DynamicBuffer of '" + m_Header->Length + "' Length.");
            return (T*)BufferHeader.Data(m_Header) + index;
        }

        public T this[int index]
        {
            readonly get { m_Safety.Read(); return *At(index); }
            set { m_Safety.Write(); *At(index) = value; }
        }
        public readonly ref T ElementAt(int index) { m_Safety.Write(); return ref *At(index); }
        public readonly void* GetUnsafePtr() { m_Safety.Write(); return BufferHeader.Data(m_Header); }
        public readonly void* GetUnsafeReadOnlyPtr() { m_Safety.Read(); return BufferHeader.Data(m_Header); }

        public readonly void ResizeUninitialized(int length)
        {
            m_Safety.Write();
            if (length < 0) throw new ArgumentOutOfRangeException(nameof(length));
            BufferHeader.EnsureCapacity(m_Header, length, sizeof(T), UnsafeUtility.AlignOf<T>(), m_Inline);
            m_Header->Length = length;
        }
        public readonly void Resize(int length, NativeArrayOptions options)
        {
            var before = m_Header->Length;
            ResizeUninitialized(length);
            if (options == NativeArrayOptions.ClearMemory && length > before) UnsafeUtility.MemClear((T*)BufferHeader.Data(m_Header) + before, (long)(length - before) * sizeof(T));
        }
        public readonly void EnsureCapacity(int length) { m_Safety.Write(); BufferHeader.EnsureCapacity(m_Header, length, sizeof(T), UnsafeUtility.AlignOf<T>(), m_Inline); }
        public readonly void Clear() { m_Safety.Write(); m_Header->Length = 0; }
        public readonly void TrimExcess()
        {
            m_Safety.Write();
            var old = m_Header->Pointer;
            var length = m_Header->Length;
            if (length == m_Header->Capacity || old == null) return;
            var inside = length <= m_Inline;
            var next = inside ? (byte*)(m_Header + 1) : (byte*)StandIn.Heap.Alloc((long)length * sizeof(T), UnsafeUtility.AlignOf<T>(), (int)Allocator.Persistent);
            if (length > 0) Buffer.MemoryCopy(old, next, (long)length * sizeof(T), (long)length * sizeof(T));
            m_Header->Capacity = Math.Max(length, m_Inline);
            m_Header->Pointer = inside ? null : next;
            StandIn.Heap.Release(old, (int)Allocator.Persistent);
        }
        public readonly int Add(T element)
        {
            m_Safety.Write();
            var at = m_Header->Length;
            ResizeUninitialized(at + 1);
            ((T*)BufferHeader.Data(m_Header))[at] = element;
            return at;
        }
        public readonly void Insert(int index, T element)
        {
            m_Safety.Write();
            var length = m_Header->Length;
            if ((uint)index > (uint)length) throw new IndexOutOfRangeException();
            ResizeUninitialized(length + 1);
            var data = (T*)BufferHeader.Data(m_Header);
            UnsafeUtility.MemMove(data + index + 1, data + index, (long)sizeof(T) * (length - index));
            data[index] = element;
        }
        public readonly void AddRange(NativeArray<T> elements)
        {
            m_Safety.Write();
            var at = m_Header->Length;
            ResizeUninitialized(at + elements.Length);
            UnsafeUtility.MemCpy((T*)BufferHeader.Data(m_Header) + at, elements.GetUnsafeReadOnlyPtr(), (long)elements.Length * sizeof(T));
        }
        public readonly void RemoveRange(int index, int count)
        {
            m_Safety.Write();
            var length = m_Header->Length;
            if ((uint)index > (uint)length || count < 0 || index + count > length) throw new IndexOutOfRangeException("Index " + index + " and count " + count + " are out of range in DynamicBuffer of '" + length + "' Length.");
            var data = (T*)BufferHeader.Data(m_Header);
            UnsafeUtility.MemMove(data + index, data + index + count, (long)sizeof(T) * (length - index - count));
            m_Header->Length -= count;
        }
        public readonly void RemoveRangeSwapBack(int index, int count)
        {
            m_Safety.Write();
            var length = m_Header->Length;
            var data = (T*)BufferHeader.Data(m_Header);
            var copy = Math.Min(count, length - index - count);
            if (copy > 0) UnsafeUtility.MemMove(data + index, data + length - copy, (long)copy * sizeof(T));
            m_Header->Length -= count;
        }
        public readonly void RemoveAt(int index) => RemoveRange(index, 1);
        public readonly void RemoveAtSwapBack(int index)
        {
            m_Safety.Write();
            *At(index) = *At(m_Header->Length - 1);
            m_Header->Length--;
        }
        public readonly void CopyFrom(NativeArray<T> array) { ResizeUninitialized(array.Length); UnsafeUtility.MemCpy(BufferHeader.Data(m_Header), array.GetUnsafeReadOnlyPtr(), (long)array.Length * sizeof(T)); }
        public readonly void CopyFrom(DynamicBuffer<T> other) { ResizeUninitialized(other.Length); UnsafeUtility.MemCpy(BufferHeader.Data(m_Header), BufferHeader.Data(other.m_Header), (long)other.Length * sizeof(T)); }
        public readonly void CopyFrom(T[] array) { ResizeUninitialized(array.Length); for (var i = 0; i < array.Length; i++) ((T*)BufferHeader.Data(m_Header))[i] = array[i]; }
        public readonly NativeArray<T> AsNativeArray() { m_Safety.Read(); return new NativeArray<T> { m_Buffer = BufferHeader.Data(m_Header), m_Length = m_Header->Length, m_AllocatorLabel = Allocator.None, m_Safety = m_Safety }; }
        public readonly NativeArray<T> ToNativeArray(AllocatorManager.AllocatorHandle allocator) => new NativeArray<T>(AsNativeArray(), allocator.ToAllocator);
        public readonly DynamicBuffer<U> Reinterpret<U>() where U : unmanaged
        {
            if (sizeof(U) != sizeof(T)) throw new InvalidOperationException("Types are of different sizes");
            return new DynamicBuffer<U> { m_Header = m_Header, m_Inline = m_Inline, m_Safety = m_Safety };
        }
        public readonly NativeArray<T>.Enumerator GetEnumerator() => AsNativeArray().GetEnumerator();
    }

    public unsafe struct ComponentLookup<T> where T : unmanaged, IComponentData
    {
        internal int m_Store;
        internal int m_Type;
        internal uint m_Global;
        internal bool m_ReadOnly;
        internal ComponentLookup(EntityStore store, bool readOnly) { m_Store = store.Id; m_Type = TypeManager.GetTypeIndex<T>(); m_ReadOnly = readOnly; m_Global = store.GlobalSystemVersion; }
        public void Update(SystemBase system) => Update(ref system.CheckedStateRef);
        public void Update(ref SystemState state) => m_Global = state.GlobalSystemVersion;
        readonly T* Find(Entity entity, bool write, out Chunk* chunk, out int at)
        {
            var store = Stores.All[m_Store];
            chunk = null;
            at = -1;
            if (!store.Exists(entity)) return null;
            chunk = store.Chunks[entity.Index];
            at = chunk->Arch->IndexOf(m_Type);
            if (at < 0) return null;
            if (write)
            {
                if (m_ReadOnly) throw new InvalidOperationException("The ComponentLookup is read-only");
                chunk->Versions[at] = m_Global;
            }
            return (T*)(chunk->Buffer + chunk->Arch->Offsets[at]) + (chunk->Arch->Sizes[at] == 0 ? 0 : store.Rows[entity.Index]);
        }
        public readonly bool HasComponent(Entity entity) => Find(entity, false, out _, out _) != null;
        public readonly bool HasComponent(Entity entity, out bool entityExists) { entityExists = Stores.All[m_Store].Exists(entity); return HasComponent(entity); }
        public readonly bool EntityExists(Entity entity) => Stores.All[m_Store].Exists(entity);
        public readonly bool TryGetComponent(Entity entity, out T component)
        {
            var at = Find(entity, false, out _, out _);
            component = at == null ? default : *at;
            return at != null;
        }
        public T this[Entity entity]
        {
            readonly get { var at = Find(entity, false, out _, out _); return at != null ? *at : throw new ArgumentException("A component with type:" + typeof(T).Name + " has not been added to the entity."); }
            set { var at = Find(entity, true, out _, out _); if (at == null) throw new ArgumentException("A component with type:" + typeof(T).Name + " has not been added to the entity."); *at = value; }
        }
        public readonly RefRW<T> GetRefRW(Entity entity) => new RefRW<T>(Find(entity, true, out _, out _));
        public readonly RefRO<T> GetRefRO(Entity entity) => new RefRO<T>(Find(entity, false, out _, out _));
        public readonly bool DidChange(Entity entity, uint version) { Find(entity, false, out var chunk, out var at); return at >= 0 && ChangeVersionUtility.DidChange(chunk->Versions[at], version); }
        public readonly bool IsComponentEnabled(Entity entity)
        {
            Find(entity, false, out var chunk, out var at);
            var row = Stores.All[m_Store].Rows[entity.Index];
            return at >= 0 && (chunk->Enabled[at * 2 + (row >> 6)] >> (row & 63) & 1) != 0;
        }
        public readonly void SetComponentEnabled(Entity entity, bool value)
        {
            Find(entity, true, out var chunk, out var at);
            if (at < 0) throw new ArgumentException("The entity does not have " + typeof(T).Name);
            new EnabledMask { m_Bits = chunk->Enabled + at * 2 }.GetEnabled(Stores.All[m_Store].Rows[entity.Index], value);
        }
    }

    static class EnabledMaskExtensions
    {
        public static void GetEnabled(this EnabledMask mask, int row, bool value) => mask[row] = value;
    }

    public unsafe struct BufferLookup<T> where T : unmanaged, IBufferElementData
    {
        internal int m_Store;
        internal int m_Type;
        internal uint m_Global;
        internal bool m_ReadOnly;
        internal StandIn.Safety m_Safety;
        internal BufferLookup(EntityStore store, bool readOnly) { m_Store = store.Id; m_Type = TypeManager.GetTypeIndex<T>(); m_ReadOnly = readOnly; m_Global = store.GlobalSystemVersion; m_Safety = store.Safe(readOnly); }
        public void Update(SystemBase system) => Update(ref system.CheckedStateRef);
        public void Update(ref SystemState state) { m_Global = state.GlobalSystemVersion; m_Safety = state.Store.Safe(m_ReadOnly); }
        readonly bool Find(Entity entity, out Chunk* chunk, out int at)
        {
            var store = Stores.All[m_Store];
            chunk = null;
            at = -1;
            if (!store.Exists(entity)) return false;
            chunk = store.Chunks[entity.Index];
            at = chunk->Arch->IndexOf(m_Type);
            return at >= 0;
        }
        public readonly bool HasBuffer(Entity entity) => Find(entity, out _, out _);
        public readonly bool HasBuffer(Entity entity, out bool entityExists) { entityExists = Stores.All[m_Store].Exists(entity); return HasBuffer(entity); }
        public readonly bool TryGetBuffer(Entity entity, out DynamicBuffer<T> buffer)
        {
            buffer = default;
            if (!HasBuffer(entity)) return false;
            buffer = this[entity];
            return true;
        }
        public readonly DynamicBuffer<T> this[Entity entity]
        {
            get
            {
                m_Safety.Read();
                if (!Find(entity, out var chunk, out var at)) throw new ArgumentException("A buffer with type:" + typeof(T).Name + " has not been added to the entity.");
                if (!m_ReadOnly) chunk->Versions[at] = m_Global;
                return new DynamicBuffer<T> { m_Header = (BufferHeader*)(chunk->Buffer + chunk->Arch->Offsets[at] + (long)Stores.All[m_Store].Rows[entity.Index] * chunk->Arch->Sizes[at]), m_Inline = chunk->Arch->Inline[at], m_Safety = m_Safety };
            }
        }
        public readonly bool DidChange(Entity entity, uint version) => Find(entity, out var chunk, out var at) && ChangeVersionUtility.DidChange(chunk->Versions[at], version);
    }

    public struct EntityStorageInfo
    {
        public ArchetypeChunk Chunk;
        public int IndexInChunk;
    }

    public unsafe struct EntityStorageInfoLookup
    {
        internal int m_Store;
        public void Update(SystemBase system) => Update(ref system.CheckedStateRef);
        public void Update(ref SystemState state) => m_Store = state.Store.Id;
        public readonly bool Exists(Entity entity) => Stores.All[m_Store].Exists(entity);
        public readonly EntityStorageInfo this[Entity entity]
        {
            get
            {
                var store = Stores.All[m_Store];
                return new EntityStorageInfo { Chunk = new ArchetypeChunk { m_Chunk = store.ChunkOf(entity) }, IndexInChunk = store.Rows[entity.Index] };
            }
        }
    }
}

namespace Unity.Entities.LowLevel.Unsafe
{
    public unsafe struct UnsafeUntypedBufferAccessor
    {
        internal byte* m_Base;
        internal int m_Length, m_Stride, m_Element, m_Inline, m_Align;
        internal bool m_ReadOnly;
        public readonly int Length => m_Length;
        public readonly int ElementSize => m_Element;
        readonly BufferHeader* Header(int index)
        {
            if ((uint)index >= (uint)m_Length) throw new InvalidOperationException("index " + index + " out of range in UnsafeUntypedBufferAccessor of length " + m_Length);
            return (BufferHeader*)(m_Base + (long)index * m_Stride);
        }
        readonly void Write() { if (m_ReadOnly) throw new InvalidOperationException("The buffer accessor is read-only, but you are writing to it."); }
        public readonly void* GetUnsafeReadOnlyPtr(int index) => BufferHeader.Data(Header(index));
        public readonly void* GetUnsafePtr(int index) { Write(); return BufferHeader.Data(Header(index)); }
        public readonly void* GetUnsafeReadOnlyPtrAndLength(int index, out int length) { var header = Header(index); length = header->Length; return BufferHeader.Data(header); }
        public readonly void* GetUnsafePtrAndLength(int index, out int length) { Write(); return GetUnsafeReadOnlyPtrAndLength(index, out length); }
        public readonly int GetBufferLength(int index) => Header(index)->Length;
        public readonly int GetBufferCapacity(int index) => Header(index)->Capacity;
        public readonly void ResizeUninitialized(int index, int length)
        {
            Write();
            var header = Header(index);
            BufferHeader.EnsureCapacity(header, length, m_Element, m_Align, m_Inline);
            header->Length = length;
        }
        public readonly void SetCapacity(int index, int capacity) { Write(); BufferHeader.SetCapacity(Header(index), capacity, m_Element, m_Align, m_Inline); }
    }
}
