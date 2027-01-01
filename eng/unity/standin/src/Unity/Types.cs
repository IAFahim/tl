using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;

namespace Unity.Entities
{
    public struct Entity : IEquatable<Entity>, IComparable<Entity>
    {
        public int Index;
        public int Version;
        public static Entity Null => default;
        public static bool operator ==(Entity a, Entity b) => a.Index == b.Index && a.Version == b.Version;
        public static bool operator !=(Entity a, Entity b) => !(a == b);
        public readonly int CompareTo(Entity other) => Index - other.Index;
        public override readonly bool Equals(object obj) => obj is Entity other && Equals(other);
        public readonly bool Equals(Entity other) => other.Index == Index && other.Version == Version;
        public override readonly int GetHashCode() => Index;
        public override readonly string ToString() => Equals(Null) ? "Entity.Null" : "Entity(" + Index + ":" + Version + ")";
    }

    public struct Disabled : IComponentData { }
    public struct Prefab : IComponentData { }
    public struct Simulate : IComponentData, IEnableableComponent { }
    public struct SystemInstance : IComponentData { internal int Id; }
    public struct ChunkHeader : IComponentData { public ArchetypeChunk ArchetypeChunk; }
    [InternalBufferCapacity(1)]
    public struct LinkedEntityGroup : IBufferElementData
    {
        public Entity Value;
        public static implicit operator LinkedEntityGroup(Entity e) => new LinkedEntityGroup { Value = e };
    }

    public struct TypeIndex : IComparable<TypeIndex>, IEquatable<TypeIndex>
    {
        public int Value;
        internal const int IndexMask = 0x003FFFFF;
        internal const int BufferFlag = 1 << 24;
        internal const int ZeroSizedFlag = 1 << 25;
        internal const int EnableableFlag = 1 << 26;
        internal const int CleanupFlag = 1 << 27;
        internal const int SharedFlag = 1 << 28;
        internal const int ChunkFlag = 1 << 29;
        public static TypeIndex Null => default;
        public readonly int Index => Value & IndexMask;
        public readonly bool IsBuffer => (Value & BufferFlag) != 0;
        public readonly bool IsZeroSized => (Value & ZeroSizedFlag) != 0;
        public readonly bool IsEnableable => (Value & EnableableFlag) != 0;
        public readonly bool IsSharedComponentType => (Value & SharedFlag) != 0;
        public readonly bool IsCleanupComponent => (Value & CleanupFlag) != 0;
        public readonly bool IsChunkComponent => (Value & ChunkFlag) != 0;
        public readonly bool IsComponentType => (Value & (BufferFlag | SharedFlag)) == 0;
        public readonly bool IsManagedType => false;
        public static implicit operator int(TypeIndex index) => index.Value;
        public static implicit operator TypeIndex(int value) => new TypeIndex { Value = value };
        public readonly int CompareTo(TypeIndex other) => Value.CompareTo(other.Value);
        public readonly bool Equals(TypeIndex other) => Value == other.Value;
        public override readonly bool Equals(object obj) => obj is TypeIndex other && Equals(other);
        public override readonly int GetHashCode() => Value;
        public static bool operator ==(TypeIndex a, TypeIndex b) => a.Value == b.Value;
        public static bool operator !=(TypeIndex a, TypeIndex b) => a.Value != b.Value;
        public override readonly string ToString() => TypeManager.GetType(this)?.Name ?? "null";
    }

    public static unsafe class TypeManager
    {
        public const int MaximumChunkCapacity = 128;
        public const int DefaultBufferCapacityNumerator = 128;

        public enum TypeCategory { ComponentData, BufferData, ISharedComponentData, EntityData, UnityEngineObject }

        public struct TypeInfo
        {
            public TypeIndex TypeIndex;
            public int SizeInChunk;
            public int ElementSize;
            public int BufferCapacity;
            public int AlignmentInBytes;
            public int AlignmentInChunkInBytes;
            public int MaximumChunkCapacity;
            public TypeCategory Category;
            public ulong StableTypeHash;
            public bool HasEntities;
            internal int[] EntityOffsets;
            public readonly Type Type => TypeManager.GetType(TypeIndex);
            public readonly int TypeSize => SizeInChunk;
            public readonly bool IsZeroSized => TypeIndex.IsZeroSized;
            public readonly bool EnableableType => TypeIndex.IsEnableable;
            public readonly string DebugTypeName => Type?.FullName ?? "null";
        }

        static readonly object Gate = new object();
        static readonly ConcurrentDictionary<Type, TypeIndex> Indices = new ConcurrentDictionary<Type, TypeIndex>();
        static TypeInfo[] infos = new TypeInfo[256];
        static Type[] types = new Type[256];
        static int count = 1;

        static class Slot<T> { public static readonly TypeIndex Value = GetTypeIndex(typeof(T)); }

        static TypeManager() => GetTypeIndex(typeof(Entity));

        public static void Initialize() { }
        public static int GetTypeCount() => count;
        public static TypeInfo[] AllTypes { get { lock (Gate) return infos.AsSpan(1, count - 1).ToArray(); } }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static TypeIndex GetTypeIndex<T>() => Slot<T>.Value;

        public static TypeIndex GetTypeIndex(Type type)
        {
            if (Indices.TryGetValue(type, out var known)) return known;
            lock (Gate)
            {
                if (Indices.TryGetValue(type, out known)) return known;
                var info = Describe(type, count);
                if (count == infos.Length)
                {
                    Array.Resize(ref infos, count * 2);
                    Array.Resize(ref types, count * 2);
                }
                infos[count] = info;
                types[count] = type;
                count++;
                Indices[type] = info.TypeIndex;
                return info.TypeIndex;
            }
        }

        static TypeInfo Describe(Type type, int index)
        {
            var info = new TypeInfo { MaximumChunkCapacity = int.MaxValue, EntityOffsets = Array.Empty<int>() };
            var value = index;
            if (type == typeof(Entity)) info.Category = TypeCategory.EntityData;
            else if (typeof(IBufferElementData).IsAssignableFrom(type)) { info.Category = TypeCategory.BufferData; value |= TypeIndex.BufferFlag; }
            else if (typeof(ISharedComponentData).IsAssignableFrom(type)) { info.Category = TypeCategory.ISharedComponentData; value |= TypeIndex.SharedFlag; }
            else if (typeof(IComponentData).IsAssignableFrom(type)) info.Category = TypeCategory.ComponentData;
            else throw new ArgumentException("Tried to get a TypeIndex for " + type + " which is not an IComponentData, IBufferElementData or ISharedComponentData");
            if (type.IsGenericType && !AppDomain.CurrentDomain.GetAssemblies().Any(assembly => assembly.GetCustomAttributes<RegisterGenericComponentTypeAttribute>().Any(one => one.ConcreteType == type)))
                throw new ArgumentException("For generic components, register with [RegisterGenericComponentType]: " + type);
            if (!type.IsValueType) throw new NotSupportedException("Managed components are not in the stand-in: " + type);
            var plain = UnsafeUtility.IsUnmanaged(type);
            if (!plain && info.Category != TypeCategory.ISharedComponentData) throw new ArgumentException(type + " is a managed struct component");
            var fields = type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            var size = plain ? UnsafeUtility.SizeOf(type) : 8;
            var empty = fields.Length == 0 && size == 1;
            if (typeof(IEnableableComponent).IsAssignableFrom(type)) value |= TypeIndex.EnableableFlag;
            if (typeof(ICleanupComponentData).IsAssignableFrom(type) || typeof(ICleanupBufferElementData).IsAssignableFrom(type) || typeof(ICleanupSharedComponentData).IsAssignableFrom(type)) value |= TypeIndex.CleanupFlag;
            info.AlignmentInBytes = plain ? UnsafeUtility.AlignOf(type) : 8;
            info.AlignmentInChunkInBytes = info.AlignmentInBytes;
            info.ElementSize = size;
            switch (info.Category)
            {
                case TypeCategory.BufferData:
                    if (empty) throw new ArgumentException("Buffer element type " + type + " cannot be empty");
                    var capacity = type.GetCustomAttribute<InternalBufferCapacityAttribute>();
                    info.BufferCapacity = capacity != null ? capacity.Capacity : DefaultBufferCapacityNumerator / size;
                    if (info.BufferCapacity < 0) throw new ArgumentException("InternalBufferCapacity of " + type + " is negative");
                    info.SizeInChunk = sizeof(BufferHeader) + info.BufferCapacity * size;
                    info.AlignmentInChunkInBytes = Math.Max(8, info.AlignmentInBytes);
                    break;
                case TypeCategory.ISharedComponentData:
                    info.SizeInChunk = size;
                    break;
                default:
                    if (empty)
                    {
                        value |= TypeIndex.ZeroSizedFlag;
                        info.ElementSize = 0;
                    }
                    info.SizeInChunk = info.ElementSize;
                    break;
            }
            if (info.SizeInChunk > ushort.MaxValue) throw new ArgumentException(type + " takes " + info.SizeInChunk + " bytes per entity");
            var most = type.GetCustomAttribute<MaximumChunkCapacityAttribute>();
            if (most != null) info.MaximumChunkCapacity = most.Capacity;
            info.TypeIndex = value;
            var hash = 14695981039346656037ul;
            foreach (var c in type.FullName) hash = (hash ^ c) * 1099511628211ul;
            info.StableTypeHash = hash;
            if (plain && type != typeof(Entity))
            {
                var offsets = new List<int>();
                Entities(type, 0, offsets);
                info.EntityOffsets = offsets.ToArray();
                info.HasEntities = offsets.Count != 0;
            }
            return info;
        }

        static void Entities(Type type, int at, List<int> offsets)
        {
            if (type.IsPrimitive || type.IsEnum || type.IsPointer) return;
            foreach (var field in type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
            {
                var inner = field.FieldType;
                if (inner == type || inner.IsPrimitive || inner.IsEnum || inner.IsPointer || !inner.IsValueType) continue;
                var offset = at + StandIn.Fields.OffsetOf(field);
                if (inner == typeof(Entity)) { if (!offsets.Contains(offset)) offsets.Add(offset); }
                else Entities(inner, offset, offsets);
            }
        }

        public static ref readonly TypeInfo GetTypeInfo(TypeIndex index) => ref infos[index.Index];
        public static ref readonly TypeInfo GetTypeInfo<T>() => ref infos[GetTypeIndex<T>().Index];
        public static Type GetType(TypeIndex index) => types[index.Index];
        public static bool IsZeroSized(TypeIndex index) => index.IsZeroSized;
        public static bool IsBuffer(TypeIndex index) => index.IsBuffer;
        public static bool IsEnableable(TypeIndex index) => index.IsEnableable;
        public static TypeIndex MakeChunkComponentTypeIndex(TypeIndex index) => index.Value | TypeIndex.ChunkFlag;
        public static Type GetSystemType(SystemTypeIndex index) => StandIn.SystemTypes.Of(index.Index);
        public static SystemTypeIndex GetSystemTypeIndex(Type type) => new SystemTypeIndex { Index = StandIn.SystemTypes.IndexOf(type) };
        public static SystemTypeIndex GetSystemTypeIndex<T>() => GetSystemTypeIndex(typeof(T));
        public static string GetSystemName(Type type) => type.FullName;
    }

    public struct SystemTypeIndex : IEquatable<SystemTypeIndex>
    {
        public int Index;
        public static SystemTypeIndex Null => default;
        public bool Equals(SystemTypeIndex other) => Index == other.Index;
        public override bool Equals(object obj) => obj is SystemTypeIndex other && Equals(other);
        public override int GetHashCode() => Index;
        public static bool operator ==(SystemTypeIndex a, SystemTypeIndex b) => a.Index == b.Index;
        public static bool operator !=(SystemTypeIndex a, SystemTypeIndex b) => a.Index != b.Index;
        public static implicit operator int(SystemTypeIndex index) => index.Index;
    }

    public partial struct ComponentType : IEquatable<ComponentType>
    {
        public enum AccessMode { ReadWrite, ReadOnly, Exclude }
        public TypeIndex TypeIndex;
        public AccessMode AccessModeType;

        public ComponentType(Type type, AccessMode accessModeType = AccessMode.ReadWrite) { TypeIndex = TypeManager.GetTypeIndex(type); AccessModeType = accessModeType; }
        public static ComponentType ReadWrite<T>() => new ComponentType { TypeIndex = TypeManager.GetTypeIndex<T>() };
        public static ComponentType ReadWrite(Type type) => new ComponentType { TypeIndex = TypeManager.GetTypeIndex(type) };
        public static ComponentType ReadWrite(TypeIndex index) => new ComponentType { TypeIndex = index };
        public static ComponentType ReadOnly<T>() => new ComponentType { TypeIndex = TypeManager.GetTypeIndex<T>(), AccessModeType = AccessMode.ReadOnly };
        public static ComponentType ReadOnly(Type type) => new ComponentType { TypeIndex = TypeManager.GetTypeIndex(type), AccessModeType = AccessMode.ReadOnly };
        public static ComponentType ReadOnly(TypeIndex index) => new ComponentType { TypeIndex = index, AccessModeType = AccessMode.ReadOnly };
        public static ComponentType Exclude<T>() => new ComponentType { TypeIndex = TypeManager.GetTypeIndex<T>(), AccessModeType = AccessMode.Exclude };
        public static ComponentType Exclude(Type type) => new ComponentType { TypeIndex = TypeManager.GetTypeIndex(type), AccessModeType = AccessMode.Exclude };
        public static ComponentType ChunkComponent<T>() => new ComponentType { TypeIndex = TypeManager.MakeChunkComponentTypeIndex(TypeManager.GetTypeIndex<T>()) };
        public static ComponentType ChunkComponent(Type type) => new ComponentType { TypeIndex = TypeManager.MakeChunkComponentTypeIndex(TypeManager.GetTypeIndex(type)) };
        public static ComponentType ChunkComponentReadOnly<T>() => new ComponentType { TypeIndex = TypeManager.MakeChunkComponentTypeIndex(TypeManager.GetTypeIndex<T>()), AccessModeType = AccessMode.ReadOnly };
        public static ComponentType ChunkComponentExclude<T>() => new ComponentType { TypeIndex = TypeManager.MakeChunkComponentTypeIndex(TypeManager.GetTypeIndex<T>()), AccessModeType = AccessMode.Exclude };
        public static ComponentType FromTypeIndex(TypeIndex index) => new ComponentType { TypeIndex = index };
        public readonly bool IsBuffer => TypeIndex.IsBuffer;
        public readonly bool IsZeroSized => TypeIndex.IsZeroSized;
        public readonly bool IsEnableable => TypeIndex.IsEnableable;
        public readonly bool IsSharedComponent => TypeIndex.IsSharedComponentType;
        public readonly bool IsChunkComponent => TypeIndex.IsChunkComponent;
        public readonly bool IsComponent => TypeIndex.IsComponentType;
        public readonly bool IsCleanupComponent => TypeIndex.IsCleanupComponent;
        public readonly Type GetManagedType() => TypeManager.GetType(TypeIndex);
        public static implicit operator ComponentType(Type type) => new ComponentType(type);
        public readonly bool Equals(ComponentType other) => TypeIndex == other.TypeIndex && AccessModeType == other.AccessModeType;
        public override readonly bool Equals(object obj) => obj is ComponentType other && Equals(other);
        public override readonly int GetHashCode() => TypeIndex.Value * 5813;
        public static bool operator ==(ComponentType a, ComponentType b) => a.Equals(b);
        public static bool operator !=(ComponentType a, ComponentType b) => !a.Equals(b);
        public override readonly string ToString() => TypeIndex.ToString() + (AccessModeType == AccessMode.ReadOnly ? " [RO]" : AccessModeType == AccessMode.Exclude ? " [S]" : "");
    }

    public struct ComponentTypeSet
    {
        internal FixedList128Bytes<TypeIndex> m_Types;
        FixedList128Bytes<TypeIndex> _more;
        public int Length => m_Types.Length;
        public TypeIndex GetTypeIndex(int i) => m_Types[i];
        public ComponentType GetComponentType(int i) => ComponentType.FromTypeIndex(m_Types[i]);
        public ComponentTypeSet(ComponentType a) : this() { Add(a); }
        public ComponentTypeSet(ComponentType a, ComponentType b) : this() { Add(a); Add(b); }
        public ComponentTypeSet(ComponentType a, ComponentType b, ComponentType c) : this() { Add(a); Add(b); Add(c); }
        public ComponentTypeSet(ComponentType a, ComponentType b, ComponentType c, ComponentType d) : this() { Add(a); Add(b); Add(c); Add(d); }
        public ComponentTypeSet(ComponentType a, ComponentType b, ComponentType c, ComponentType d, ComponentType e) : this() { Add(a); Add(b); Add(c); Add(d); Add(e); }
        public ComponentTypeSet(params ComponentType[] types) : this() { foreach (var type in types) Add(type); }
        public ComponentTypeSet(in FixedList128Bytes<ComponentType> types) : this() { var copy = types; for (var i = 0; i < copy.Length; i++) Add(copy[i]); }
        void Add(ComponentType type)
        {
            if (m_Types.Length == 15) throw new ArgumentException("ComponentTypeSet cannot have more than 15 types");
            m_Types.Add(type.TypeIndex);
        }
    }

    public struct BlobString { internal BlobArray<byte> Data; public int Length => Math.Max(0, Data.Length - 1); public override string ToString() => throw new NotSupportedException(); }

    public unsafe struct BlobArray<T> where T : struct
    {
        internal int m_OffsetPtr;
        internal int m_Length;
        public int Length => m_Length;
        public void* GetUnsafePtr() => m_Length == 0 && m_OffsetPtr == 0 ? null : (byte*)Unsafe.AsPointer(ref m_OffsetPtr) + m_OffsetPtr;
        public ref T this[int index]
        {
            get
            {
                if ((uint)index >= (uint)m_Length) throw new IndexOutOfRangeException("Index " + index + " is out of range Length " + m_Length);
                return ref Unsafe.Add(ref Unsafe.AsRef<T>(GetUnsafePtr()), index);
            }
        }
        public T[] ToArray() { var result = new T[m_Length]; for (var i = 0; i < m_Length; i++) result[i] = this[i]; return result; }
    }

    public unsafe struct BlobPtr<T> where T : struct
    {
        internal int m_OffsetPtr;
        public bool IsValid => m_OffsetPtr != 0;
        public ref T Value => ref Unsafe.AsRef<T>((byte*)Unsafe.AsPointer(ref m_OffsetPtr) + m_OffsetPtr);
    }

    public unsafe struct BlobBuilderArray<T> where T : struct
    {
        void* m_Data;
        int m_Length;
        public BlobBuilderArray(void* data, int length) { m_Data = data; m_Length = length; }
        public int Length => m_Length;
        public void* GetUnsafePtr() => m_Data;
        public ref T this[int index]
        {
            get
            {
                if ((uint)index >= (uint)m_Length) throw new IndexOutOfRangeException("Index " + index + " is out of range of '" + m_Length + "' Length.");
                return ref Unsafe.Add(ref Unsafe.AsRef<T>(m_Data), index);
            }
        }
    }

    public unsafe struct BlobBuilder : IDisposable
    {
        sealed class Work
        {
            public readonly List<(IntPtr At, long Size)> Parts = new List<(IntPtr, long)>();
            public readonly List<(IntPtr Field, int Target)> Patches = new List<(IntPtr, int)>();
        }
        Work m_Work;
        Allocator m_Allocator;
        public BlobBuilder(Allocator allocator, int chunkSize = 65536) { m_Work = new Work(); m_Allocator = allocator; }
        public BlobBuilder(AllocatorManager.AllocatorHandle allocator, int chunkSize = 65536) : this(allocator.ToAllocator, chunkSize) { }
        void* Part(long size)
        {
            var at = StandIn.Heap.Alloc(Math.Max(1, size), 16, (int)m_Allocator);
            UnsafeUtility.MemClear(at, Math.Max(1, size));
            m_Work.Parts.Add(((IntPtr)at, size));
            return at;
        }
        public ref T ConstructRoot<T>() where T : struct => ref Unsafe.AsRef<T>(Part(Unsafe.SizeOf<T>()));
        public BlobBuilderArray<T> Allocate<T>(ref BlobArray<T> field, int length) where T : struct
        {
            field.m_Length = length;
            if (length <= 0) { field.m_OffsetPtr = 0; return new BlobBuilderArray<T>(null, 0); }
            var at = Part((long)length * Unsafe.SizeOf<T>());
            m_Work.Patches.Add(((IntPtr)Unsafe.AsPointer(ref field.m_OffsetPtr), m_Work.Parts.Count - 1));
            return new BlobBuilderArray<T>(at, length);
        }
        public BlobBuilderArray<T> Construct<T>(ref BlobArray<T> field, params T[] data) where T : struct
        {
            var array = Allocate(ref field, data.Length);
            for (var i = 0; i < data.Length; i++) array[i] = data[i];
            return array;
        }
        public ref T Allocate<T>(ref BlobPtr<T> field) where T : struct
        {
            var at = Part(Unsafe.SizeOf<T>());
            m_Work.Patches.Add(((IntPtr)Unsafe.AsPointer(ref field.m_OffsetPtr), m_Work.Parts.Count - 1));
            return ref Unsafe.AsRef<T>(at);
        }
        public void AllocateString(ref BlobString field, string value)
        {
            var bytes = System.Text.Encoding.UTF8.GetBytes(value + "\0");
            var array = Allocate(ref field.Data, bytes.Length);
            for (var i = 0; i < bytes.Length; i++) array[i] = bytes[i];
        }
        public BlobAssetReference<T> CreateBlobAssetReference<T>(AllocatorManager.AllocatorHandle allocator) where T : unmanaged
        {
            var starts = new long[m_Work.Parts.Count];
            var total = 0L;
            for (var i = 0; i < starts.Length; i++)
            {
                starts[i] = total;
                total += (Math.Max(1, m_Work.Parts[i].Size) + 15) & ~15L;
            }
            foreach (var (field, target) in m_Work.Patches)
            {
                var owner = -1;
                for (var i = 0; i < starts.Length && owner < 0; i++)
                    if ((long)field >= (long)m_Work.Parts[i].At && (long)field < (long)m_Work.Parts[i].At + m_Work.Parts[i].Size) owner = i;
                if (owner < 0) throw new InvalidOperationException("A BlobArray or BlobPtr was allocated outside of the blob; pass it by ref");
                *(int*)field = (int)(starts[target] - (starts[owner] + ((long)field - (long)m_Work.Parts[owner].At)));
            }
            var data = (byte*)StandIn.Heap.Alloc(total + 16, 16, allocator.Index);
            for (var i = 0; i < starts.Length; i++) Buffer.MemoryCopy((void*)m_Work.Parts[i].At, data + 16 + starts[i], m_Work.Parts[i].Size, m_Work.Parts[i].Size);
            *(long*)data = total;
            *(long*)(data + 8) = allocator.Index;
            return new BlobAssetReference<T> { m_Ptr = data + 16 };
        }
        public void Dispose()
        {
            if (m_Work == null) return;
            foreach (var part in m_Work.Parts) StandIn.Heap.Release((void*)part.At, (int)m_Allocator);
            m_Work = null;
        }
    }

    public unsafe struct BlobAssetReference<T> : IDisposable, IEquatable<BlobAssetReference<T>> where T : unmanaged
    {
        internal byte* m_Ptr;
        public static BlobAssetReference<T> Null => default;
        public readonly bool IsCreated => m_Ptr != null;
        public readonly ref T Value { get { if (m_Ptr == null) throw new InvalidOperationException("The BlobAssetReference is null."); return ref *(T*)m_Ptr; } }
        public readonly void* GetUnsafePtr() => m_Ptr;
        public static BlobAssetReference<T> Create(T value)
        {
            using var builder = new BlobBuilder(Allocator.Temp);
            builder.ConstructRoot<T>() = value;
            return builder.CreateBlobAssetReference<T>(Allocator.Persistent);
        }
        public void Dispose()
        {
            if (m_Ptr == null) throw new InvalidOperationException("The BlobAssetReference is null.");
            StandIn.Heap.Release(m_Ptr - 16, (int)*(long*)(m_Ptr - 8));
            m_Ptr = null;
        }
        public readonly bool Equals(BlobAssetReference<T> other) => m_Ptr == other.m_Ptr;
        public override readonly bool Equals(object obj) => obj is BlobAssetReference<T> other && Equals(other);
        public override readonly int GetHashCode() => ((IntPtr)m_Ptr).GetHashCode();
        public static bool operator ==(BlobAssetReference<T> a, BlobAssetReference<T> b) => a.m_Ptr == b.m_Ptr;
        public static bool operator !=(BlobAssetReference<T> a, BlobAssetReference<T> b) => a.m_Ptr != b.m_Ptr;
    }

    public struct Hash128 : IEquatable<Hash128>, IComparable<Hash128>
    {
        public Unity.Mathematics.uint4 Value;
        public Hash128(uint x, uint y, uint z, uint w) => Value = new Unity.Mathematics.uint4(x, y, z, w);
        public Hash128(Unity.Mathematics.uint4 value) => Value = value;
        public Hash128(string value)
        {
            Value = default;
            if (value == null || value.Length != 32) return;
            for (var i = 0; i < 4; i++)
            {
                var part = 0u;
                for (var j = 7; j >= 0; j--) part = part << 4 | Convert.ToUInt32(value.Substring(i * 8 + j, 1), 16);
                Value[i] = part;
            }
        }
        public readonly bool IsValid => !Value.Equals(default);
        public readonly bool Equals(Hash128 other) => Value.Equals(other.Value);
        public override readonly bool Equals(object obj) => obj is Hash128 other && Equals(other);
        public override readonly int GetHashCode() => (int)Unity.Mathematics.math.hash(Value);
        public static bool operator ==(Hash128 a, Hash128 b) => a.Equals(b);
        public static bool operator !=(Hash128 a, Hash128 b) => !a.Equals(b);
        public readonly int CompareTo(Hash128 other) { for (var i = 3; i >= 0; i--) { var a = Value; var b = other.Value; if (a[i] != b[i]) return a[i] < b[i] ? -1 : 1; } return 0; }
        public override readonly string ToString()
        {
            var text = new char[32];
            var copy = Value;
            for (var i = 0; i < 4; i++)
                for (var j = 0; j < 8; j++)
                    text[i * 8 + j] = "0123456789abcdef"[(int)(copy[i] >> (j * 4) & 15)];
            return new string(text);
        }
        public static implicit operator Hash128(UnityEngine.Hash128 hash) => new Hash128(hash.ToString());
    }
}

namespace StandIn
{
    public static class SystemTypes
    {
        static readonly List<Type> All = new List<Type> { null };
        public static Type Of(int index) => All[index];
        public static int IndexOf(Type type)
        {
            lock (All)
            {
                var at = All.IndexOf(type);
                if (at > 0) return at;
                All.Add(type);
                return All.Count - 1;
            }
        }
    }
}
