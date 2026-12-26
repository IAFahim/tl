using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading;

namespace StandIn
{
    public static unsafe class Heap
    {
        const ulong Live = 0x4C4956452D544C21;
        const ulong Dead = 0x444541442D544C21;
        const ulong Canary = 0xC5A5C5A5C5A5C5A5;
        const int Head = 64;
        const int Tail = 32;

        [StructLayout(LayoutKind.Sequential, Size = 48)]
        struct Header
        {
            public ulong Magic;
            public long Size;
            public void* Block;
            public int Allocator;
            public int Align;
            public long Total;
            public ulong Guard;
        }

        static readonly bool Track = Environment.GetEnvironmentVariable("STANDIN_LEAKS") == "1";
        static readonly bool Poison = Environment.GetEnvironmentVariable("STANDIN_FAST") != "1";
        static readonly ConcurrentDictionary<long, string> Sites = new ConcurrentDictionary<long, string>();
        public static long LiveBytes, LiveBlocks, PersistentBlocks, TempJobBlocks;

        public static void* Alloc(long size, int align, int allocator)
        {
            if (size < 0) throw new ArgumentOutOfRangeException(nameof(size), "Malloc of " + size + " bytes");
            if (align < 1 || (align & (align - 1)) != 0) throw new ArgumentException("Malloc alignment " + align + " is not a power of two");
            align = Math.Max(align, 16);
            var shift = Math.Max(Head, align);
            if (align < 64) shift += align;
            var total = shift + size + Tail;
            var block = (byte*)NativeMemory.AlignedAlloc((nuint)total, (nuint)Math.Max(64, align));
            if (block == null) throw new OutOfMemoryException();
            var data = block + shift;
            var header = (Header*)(data - sizeof(Header));
            header->Magic = Live;
            header->Size = size;
            header->Block = block;
            header->Allocator = allocator;
            header->Align = align;
            header->Total = total;
            header->Guard = Canary;
            if (Poison) new Span<byte>(data, (int)Math.Min(size, int.MaxValue)).Fill(0xCD);
            for (var i = 0; i < Tail; i += 8) Unsafe.WriteUnaligned(data + size + i, Canary);
            Interlocked.Add(ref LiveBytes, size);
            Interlocked.Increment(ref LiveBlocks);
            if (allocator == 4) Interlocked.Increment(ref PersistentBlocks);
            if (allocator == 3) Interlocked.Increment(ref TempJobBlocks);
            if (Track && allocator != 2) Sites[(long)data] = size + " bytes, allocator " + allocator + "\n" + new StackTrace(2, true);
            return data;
        }

        public static void Release(void* pointer, int allocator)
        {
            if (pointer == null) return;
            var data = (byte*)pointer;
            var header = (Header*)(data - sizeof(Header));
            if (header->Magic == Dead) throw new InvalidOperationException("Free called twice on the same block");
            if (header->Magic != Live || header->Guard != Canary) throw new InvalidOperationException("Free called on memory that was not allocated, or something wrote in front of the block");
            for (var i = 0; i < Tail; i += 8)
                if (Unsafe.ReadUnaligned<ulong>(data + header->Size + i) != Canary)
                    throw new InvalidOperationException("Something wrote past the end of a block of " + header->Size + " bytes (allocator " + header->Allocator + ")");
            if (header->Allocator != allocator) throw new InvalidOperationException("Free with allocator " + allocator + " on a block allocated with " + header->Allocator);
            header->Magic = Dead;
            Interlocked.Add(ref LiveBytes, -header->Size);
            Interlocked.Decrement(ref LiveBlocks);
            if (header->Allocator == 4) Interlocked.Decrement(ref PersistentBlocks);
            if (header->Allocator == 3) Interlocked.Decrement(ref TempJobBlocks);
            if (Track) Sites.TryRemove((long)data, out _);
            if (Poison) new Span<byte>(data, (int)Math.Min(header->Size, int.MaxValue)).Fill(0xDD);
            NativeMemory.AlignedFree(header->Block);
        }

        public static IEnumerable<string> Outstanding() => Sites.Values;
    }

    public unsafe struct Safety
    {
        internal int* Version;
        internal int Value;
        internal bool ReadOnly;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal readonly void Read()
        {
            if (Version != null && *Version != Value) Stale();
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal readonly void Write()
        {
            if (Version != null && *Version != Value) Stale();
            if (ReadOnly) Refuse();
        }

        static void Stale() => throw new ObjectDisposedException("container", "Attempted to access a buffer, array or type handle which has been invalidated by a structural change.");
        static void Refuse() => throw new InvalidOperationException("The container has been declared as [ReadOnly], but you are writing to it.");
    }
}

namespace Unity.Collections
{
    public enum Allocator { Invalid = 0, None = 1, Temp = 2, TempJob = 3, Persistent = 4, AudioKernel = 5, Domain = 6, FirstUserIndex = 64 }
    public enum NativeArrayOptions { UninitializedMemory = 0, ClearMemory = 1 }

    public static class AllocatorManager
    {
        public struct AllocatorHandle : IEquatable<AllocatorHandle>
        {
            public ushort Index;
            public ushort Version;
            public int Value => Index;
            public Allocator ToAllocator => (Allocator)Index;
            public static implicit operator AllocatorHandle(Allocator allocator) => new AllocatorHandle { Index = (ushort)allocator };
            public bool Equals(AllocatorHandle other) => Index == other.Index;
            public override bool Equals(object obj) => obj is AllocatorHandle other && Equals(other);
            public override int GetHashCode() => Index;
            public static bool operator ==(AllocatorHandle a, AllocatorHandle b) => a.Index == b.Index;
            public static bool operator !=(AllocatorHandle a, AllocatorHandle b) => a.Index != b.Index;
        }

        public static readonly AllocatorHandle Temp = Allocator.Temp;
        public static readonly AllocatorHandle TempJob = Allocator.TempJob;
        public static readonly AllocatorHandle Persistent = Allocator.Persistent;
        public static readonly AllocatorHandle None = Allocator.None;

        public static unsafe void* Allocate(AllocatorHandle handle, int itemSize, int alignment, int items = 1) => StandIn.Heap.Alloc((long)itemSize * items, alignment, handle.Index);
        public static unsafe T* Allocate<T>(AllocatorHandle handle, int items = 1) where T : unmanaged => (T*)StandIn.Heap.Alloc((long)sizeof(T) * items, LowLevel.Unsafe.UnsafeUtility.AlignOf<T>(), handle.Index);
        public static unsafe void Free(AllocatorHandle handle, void* pointer) => StandIn.Heap.Release(pointer, handle.Index);
        public static unsafe void Free<T>(AllocatorHandle handle, T* pointer, int items = 1) where T : unmanaged => StandIn.Heap.Release(pointer, handle.Index);
    }

    public static class CollectionHelper
    {
        public const int CacheLineSize = 64;
        public static int Align(int size, int alignment) => (size + alignment - 1) & ~(alignment - 1);
        public static ulong Align(ulong size, ulong alignment) => (size + alignment - 1) & ~(alignment - 1);
        public static NativeArray<T> CreateNativeArray<T>(int length, AllocatorManager.AllocatorHandle allocator, NativeArrayOptions options = NativeArrayOptions.ClearMemory) where T : struct => new NativeArray<T>(length, allocator.ToAllocator, options);
        public static NativeArray<T> CreateNativeArray<T>(T[] array, AllocatorManager.AllocatorHandle allocator) where T : struct => new NativeArray<T>(array, allocator.ToAllocator);
        public static void Dispose<T>(NativeArray<T> array) where T : struct => array.Dispose();
    }

    public interface INativeDisposable : IDisposable { Unity.Jobs.JobHandle Dispose(Unity.Jobs.JobHandle inputDeps); }
    public interface INativeList<T> where T : unmanaged { int Capacity { get; set; } bool IsEmpty { get; } T this[int index] { get; set; } int Length { get; set; } void Clear(); }
}

namespace Unity.Collections.LowLevel.Unsafe
{
    public static unsafe class UnsafeUtility
    {
        public static void* Malloc(long size, int alignment, Allocator allocator) => StandIn.Heap.Alloc(size, alignment, (int)allocator);
        public static void* MallocTracked(long size, int alignment, Allocator allocator, int callstacksToSkip) => StandIn.Heap.Alloc(size, alignment, (int)allocator);
        public static void Free(void* memory, Allocator allocator) => StandIn.Heap.Release(memory, (int)allocator);
        public static void FreeTracked(void* memory, Allocator allocator) => StandIn.Heap.Release(memory, (int)allocator);
        public static bool IsValidAllocator(Allocator allocator) => allocator > Allocator.None;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void MemCpy(void* destination, void* source, long size)
        {
            if (size == 0) return;
            if (size < 0) throw new ArgumentOutOfRangeException(nameof(size), "MemCpy of " + size + " bytes");
            var d = (byte*)destination;
            var s = (byte*)source;
            if (d != s && d < s + size && s < d + size) throw new InvalidOperationException("MemCpy on overlapping memory; use MemMove");
            Buffer.MemoryCopy(source, destination, size, size);
        }

        public static void MemCpyReplicate(void* destination, void* source, int size, int count)
        {
            for (var i = 0; i < count; i++) Buffer.MemoryCopy(source, (byte*)destination + (long)i * size, size, size);
        }

        public static void MemCpyStride(void* destination, int destinationStride, void* source, int sourceStride, int elementSize, int count)
        {
            for (var i = 0; i < count; i++) Buffer.MemoryCopy((byte*)source + (long)i * sourceStride, (byte*)destination + (long)i * destinationStride, elementSize, elementSize);
        }

        public static void MemMove(void* destination, void* source, long size)
        {
            if (size < 0) throw new ArgumentOutOfRangeException(nameof(size), "MemMove of " + size + " bytes");
            if (size > 0) Buffer.MemoryCopy(source, destination, size, size);
        }

        public static void MemClear(void* destination, long size) => MemSet(destination, 0, size);

        public static void MemSet(void* destination, byte value, long size)
        {
            if (size < 0) throw new ArgumentOutOfRangeException(nameof(size), "MemSet of " + size + " bytes");
            while (size > 0)
            {
                var part = (int)Math.Min(size, 1 << 30);
                new Span<byte>(destination, part).Fill(value);
                destination = (byte*)destination + part;
                size -= part;
            }
        }

        public static int MemCmp(void* a, void* b, long size)
        {
            for (long i = 0; i < size; i++)
            {
                var d = ((byte*)a)[i] - ((byte*)b)[i];
                if (d != 0) return d;
            }
            return 0;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int SizeOf<T>() where T : struct => System.Runtime.CompilerServices.Unsafe.SizeOf<T>();

        static readonly ConcurrentDictionary<Type, int> Sizes = new ConcurrentDictionary<Type, int>();
        static readonly ConcurrentDictionary<Type, int> Aligns = new ConcurrentDictionary<Type, int>();

        public static int SizeOf(Type type) => Sizes.GetOrAdd(type, static t => (int)typeof(System.Runtime.CompilerServices.Unsafe).GetMethod("SizeOf").MakeGenericMethod(t).Invoke(null, null));

        struct AlignProbe<T> where T : struct
        {
            public byte Lead;
            public T Value;
        }

        static class AlignCache<T> where T : struct
        {
            public static readonly int Value = Compute();
            static int Compute()
            {
                var probe = default(AlignProbe<T>);
                return (int)Unsafe_ByteOffset(ref System.Runtime.CompilerServices.Unsafe.As<AlignProbe<T>, byte>(ref probe), ref System.Runtime.CompilerServices.Unsafe.As<T, byte>(ref probe.Value));
            }
            static nint Unsafe_ByteOffset(ref byte a, ref byte b) => System.Runtime.CompilerServices.Unsafe.ByteOffset(ref a, ref b);
        }

        public static int AlignOf<T>() where T : struct => Math.Max(1, AlignCache<T>.Value);
        public static int AlignOf(Type type) => Aligns.GetOrAdd(type, static t => (int)typeof(UnsafeUtility).GetMethod(nameof(AlignOf), 1, Type.EmptyTypes).MakeGenericMethod(t).Invoke(null, null));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void* AddressOf<T>(ref T output) where T : struct => System.Runtime.CompilerServices.Unsafe.AsPointer(ref output);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static ref T AsRef<T>(void* pointer) where T : struct => ref System.Runtime.CompilerServices.Unsafe.AsRef<T>(pointer);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static ref T As<U, T>(ref U from) => ref System.Runtime.CompilerServices.Unsafe.As<U, T>(ref from);
        public static ref T ArrayElementAsRef<T>(void* pointer, int index) where T : struct => ref System.Runtime.CompilerServices.Unsafe.Add(ref System.Runtime.CompilerServices.Unsafe.AsRef<T>(pointer), index);
        public static T ReadArrayElement<T>(void* source, int index) => System.Runtime.CompilerServices.Unsafe.Read<T>((byte*)source + (long)index * System.Runtime.CompilerServices.Unsafe.SizeOf<T>());
        public static void WriteArrayElement<T>(void* destination, int index, T value) => System.Runtime.CompilerServices.Unsafe.Write((byte*)destination + (long)index * System.Runtime.CompilerServices.Unsafe.SizeOf<T>(), value);
        public static T ReadArrayElementWithStride<T>(void* source, int index, int stride) => System.Runtime.CompilerServices.Unsafe.Read<T>((byte*)source + (long)index * stride);
        public static void WriteArrayElementWithStride<T>(void* destination, int index, int stride, T value) => System.Runtime.CompilerServices.Unsafe.Write((byte*)destination + (long)index * stride, value);
        public static void CopyStructureToPtr<T>(ref T input, void* pointer) where T : struct => System.Runtime.CompilerServices.Unsafe.Write(pointer, input);
        public static void CopyPtrToStructure<T>(void* pointer, out T output) where T : struct => output = System.Runtime.CompilerServices.Unsafe.Read<T>(pointer);
        public static int EnumToInt<T>(T value) where T : struct, IConvertible => value.ToInt32(null);
        public static bool EnumEquals<T>(T a, T b) where T : struct, IConvertible => a.Equals(b);

        static readonly ConcurrentDictionary<Type, bool> Plain = new ConcurrentDictionary<Type, bool>();

        public static bool IsUnmanaged<T>() => !RuntimeHelpers.IsReferenceOrContainsReferences<T>();
        public static bool IsUnmanaged(Type type) => type.IsValueType && Plain.GetOrAdd(type, static t => !(bool)typeof(RuntimeHelpers).GetMethod("IsReferenceOrContainsReferences").MakeGenericMethod(t).Invoke(null, null));
        public static bool IsBlittable<T>() where T : struct => IsUnmanaged<T>();
        public static bool IsBlittable(Type type) => IsUnmanaged(type);
        public static int GetFieldOffset(System.Reflection.FieldInfo field) => StandIn.Fields.OffsetOf(field);
        public static void* PinGCArrayAndGetDataAddress(Array array, out ulong handle)
        {
            var pin = GCHandle.Alloc(array, GCHandleType.Pinned);
            handle = (ulong)(long)GCHandle.ToIntPtr(pin);
            return (void*)pin.AddrOfPinnedObject();
        }
        public static void ReleaseGCObject(ulong handle) => GCHandle.FromIntPtr((IntPtr)(long)handle).Free();
    }

    public static unsafe class NativeArrayUnsafeUtility
    {
        public static void* GetUnsafePtr<T>(this NativeArray<T> array) where T : struct { array.m_Safety.Write(); return array.m_Buffer; }
        public static void* GetUnsafeReadOnlyPtr<T>(this NativeArray<T> array) where T : struct { array.m_Safety.Read(); return array.m_Buffer; }
        public static void* GetUnsafeReadOnlyPtr<T>(this NativeArray<T>.ReadOnly array) where T : struct => array.m_Buffer;
        public static void* GetUnsafeBufferPointerWithoutChecks<T>(NativeArray<T> array) where T : struct => array.m_Buffer;
        public static NativeArray<T> ConvertExistingDataToNativeArray<T>(void* data, int length, Allocator allocator) where T : struct => new NativeArray<T> { m_Buffer = data, m_Length = length, m_AllocatorLabel = allocator };
    }

    public static unsafe class NativeListUnsafeUtility
    {
        public static T* GetUnsafePtr<T>(this NativeList<T> list) where T : unmanaged => list.m_ListData->Ptr;
        public static T* GetUnsafeReadOnlyPtr<T>(this NativeList<T> list) where T : unmanaged => list.m_ListData->Ptr;
        public static void* GetInternalListDataPtrUnchecked<T>(ref NativeList<T> list) where T : unmanaged => list.m_ListData;
    }
}

namespace StandIn
{
    public static unsafe class Fields
    {
        static readonly ConcurrentDictionary<System.Reflection.FieldInfo, int> Offsets = new ConcurrentDictionary<System.Reflection.FieldInfo, int>();

        public static int OffsetOf(System.Reflection.FieldInfo field) => Offsets.GetOrAdd(field, static f =>
        {
            var method = new System.Reflection.Emit.DynamicMethod("offset", typeof(int), new[] { typeof(void*) }, typeof(Fields).Module, true);
            var il = method.GetILGenerator();
            il.Emit(System.Reflection.Emit.OpCodes.Ldarg_0);
            il.Emit(System.Reflection.Emit.OpCodes.Ldflda, f);
            il.Emit(System.Reflection.Emit.OpCodes.Conv_U);
            il.Emit(System.Reflection.Emit.OpCodes.Ldarg_0);
            il.Emit(System.Reflection.Emit.OpCodes.Sub);
            il.Emit(System.Reflection.Emit.OpCodes.Conv_I4);
            il.Emit(System.Reflection.Emit.OpCodes.Ret);
            var block = NativeMemory.AllocZeroed(65536);
            try { return (int)method.Invoke(null, new object[] { System.Reflection.Pointer.Box(block, typeof(void*)) }); }
            finally { NativeMemory.Free(block); }
        });
    }
}
