using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Jobs;
using U = System.Runtime.CompilerServices.Unsafe;

namespace Unity.Collections
{
    public unsafe struct NativeArray<T> : IDisposable, IEnumerable<T>, IEquatable<NativeArray<T>> where T : struct
    {
        internal void* m_Buffer;
        internal int m_Length;
        internal Allocator m_AllocatorLabel;
        internal StandIn.Safety m_Safety;

        public NativeArray(int length, Allocator allocator, NativeArrayOptions options = NativeArrayOptions.ClearMemory)
        {
            if (allocator <= Allocator.None) throw new ArgumentException("Allocator must be Temp, TempJob or Persistent", nameof(allocator));
            if (length < 0) throw new ArgumentOutOfRangeException(nameof(length), "Length must be >= 0");
            if (RuntimeHelpers.IsReferenceOrContainsReferences<T>()) throw new InvalidOperationException(typeof(T) + " used in NativeArray must be unmanaged");
            m_Buffer = StandIn.Heap.Alloc((long)U.SizeOf<T>() * length, UnsafeUtility.AlignOf<T>(), (int)allocator);
            m_Length = length;
            m_AllocatorLabel = allocator;
            m_Safety = default;
            if (options == NativeArrayOptions.ClearMemory) UnsafeUtility.MemClear(m_Buffer, (long)U.SizeOf<T>() * length);
        }

        public NativeArray(T[] array, Allocator allocator) : this(array.Length, allocator, NativeArrayOptions.UninitializedMemory) => CopyFrom(array);
        public NativeArray(NativeArray<T> array, Allocator allocator) : this(array.Length, allocator, NativeArrayOptions.UninitializedMemory) => CopyFrom(array);

        public readonly int Length => m_Length;
        public readonly bool IsCreated => m_Buffer != null;

        public T this[int index]
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            readonly get
            {
                m_Safety.Read();
                if ((uint)index >= (uint)m_Length) Range(index, m_Length);
                return U.Add(ref U.AsRef<T>(m_Buffer), index);
            }
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set
            {
                m_Safety.Write();
                if ((uint)index >= (uint)m_Length) Range(index, m_Length);
                U.Add(ref U.AsRef<T>(m_Buffer), index) = value;
            }
        }

        static void Range(int index, int length) => throw new IndexOutOfRangeException("Index " + index + " is out of range of '" + length + "' Length.");

        public void Dispose()
        {
            if (m_Buffer == null) throw new ObjectDisposedException("The NativeArray is already disposed.");
            if (m_AllocatorLabel == Allocator.Invalid) throw new InvalidOperationException("The NativeArray can not be Disposed because it was not allocated with a valid allocator.");
            if (m_AllocatorLabel > Allocator.None) StandIn.Heap.Release(m_Buffer, (int)m_AllocatorLabel);
            m_Buffer = null;
            m_Length = 0;
        }

        public JobHandle Dispose(JobHandle inputDeps)
        {
            Dispose();
            return inputDeps;
        }

        public readonly Span<T> AsSpan() { m_Safety.Write(); return MemoryMarshal.CreateSpan(ref U.AsRef<T>(m_Buffer), m_Length); }
        public readonly ReadOnlySpan<T> AsReadOnlySpan() { m_Safety.Read(); return MemoryMarshal.CreateReadOnlySpan(ref U.AsRef<T>(m_Buffer), m_Length); }
        public static implicit operator Span<T>(in NativeArray<T> source) => source.AsSpan();
        public static implicit operator ReadOnlySpan<T>(in NativeArray<T> source) => source.AsReadOnlySpan();
        public void CopyFrom(T[] array) => array.AsSpan().CopyTo(AsSpan());
        public void CopyFrom(NativeArray<T> array) => array.AsReadOnlySpan().CopyTo(AsSpan());
        public readonly void CopyTo(T[] array) => AsReadOnlySpan().CopyTo(array);
        public readonly void CopyTo(NativeArray<T> array) => AsReadOnlySpan().CopyTo(array.AsSpan());
        public readonly T[] ToArray() => AsReadOnlySpan().ToArray();
        public static void Copy(NativeArray<T> src, NativeArray<T> dst)
        {
            if (src.Length != dst.Length) throw new ArgumentException("source and destination length must be the same");
            Copy(src, 0, dst, 0, src.Length);
        }
        public static void Copy(NativeArray<T> src, NativeArray<T> dst, int length) => Copy(src, 0, dst, 0, length);
        public static void Copy(NativeArray<T> src, int srcIndex, NativeArray<T> dst, int dstIndex, int length) => src.AsReadOnlySpan().Slice(srcIndex, length).CopyTo(dst.AsSpan().Slice(dstIndex, length));
        public static void Copy(T[] src, int srcIndex, NativeArray<T> dst, int dstIndex, int length) => new ReadOnlySpan<T>(src, srcIndex, length).CopyTo(dst.AsSpan().Slice(dstIndex, length));
        public static void Copy(T[] src, NativeArray<T> dst) => src.AsSpan().CopyTo(dst.AsSpan());
        public static void Copy(NativeArray<T> src, T[] dst) => src.CopyTo(dst);

        public readonly NativeArray<T> GetSubArray(int start, int length)
        {
            if (start < 0 || length < 0 || start + length > m_Length) throw new ArgumentOutOfRangeException(nameof(length));
            return new NativeArray<T> { m_Buffer = (byte*)m_Buffer + (long)start * U.SizeOf<T>(), m_Length = length, m_AllocatorLabel = Allocator.None, m_Safety = m_Safety };
        }

        public readonly NativeArray<V> Reinterpret<V>() where V : struct
        {
            if (U.SizeOf<T>() != U.SizeOf<V>()) throw new InvalidOperationException("Types are different sizes");
            return new NativeArray<V> { m_Buffer = m_Buffer, m_Length = m_Length, m_AllocatorLabel = m_AllocatorLabel, m_Safety = m_Safety };
        }

        public readonly NativeArray<V> Reinterpret<V>(int expectedTypeSize) where V : struct
        {
            var bytes = (long)m_Length * U.SizeOf<T>();
            return new NativeArray<V> { m_Buffer = m_Buffer, m_Length = (int)(bytes / U.SizeOf<V>()), m_AllocatorLabel = m_AllocatorLabel, m_Safety = m_Safety };
        }

        public readonly ReadOnly AsReadOnly() => new ReadOnly { m_Buffer = m_Buffer, m_Length = m_Length, m_Safety = m_Safety };
        public readonly bool Equals(NativeArray<T> other) => m_Buffer == other.m_Buffer && m_Length == other.m_Length;
        public override readonly bool Equals(object obj) => obj is NativeArray<T> other && Equals(other);
        public override readonly int GetHashCode() => ((IntPtr)m_Buffer).GetHashCode() * 397 ^ m_Length;
        public static bool operator ==(NativeArray<T> a, NativeArray<T> b) => a.Equals(b);
        public static bool operator !=(NativeArray<T> a, NativeArray<T> b) => !a.Equals(b);
        public readonly Enumerator GetEnumerator() => new Enumerator { m_Array = this, m_Index = -1 };
        readonly IEnumerator<T> IEnumerable<T>.GetEnumerator() => GetEnumerator();
        readonly IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        public struct Enumerator : IEnumerator<T>
        {
            internal NativeArray<T> m_Array;
            internal int m_Index;
            public bool MoveNext() => ++m_Index < m_Array.Length;
            public void Reset() => m_Index = -1;
            public T Current => m_Array[m_Index];
            object IEnumerator.Current => Current;
            public void Dispose() { }
        }

        public struct ReadOnly : IEnumerable<T>
        {
            internal void* m_Buffer;
            internal int m_Length;
            internal StandIn.Safety m_Safety;
            public readonly int Length => m_Length;
            public readonly bool IsCreated => m_Buffer != null;
            public readonly T this[int index]
            {
                get
                {
                    m_Safety.Read();
                    if ((uint)index >= (uint)m_Length) Range(index, m_Length);
                    return U.Add(ref U.AsRef<T>(m_Buffer), index);
                }
            }
            public readonly ReadOnlySpan<T> AsReadOnlySpan() => MemoryMarshal.CreateReadOnlySpan(ref U.AsRef<T>(m_Buffer), m_Length);
            public readonly T[] ToArray() => AsReadOnlySpan().ToArray();
            public readonly IEnumerator<T> GetEnumerator() => ((IEnumerable<T>)ToArray()).GetEnumerator();
            readonly IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
        }
    }

    public unsafe struct NativeSlice<T> where T : struct
    {
        internal byte* m_Buffer;
        internal int m_Stride, m_Length;
        public NativeSlice(NativeArray<T> array) { m_Buffer = (byte*)array.m_Buffer; m_Stride = U.SizeOf<T>(); m_Length = array.Length; }
        public int Length => m_Length;
        public T this[int index] { get => U.Read<T>(m_Buffer + (long)index * m_Stride); set => U.Write(m_Buffer + (long)index * m_Stride, value); }
    }

    public static class NativeArrayExtensions
    {
        public static bool Contains<T, V>(this NativeArray<T> array, V value) where T : unmanaged, IEquatable<V> => array.IndexOf(value) >= 0;
        public static int IndexOf<T, V>(this NativeArray<T> array, V value) where T : unmanaged, IEquatable<V>
        {
            for (var i = 0; i < array.Length; i++)
                if (array[i].Equals(value)) return i;
            return -1;
        }
        public static bool Contains<T, V>(this NativeList<T> list, V value) where T : unmanaged, IEquatable<V> => list.AsArray().IndexOf(value) >= 0;
        public static int IndexOf<T, V>(this NativeList<T> list, V value) where T : unmanaged, IEquatable<V> => list.AsArray().IndexOf(value);
    }

    public static class NativeSortExtension
    {
        public static void Sort<T>(this NativeArray<T> array) where T : unmanaged, IComparable<T> => array.AsSpan().Sort();
        public static void Sort<T, C>(this NativeArray<T> array, C comparer) where T : unmanaged where C : IComparer<T> => array.AsSpan().Sort(comparer);
        public static void Sort<T>(this NativeList<T> list) where T : unmanaged, IComparable<T> => list.AsArray().AsSpan().Sort();
        public static void Sort<T, C>(this NativeList<T> list, C comparer) where T : unmanaged where C : IComparer<T> => list.AsArray().AsSpan().Sort(comparer);
        public static unsafe void Sort<T>(T* array, int length) where T : unmanaged, IComparable<T> => new Span<T>(array, length).Sort();
        public static unsafe void Sort<T, C>(T* array, int length, C comparer) where T : unmanaged where C : IComparer<T> => new Span<T>(array, length).Sort(comparer);
    }

    public unsafe struct NativeList<T> : INativeDisposable, INativeList<T>, IEnumerable<T> where T : unmanaged
    {
        internal UnsafeList<T>* m_ListData;

        public NativeList(AllocatorManager.AllocatorHandle allocator) : this(1, allocator) { }
        public NativeList(int initialCapacity, AllocatorManager.AllocatorHandle allocator) => m_ListData = UnsafeList<T>.Create(initialCapacity, allocator);

        readonly UnsafeList<T>* Data
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get
            {
                if (m_ListData == null) throw new ObjectDisposedException("The NativeList has been deallocated or was never created");
                return m_ListData;
            }
        }

        public T this[int index]
        {
            readonly get => *At(index);
            set => *At(index) = value;
        }

        readonly T* At(int index)
        {
            var data = Data;
            if ((uint)index >= (uint)data->m_length) throw new IndexOutOfRangeException("Index " + index + " is out of range in NativeList of '" + data->m_length + "' Length.");
            return data->Ptr + index;
        }

        public readonly ref T ElementAt(int index) => ref *At(index);
        public readonly bool IsCreated => m_ListData != null;
        public readonly bool IsEmpty => m_ListData == null || m_ListData->m_length == 0;
        public int Length { readonly get => Data->m_length; set => Data->Resize(value, NativeArrayOptions.ClearMemory); }
        public int Capacity { readonly get => Data->Capacity; set => Data->Capacity = value; }
        public readonly void Add(in T value) => Data->Add(in value);
        public readonly void AddNoResize(T value) => Data->AddNoResize(value);
        public readonly void AddRange(NativeArray<T> array) => Data->AddRange(array.GetUnsafeReadOnlyPtr(), array.Length);
        public readonly void AddRange(void* ptr, int count) => Data->AddRange(ptr, count);
        public readonly void AddReplicate(in T value, int count) { for (var i = 0; i < count; i++) Data->Add(in value); }
        public readonly void RemoveAt(int index) { At(index); Data->RemoveAt(index); }
        public readonly void RemoveAtSwapBack(int index) { At(index); Data->RemoveAtSwapBack(index); }
        public readonly void RemoveRange(int index, int count) => Data->RemoveRange(index, count);
        public readonly void InsertRange(int index, int count) => Data->InsertRange(index, count);
        public readonly void Clear() => Data->Clear();
        public readonly void Resize(int length, NativeArrayOptions options) => Data->Resize(length, options);
        public readonly void ResizeUninitialized(int length) => Data->Resize(length, NativeArrayOptions.UninitializedMemory);
        public readonly void SetCapacity(int capacity) => Data->SetCapacity(capacity);
        public readonly void TrimExcess() => Data->TrimExcess();
        public readonly UnsafeList<T>* GetUnsafeList() => m_ListData;
        public readonly NativeArray<T> AsArray() => new NativeArray<T> { m_Buffer = Data->Ptr, m_Length = Data->m_length, m_AllocatorLabel = Allocator.None };
        public readonly NativeArray<T> AsDeferredJobArray() => new NativeArray<T> { m_Buffer = (byte*)m_ListData + 1, m_Length = 0, m_AllocatorLabel = Allocator.Invalid };
        public readonly NativeArray<T> ToArray(AllocatorManager.AllocatorHandle allocator) => new NativeArray<T>(AsArray(), allocator.ToAllocator);
        public readonly void CopyFrom(in NativeArray<T> other) { Resize(other.Length, NativeArrayOptions.UninitializedMemory); AsArray().CopyFrom(other); }
        public static implicit operator NativeArray<T>(NativeList<T> list) => list.AsArray();
        public readonly ParallelWriter AsParallelWriter() => new ParallelWriter { ListData = m_ListData };
        public void Dispose()
        {
            if (m_ListData == null) return;
            UnsafeList<T>.Destroy(m_ListData);
            m_ListData = null;
        }
        public JobHandle Dispose(JobHandle inputDeps) { Dispose(); return inputDeps; }
        public readonly NativeArray<T>.Enumerator GetEnumerator() => AsArray().GetEnumerator();
        readonly IEnumerator<T> IEnumerable<T>.GetEnumerator() => GetEnumerator();
        readonly IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        public struct ParallelWriter
        {
            public UnsafeList<T>* ListData;
            public void AddNoResize(T value) => ListData->AddNoResize(value);
            public void AddRangeNoResize(void* ptr, int count)
            {
                if (ListData->m_length + count > ListData->m_capacity) throw new InvalidOperationException("AddRangeNoResize past the capacity");
                ListData->AddRange(ptr, count);
            }
        }
    }

    public unsafe struct NativeReference<T> : INativeDisposable where T : unmanaged
    {
        T* m_Data;
        AllocatorManager.AllocatorHandle m_Allocator;
        public NativeReference(AllocatorManager.AllocatorHandle allocator, NativeArrayOptions options = NativeArrayOptions.ClearMemory)
        {
            m_Allocator = allocator;
            m_Data = AllocatorManager.Allocate<T>(allocator);
            if (options == NativeArrayOptions.ClearMemory) *m_Data = default;
        }
        public NativeReference(T value, AllocatorManager.AllocatorHandle allocator) : this(allocator) => *m_Data = value;
        public T Value { get => *m_Data; set => *m_Data = value; }
        public ref T ValueAsRef => ref *m_Data;
        public bool IsCreated => m_Data != null;
        public T* GetUnsafePtr() => m_Data;
        public void Dispose() { if (m_Data == null) return; AllocatorManager.Free(m_Allocator, m_Data); m_Data = null; }
        public JobHandle Dispose(JobHandle inputDeps) { Dispose(); return inputDeps; }
    }

    unsafe struct HashData<K> where K : unmanaged, IEquatable<K>
    {
        public K* Keys;
        public byte* Values;
        public int* Next;
        public int* Buckets;
        public int Capacity, Mask, Count, Used, Free, ValueSize, Allocator;

        public static HashData<K>* Create(int capacity, int valueSize, int allocator)
        {
            var data = (HashData<K>*)StandIn.Heap.Alloc(sizeof(HashData<K>), 8, allocator);
            *data = default;
            data->ValueSize = valueSize;
            data->Allocator = allocator;
            data->Free = -1;
            data->Grow(Math.Max(8, capacity));
            return data;
        }

        public static void Destroy(HashData<K>* data)
        {
            var allocator = data->Allocator;
            StandIn.Heap.Release(data->Keys, allocator);
            StandIn.Heap.Release(data->Values, allocator);
            StandIn.Heap.Release(data->Next, allocator);
            StandIn.Heap.Release(data->Buckets, allocator);
            StandIn.Heap.Release(data, allocator);
        }

        public void Grow(int capacity)
        {
            capacity = (int)System.Numerics.BitOperations.RoundUpToPowerOf2((uint)capacity);
            var keys = (K*)StandIn.Heap.Alloc((long)capacity * sizeof(K), 16, Allocator);
            var values = (byte*)StandIn.Heap.Alloc((long)capacity * Math.Max(1, ValueSize), 16, Allocator);
            var next = (int*)StandIn.Heap.Alloc((long)capacity * 4, 16, Allocator);
            var buckets = (int*)StandIn.Heap.Alloc((long)capacity * 8, 16, Allocator);
            var mask = capacity * 2 - 1;
            for (var i = 0; i <= mask; i++) buckets[i] = -1;
            var at = 0;
            if (Keys != null)
            {
                for (var b = 0; b <= Mask; b++)
                    for (var i = Buckets[b]; i >= 0; i = Next[i])
                    {
                        keys[at] = Keys[i];
                        Buffer.MemoryCopy(Values + (long)i * ValueSize, values + (long)at * ValueSize, ValueSize, ValueSize);
                        at++;
                    }
                for (var i = 0; i < at; i++)
                {
                    var bucket = keys[i].GetHashCode() & mask;
                    next[i] = buckets[bucket];
                    buckets[bucket] = i;
                }
                StandIn.Heap.Release(Keys, Allocator);
                StandIn.Heap.Release(Values, Allocator);
                StandIn.Heap.Release(Next, Allocator);
                StandIn.Heap.Release(Buckets, Allocator);
            }
            Keys = keys;
            Values = values;
            Next = next;
            Buckets = buckets;
            Capacity = capacity;
            Mask = mask;
            Used = at;
            Free = -1;
        }

        public readonly int Find(in K key)
        {
            for (var i = Buckets[key.GetHashCode() & Mask]; i >= 0; i = Next[i])
                if (Keys[i].Equals(key)) return i;
            return -1;
        }

        public int Insert(in K key)
        {
            if (Free < 0 && Used == Capacity) Grow(Capacity * 2);
            int at;
            if (Free >= 0)
            {
                at = Free;
                Free = Next[at];
            }
            else at = Used++;
            var bucket = key.GetHashCode() & Mask;
            Keys[at] = key;
            Next[at] = Buckets[bucket];
            Buckets[bucket] = at;
            Count++;
            return at;
        }

        public bool Remove(in K key)
        {
            var bucket = key.GetHashCode() & Mask;
            var before = -1;
            for (var i = Buckets[bucket]; i >= 0; before = i, i = Next[i])
            {
                if (!Keys[i].Equals(key)) continue;
                if (before < 0) Buckets[bucket] = Next[i];
                else Next[before] = Next[i];
                Next[i] = Free;
                Free = i;
                Count--;
                return true;
            }
            return false;
        }

        public void Clear()
        {
            for (var i = 0; i <= Mask; i++) Buckets[i] = -1;
            Count = 0;
            Used = 0;
            Free = -1;
        }

        public readonly bool Step(ref int bucket, ref int index)
        {
            if (index >= 0) index = Next[index];
            while (index < 0)
            {
                if (++bucket > Mask) return false;
                index = Buckets[bucket];
            }
            return true;
        }
    }

    public unsafe struct KVPair<TKey, TValue> where TKey : unmanaged, IEquatable<TKey> where TValue : unmanaged
    {
        internal HashData<TKey>* m_Data;
        internal int m_Index;
        public TKey Key => m_Data->Keys[m_Index];
        public ref TValue Value => ref ((TValue*)m_Data->Values)[m_Index];
        public bool GetKeyValue(out TKey key, out TValue value) { key = Key; value = Value; return true; }
    }

    public struct NativeKeyValueArrays<TKey, TValue> : IDisposable where TKey : unmanaged where TValue : unmanaged
    {
        public NativeArray<TKey> Keys;
        public NativeArray<TValue> Values;
        public int Length => Keys.Length;
        public void Dispose() { Keys.Dispose(); Values.Dispose(); }
    }

    public unsafe struct NativeHashMap<TKey, TValue> : INativeDisposable, IEnumerable<KVPair<TKey, TValue>> where TKey : unmanaged, IEquatable<TKey> where TValue : unmanaged
    {
        internal HashData<TKey>* m_Data;

        public NativeHashMap(int initialCapacity, AllocatorManager.AllocatorHandle allocator) => m_Data = HashData<TKey>.Create(initialCapacity, sizeof(TValue), allocator.Index);

        readonly HashData<TKey>* Data => m_Data != null ? m_Data : throw new ObjectDisposedException("The NativeHashMap has been deallocated or was never created");
        public readonly bool IsCreated => m_Data != null;
        public readonly bool IsEmpty => m_Data == null || m_Data->Count == 0;
        public readonly int Count => Data->Count;
        public int Capacity { readonly get => Data->Capacity; set { if (value > Data->Capacity) Data->Grow(value); } }
        public readonly void Clear() => Data->Clear();
        public readonly bool TryAdd(TKey key, TValue item)
        {
            if (Data->Find(key) >= 0) return false;
            var at = Data->Insert(key);
            ((TValue*)Data->Values)[at] = item;
            return true;
        }
        public readonly void Add(TKey key, TValue item) { if (!TryAdd(key, item)) throw new ArgumentException("An item with the same key has already been added: " + key); }
        public readonly bool Remove(TKey key) => Data->Remove(key);
        public readonly bool ContainsKey(TKey key) => Data->Find(key) >= 0;
        public readonly bool TryGetValue(TKey key, out TValue item)
        {
            var at = Data->Find(key);
            item = at < 0 ? default : ((TValue*)Data->Values)[at];
            return at >= 0;
        }
        public TValue this[TKey key]
        {
            readonly get => TryGetValue(key, out var value) ? value : throw new ArgumentException("Key: " + key + " is not present.");
            set
            {
                var at = Data->Find(key);
                if (at < 0) at = Data->Insert(key);
                ((TValue*)Data->Values)[at] = value;
            }
        }
        public readonly NativeArray<TKey> GetKeyArray(AllocatorManager.AllocatorHandle allocator)
        {
            var result = new NativeArray<TKey>(Count, allocator.ToAllocator);
            var i = 0;
            foreach (var pair in this) result[i++] = pair.Key;
            return result;
        }
        public readonly NativeArray<TValue> GetValueArray(AllocatorManager.AllocatorHandle allocator)
        {
            var result = new NativeArray<TValue>(Count, allocator.ToAllocator);
            var i = 0;
            foreach (var pair in this) result[i++] = pair.Value;
            return result;
        }
        public readonly NativeKeyValueArrays<TKey, TValue> GetKeyValueArrays(AllocatorManager.AllocatorHandle allocator) => new NativeKeyValueArrays<TKey, TValue> { Keys = GetKeyArray(allocator), Values = GetValueArray(allocator) };
        public void Dispose() { if (m_Data == null) return; HashData<TKey>.Destroy(m_Data); m_Data = null; }
        public JobHandle Dispose(JobHandle inputDeps) { Dispose(); return inputDeps; }
        public readonly Enumerator GetEnumerator() => new Enumerator { m_Data = Data, m_Bucket = -1, m_Index = -1 };
        readonly IEnumerator<KVPair<TKey, TValue>> IEnumerable<KVPair<TKey, TValue>>.GetEnumerator() => GetEnumerator();
        readonly IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        public struct Enumerator : IEnumerator<KVPair<TKey, TValue>>
        {
            internal HashData<TKey>* m_Data;
            internal int m_Bucket, m_Index;
            public bool MoveNext() => m_Data->Step(ref m_Bucket, ref m_Index);
            public void Reset() { m_Bucket = -1; m_Index = -1; }
            public KVPair<TKey, TValue> Current => new KVPair<TKey, TValue> { m_Data = m_Data, m_Index = m_Index };
            object IEnumerator.Current => Current;
            public void Dispose() { }
        }
    }

    public unsafe struct NativeHashSet<T> : INativeDisposable, IEnumerable<T> where T : unmanaged, IEquatable<T>
    {
        internal HashData<T>* m_Data;
        public NativeHashSet(int initialCapacity, AllocatorManager.AllocatorHandle allocator) => m_Data = HashData<T>.Create(initialCapacity, 0, allocator.Index);
        readonly HashData<T>* Data => m_Data != null ? m_Data : throw new ObjectDisposedException("The NativeHashSet has been deallocated or was never created");
        public readonly bool IsCreated => m_Data != null;
        public readonly bool IsEmpty => m_Data == null || m_Data->Count == 0;
        public readonly int Count => Data->Count;
        public int Capacity { readonly get => Data->Capacity; set { if (value > Data->Capacity) Data->Grow(value); } }
        public readonly void Clear() => Data->Clear();
        public readonly bool Add(T item) { if (Data->Find(item) >= 0) return false; Data->Insert(item); return true; }
        public readonly bool Remove(T item) => Data->Remove(item);
        public readonly bool Contains(T item) => Data->Find(item) >= 0;
        public readonly NativeArray<T> ToNativeArray(AllocatorManager.AllocatorHandle allocator)
        {
            var result = new NativeArray<T>(Count, allocator.ToAllocator);
            var i = 0;
            foreach (var item in this) result[i++] = item;
            return result;
        }
        public void Dispose() { if (m_Data == null) return; HashData<T>.Destroy(m_Data); m_Data = null; }
        public JobHandle Dispose(JobHandle inputDeps) { Dispose(); return inputDeps; }
        public readonly Enumerator GetEnumerator() => new Enumerator { m_Data = Data, m_Bucket = -1, m_Index = -1 };
        readonly IEnumerator<T> IEnumerable<T>.GetEnumerator() => GetEnumerator();
        readonly IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        public struct Enumerator : IEnumerator<T>
        {
            internal HashData<T>* m_Data;
            internal int m_Bucket, m_Index;
            public bool MoveNext() => m_Data->Step(ref m_Bucket, ref m_Index);
            public void Reset() { m_Bucket = -1; m_Index = -1; }
            public T Current => m_Data->Keys[m_Index];
            object IEnumerator.Current => Current;
            public void Dispose() { }
        }
    }

    public unsafe struct NativeParallelHashMap<TKey, TValue> : INativeDisposable where TKey : unmanaged, IEquatable<TKey> where TValue : unmanaged
    {
        NativeHashMap<TKey, TValue> m_Map;
        public NativeParallelHashMap(int capacity, AllocatorManager.AllocatorHandle allocator) => m_Map = new NativeHashMap<TKey, TValue>(capacity, allocator);
        public bool IsCreated => m_Map.IsCreated;
        public bool IsEmpty => m_Map.IsEmpty;
        public int Capacity { get => m_Map.Capacity; set => m_Map.Capacity = value; }
        public int Count() => m_Map.Count;
        public void Clear() => m_Map.Clear();
        public bool TryAdd(TKey key, TValue item) => m_Map.TryAdd(key, item);
        public void Add(TKey key, TValue item) => m_Map.Add(key, item);
        public bool Remove(TKey key) => m_Map.Remove(key);
        public bool ContainsKey(TKey key) => m_Map.ContainsKey(key);
        public bool TryGetValue(TKey key, out TValue item) => m_Map.TryGetValue(key, out item);
        public TValue this[TKey key] { get => m_Map[key]; set => m_Map[key] = value; }
        public NativeArray<TKey> GetKeyArray(AllocatorManager.AllocatorHandle allocator) => m_Map.GetKeyArray(allocator);
        public NativeArray<TValue> GetValueArray(AllocatorManager.AllocatorHandle allocator) => m_Map.GetValueArray(allocator);
        public NativeHashMap<TKey, TValue>.Enumerator GetEnumerator() => m_Map.GetEnumerator();
        public ParallelWriter AsParallelWriter() => new ParallelWriter { m_Map = m_Map };
        public void Dispose() => m_Map.Dispose();
        public JobHandle Dispose(JobHandle inputDeps) { Dispose(); return inputDeps; }
        public struct ParallelWriter
        {
            internal NativeHashMap<TKey, TValue> m_Map;
            public bool TryAdd(TKey key, TValue item) => m_Map.TryAdd(key, item);
        }
    }

    public unsafe struct NativeQueue<T> : INativeDisposable where T : unmanaged
    {
        struct Data { public UnsafeList<T> Items; public int Head; public AllocatorManager.AllocatorHandle Allocator; }
        Data* m_Data;

        public NativeQueue(AllocatorManager.AllocatorHandle allocator)
        {
            m_Data = AllocatorManager.Allocate<Data>(allocator);
            *m_Data = new Data { Items = new UnsafeList<T>(16, allocator), Allocator = allocator };
        }

        public readonly bool IsCreated => m_Data != null;
        public readonly int Count => m_Data->Items.m_length - m_Data->Head;
        public readonly bool IsEmpty() => m_Data == null || Count == 0;
        public readonly T Peek() => Count == 0 ? throw new InvalidOperationException("Trying to peek from an empty queue.") : m_Data->Items.Ptr[m_Data->Head];
        public readonly void Enqueue(T value) => m_Data->Items.Add(in value);
        public readonly T Dequeue() => TryDequeue(out var item) ? item : throw new InvalidOperationException("Trying to dequeue from an empty queue.");
        public readonly bool TryDequeue(out T item)
        {
            if (Count == 0)
            {
                item = default;
                return false;
            }
            item = m_Data->Items.Ptr[m_Data->Head++];
            if (m_Data->Head == m_Data->Items.m_length)
            {
                m_Data->Head = 0;
                m_Data->Items.m_length = 0;
            }
            return true;
        }
        public readonly void Clear() { m_Data->Head = 0; m_Data->Items.m_length = 0; }
        public readonly NativeArray<T> ToArray(AllocatorManager.AllocatorHandle allocator)
        {
            var result = new NativeArray<T>(Count, allocator.ToAllocator);
            for (var i = 0; i < result.Length; i++) result[i] = m_Data->Items.Ptr[m_Data->Head + i];
            return result;
        }
        public readonly ParallelWriter AsParallelWriter() => new ParallelWriter { m_Queue = this };
        public void Dispose()
        {
            if (m_Data == null) return;
            m_Data->Items.Dispose();
            AllocatorManager.Free(m_Data->Allocator, m_Data);
            m_Data = null;
        }
        public JobHandle Dispose(JobHandle inputDeps) { Dispose(); return inputDeps; }

        public struct ParallelWriter
        {
            internal NativeQueue<T> m_Queue;
            public void Enqueue(T value) => m_Queue.Enqueue(value);
        }
    }

    public unsafe struct NativeStream : INativeDisposable
    {
        internal struct Block { public Block* Next; public byte* Data; public int Used, Size; }
        internal struct Range { public Block* First; public Block* Last; public int Count, Open; }
        internal struct Data { public Range* Ranges; public int Length; public AllocatorManager.AllocatorHandle Allocator; }
        const int BlockSize = 4096;
        internal Data* m_Data;

        public NativeStream(int foreachCount, AllocatorManager.AllocatorHandle allocator)
        {
            m_Data = AllocatorManager.Allocate<Data>(allocator);
            *m_Data = new Data { Length = foreachCount, Allocator = allocator, Ranges = AllocatorManager.Allocate<Range>(allocator, Math.Max(1, foreachCount)) };
            for (var i = 0; i < foreachCount; i++) m_Data->Ranges[i] = default;
        }

        public readonly bool IsCreated => m_Data != null;
        public readonly int ForEachCount => m_Data->Length;
        public readonly bool IsEmpty() => Count() == 0;
        public readonly int Count()
        {
            var count = 0;
            for (var i = 0; i < m_Data->Length; i++) count += m_Data->Ranges[i].Count;
            return count;
        }
        public readonly Writer AsWriter() => new Writer { m_Data = m_Data, m_Index = -1 };
        public readonly Reader AsReader() => new Reader { m_Data = m_Data };
        public void Dispose()
        {
            if (m_Data == null) return;
            var allocator = m_Data->Allocator;
            for (var i = 0; i < m_Data->Length; i++)
                for (var block = m_Data->Ranges[i].First; block != null;)
                {
                    var next = block->Next;
                    AllocatorManager.Free(allocator, block->Data);
                    AllocatorManager.Free(allocator, block);
                    block = next;
                }
            AllocatorManager.Free(allocator, m_Data->Ranges);
            AllocatorManager.Free(allocator, m_Data);
            m_Data = null;
        }
        public JobHandle Dispose(JobHandle inputDeps) { Dispose(); return inputDeps; }

        public struct Writer
        {
            internal Data* m_Data;
            internal int m_Index;
            public readonly int ForEachCount => m_Data->Length;
            public void PatchMinMaxRange(int foreachIndex) { }
            public void BeginForEachIndex(int index)
            {
                if ((uint)index >= (uint)m_Data->Length) throw new ArgumentException("Index " + index + " is out of range of ForEachCount " + m_Data->Length);
                if (m_Data->Ranges[index].First != null || m_Data->Ranges[index].Open != 0) throw new ArgumentException("BeginForEachIndex can only be called once for the same index (" + index + ").");
                m_Index = index;
                m_Data->Ranges[index].Open = 1;
            }
            public void EndForEachIndex() => m_Index = -1;
            public byte* Allocate(int size)
            {
                if (m_Index < 0) throw new InvalidOperationException("Allocate must be called within BeginForEachIndex / EndForEachIndex");
                var range = m_Data->Ranges + m_Index;
                if (range->Last == null || range->Last->Used + size > range->Last->Size)
                {
                    var block = AllocatorManager.Allocate<Block>(m_Data->Allocator);
                    var bytes = Math.Max(BlockSize, size);
                    *block = new Block { Data = (byte*)AllocatorManager.Allocate(m_Data->Allocator, bytes, 16), Size = bytes };
                    if (range->Last == null) range->First = block;
                    else range->Last->Next = block;
                    range->Last = block;
                }
                var at = range->Last->Data + range->Last->Used;
                range->Last->Used += size;
                range->Count++;
                return at;
            }
            public ref T Allocate<T>() where T : unmanaged => ref *(T*)Allocate(sizeof(T));
            public void Write<T>(T value) where T : unmanaged => *(T*)Allocate(sizeof(T)) = value;
        }

        public struct Reader
        {
            internal Data* m_Data;
            internal Block* m_Block;
            internal int m_At, m_Left;
            public readonly int ForEachCount => m_Data->Length;
            public readonly int RemainingItemCount => m_Left;
            public readonly int Count()
            {
                var count = 0;
                for (var i = 0; i < m_Data->Length; i++) count += m_Data->Ranges[i].Count;
                return count;
            }
            public int BeginForEachIndex(int index)
            {
                m_Block = m_Data->Ranges[index].First;
                m_At = 0;
                m_Left = m_Data->Ranges[index].Count;
                return m_Left;
            }
            public void EndForEachIndex()
            {
                if (m_Left != 0) throw new ArgumentException("Not all elements (Count: " + m_Left + ") have been read. If this is intentional, simply skip calling EndForEachIndex();");
            }
            public byte* ReadUnsafePtr(int size)
            {
                if (m_Left == 0) throw new ArgumentException("There are no more items left to be read.");
                if (m_At >= m_Block->Used)
                {
                    m_Block = m_Block->Next;
                    m_At = 0;
                }
                var at = m_Block->Data + m_At;
                m_At += size;
                m_Left--;
                return at;
            }
            public ref T Read<T>() where T : unmanaged => ref *(T*)ReadUnsafePtr(sizeof(T));
            public ref T Peek<T>() where T : unmanaged
            {
                var block = m_Block;
                var at = m_At;
                if (at >= block->Used)
                {
                    block = block->Next;
                    at = 0;
                }
                return ref *(T*)(block->Data + at);
            }
        }
    }

    static class FixedText
    {
        public static unsafe string Read(byte* bytes, int length) => Encoding.UTF8.GetString(bytes, length);
        public static unsafe int Write(string source, byte* bytes, int capacity)
        {
            var length = Encoding.UTF8.GetByteCount(source ?? "");
            if (length > capacity) throw new ArgumentException("The string '" + source + "' does not fit into " + capacity + " bytes");
            if (length > 0) fixed (char* chars = source) Encoding.UTF8.GetBytes(chars, source.Length, bytes, capacity);
            return length;
        }
        public static unsafe int Hash(byte* bytes, int length)
        {
            var hash = 5381u;
            for (var i = 0; i < length; i++) hash = hash * 33 + bytes[i];
            return (int)hash;
        }
    }

    [StructLayout(LayoutKind.Sequential, Size = 32)]
    public unsafe struct FixedString32Bytes : IEquatable<FixedString32Bytes>, IComparable<FixedString32Bytes>, IEquatable<string>
    {
        public const int UTF8MaxLengthInBytes = 29;
        ushort m_Length;
        fixed byte m_Bytes[30];
        public FixedString32Bytes(string source)
        {
            this = default;
            fixed (byte* at = m_Bytes) m_Length = (ushort)FixedText.Write(source, at, UTF8MaxLengthInBytes);
        }
        public int Length { get => m_Length; set => m_Length = (ushort)value; }
        public int Capacity => UTF8MaxLengthInBytes;
        public bool IsEmpty => m_Length == 0;
        public override string ToString() { fixed (byte* at = m_Bytes) return FixedText.Read(at, m_Length); }
        public string Value => ToString();
        public bool Equals(FixedString32Bytes other)
        {
            if (m_Length != other.m_Length) return false;
            for (var i = 0; i < m_Length; i++) if (m_Bytes[i] != other.m_Bytes[i]) return false;
            return true;
        }
        public bool Equals(string other) => ToString() == other;
        public int CompareTo(FixedString32Bytes other) => string.CompareOrdinal(ToString(), other.ToString());
        public override bool Equals(object obj) => obj is FixedString32Bytes other ? Equals(other) : obj is string text && Equals(text);
        public override int GetHashCode() { fixed (byte* at = m_Bytes) return FixedText.Hash(at, m_Length); }
        public static implicit operator FixedString32Bytes(string source) => new FixedString32Bytes(source);
        public static bool operator ==(in FixedString32Bytes a, in FixedString32Bytes b) => a.Equals(b);
        public static bool operator !=(in FixedString32Bytes a, in FixedString32Bytes b) => !a.Equals(b);
        public static bool operator ==(in FixedString32Bytes a, string b) => a.Equals(b);
        public static bool operator !=(in FixedString32Bytes a, string b) => !a.Equals(b);
        public void Append(string text) => this = new FixedString32Bytes(ToString() + text);
        public void Append(int value) => Append(value.ToString());
    }

    [StructLayout(LayoutKind.Sequential, Size = 64)]
    public unsafe struct FixedString64Bytes : IEquatable<FixedString64Bytes>, IComparable<FixedString64Bytes>, IEquatable<string>
    {
        public const int UTF8MaxLengthInBytes = 61;
        ushort m_Length;
        fixed byte m_Bytes[62];
        public FixedString64Bytes(string source)
        {
            this = default;
            fixed (byte* at = m_Bytes) m_Length = (ushort)FixedText.Write(source, at, UTF8MaxLengthInBytes);
        }
        public int Length { get => m_Length; set => m_Length = (ushort)value; }
        public int Capacity => UTF8MaxLengthInBytes;
        public bool IsEmpty => m_Length == 0;
        public override string ToString() { fixed (byte* at = m_Bytes) return FixedText.Read(at, m_Length); }
        public string Value => ToString();
        public bool Equals(FixedString64Bytes other)
        {
            if (m_Length != other.m_Length) return false;
            for (var i = 0; i < m_Length; i++) if (m_Bytes[i] != other.m_Bytes[i]) return false;
            return true;
        }
        public bool Equals(string other) => ToString() == other;
        public int CompareTo(FixedString64Bytes other) => string.CompareOrdinal(ToString(), other.ToString());
        public override bool Equals(object obj) => obj is FixedString64Bytes other ? Equals(other) : obj is string text && Equals(text);
        public override int GetHashCode() { fixed (byte* at = m_Bytes) return FixedText.Hash(at, m_Length); }
        public static implicit operator FixedString64Bytes(string source) => new FixedString64Bytes(source);
        public static bool operator ==(in FixedString64Bytes a, in FixedString64Bytes b) => a.Equals(b);
        public static bool operator !=(in FixedString64Bytes a, in FixedString64Bytes b) => !a.Equals(b);
        public static bool operator ==(in FixedString64Bytes a, string b) => a.Equals(b);
        public static bool operator !=(in FixedString64Bytes a, string b) => !a.Equals(b);
        public void Append(string text) => this = new FixedString64Bytes(ToString() + text);
        public void Append(int value) => Append(value.ToString());
    }

    [StructLayout(LayoutKind.Sequential, Size = 128)]
    public unsafe struct FixedString128Bytes : IEquatable<FixedString128Bytes>, IComparable<FixedString128Bytes>, IEquatable<string>
    {
        public const int UTF8MaxLengthInBytes = 125;
        ushort m_Length;
        fixed byte m_Bytes[126];
        public FixedString128Bytes(string source)
        {
            this = default;
            fixed (byte* at = m_Bytes) m_Length = (ushort)FixedText.Write(source, at, UTF8MaxLengthInBytes);
        }
        public int Length { get => m_Length; set => m_Length = (ushort)value; }
        public int Capacity => UTF8MaxLengthInBytes;
        public bool IsEmpty => m_Length == 0;
        public override string ToString() { fixed (byte* at = m_Bytes) return FixedText.Read(at, m_Length); }
        public string Value => ToString();
        public bool Equals(FixedString128Bytes other)
        {
            if (m_Length != other.m_Length) return false;
            for (var i = 0; i < m_Length; i++) if (m_Bytes[i] != other.m_Bytes[i]) return false;
            return true;
        }
        public bool Equals(string other) => ToString() == other;
        public int CompareTo(FixedString128Bytes other) => string.CompareOrdinal(ToString(), other.ToString());
        public override bool Equals(object obj) => obj is FixedString128Bytes other ? Equals(other) : obj is string text && Equals(text);
        public override int GetHashCode() { fixed (byte* at = m_Bytes) return FixedText.Hash(at, m_Length); }
        public static implicit operator FixedString128Bytes(string source) => new FixedString128Bytes(source);
        public static bool operator ==(in FixedString128Bytes a, in FixedString128Bytes b) => a.Equals(b);
        public static bool operator !=(in FixedString128Bytes a, in FixedString128Bytes b) => !a.Equals(b);
        public static bool operator ==(in FixedString128Bytes a, string b) => a.Equals(b);
        public static bool operator !=(in FixedString128Bytes a, string b) => !a.Equals(b);
        public void Append(string text) => this = new FixedString128Bytes(ToString() + text);
        public void Append(int value) => Append(value.ToString());
    }

    [StructLayout(LayoutKind.Sequential, Size = 512)]
    public unsafe struct FixedString512Bytes : IEquatable<FixedString512Bytes>, IComparable<FixedString512Bytes>, IEquatable<string>
    {
        public const int UTF8MaxLengthInBytes = 509;
        ushort m_Length;
        fixed byte m_Bytes[510];
        public FixedString512Bytes(string source)
        {
            this = default;
            fixed (byte* at = m_Bytes) m_Length = (ushort)FixedText.Write(source, at, UTF8MaxLengthInBytes);
        }
        public int Length { get => m_Length; set => m_Length = (ushort)value; }
        public int Capacity => UTF8MaxLengthInBytes;
        public bool IsEmpty => m_Length == 0;
        public override string ToString() { fixed (byte* at = m_Bytes) return FixedText.Read(at, m_Length); }
        public string Value => ToString();
        public bool Equals(FixedString512Bytes other)
        {
            if (m_Length != other.m_Length) return false;
            for (var i = 0; i < m_Length; i++) if (m_Bytes[i] != other.m_Bytes[i]) return false;
            return true;
        }
        public bool Equals(string other) => ToString() == other;
        public int CompareTo(FixedString512Bytes other) => string.CompareOrdinal(ToString(), other.ToString());
        public override bool Equals(object obj) => obj is FixedString512Bytes other ? Equals(other) : obj is string text && Equals(text);
        public override int GetHashCode() { fixed (byte* at = m_Bytes) return FixedText.Hash(at, m_Length); }
        public static implicit operator FixedString512Bytes(string source) => new FixedString512Bytes(source);
        public static bool operator ==(in FixedString512Bytes a, in FixedString512Bytes b) => a.Equals(b);
        public static bool operator !=(in FixedString512Bytes a, in FixedString512Bytes b) => !a.Equals(b);
        public static bool operator ==(in FixedString512Bytes a, string b) => a.Equals(b);
        public static bool operator !=(in FixedString512Bytes a, string b) => !a.Equals(b);
        public void Append(string text) => this = new FixedString512Bytes(ToString() + text);
        public void Append(int value) => Append(value.ToString());
    }

    [StructLayout(LayoutKind.Sequential, Size = 4096)]
    public unsafe struct FixedString4096Bytes : IEquatable<FixedString4096Bytes>, IComparable<FixedString4096Bytes>, IEquatable<string>
    {
        public const int UTF8MaxLengthInBytes = 4093;
        ushort m_Length;
        fixed byte m_Bytes[4094];
        public FixedString4096Bytes(string source)
        {
            this = default;
            fixed (byte* at = m_Bytes) m_Length = (ushort)FixedText.Write(source, at, UTF8MaxLengthInBytes);
        }
        public int Length { get => m_Length; set => m_Length = (ushort)value; }
        public int Capacity => UTF8MaxLengthInBytes;
        public bool IsEmpty => m_Length == 0;
        public override string ToString() { fixed (byte* at = m_Bytes) return FixedText.Read(at, m_Length); }
        public string Value => ToString();
        public bool Equals(FixedString4096Bytes other)
        {
            if (m_Length != other.m_Length) return false;
            for (var i = 0; i < m_Length; i++) if (m_Bytes[i] != other.m_Bytes[i]) return false;
            return true;
        }
        public bool Equals(string other) => ToString() == other;
        public int CompareTo(FixedString4096Bytes other) => string.CompareOrdinal(ToString(), other.ToString());
        public override bool Equals(object obj) => obj is FixedString4096Bytes other ? Equals(other) : obj is string text && Equals(text);
        public override int GetHashCode() { fixed (byte* at = m_Bytes) return FixedText.Hash(at, m_Length); }
        public static implicit operator FixedString4096Bytes(string source) => new FixedString4096Bytes(source);
        public static bool operator ==(in FixedString4096Bytes a, in FixedString4096Bytes b) => a.Equals(b);
        public static bool operator !=(in FixedString4096Bytes a, in FixedString4096Bytes b) => !a.Equals(b);
        public static bool operator ==(in FixedString4096Bytes a, string b) => a.Equals(b);
        public static bool operator !=(in FixedString4096Bytes a, string b) => !a.Equals(b);
        public void Append(string text) => this = new FixedString4096Bytes(ToString() + text);
        public void Append(int value) => Append(value.ToString());
    }

    [StructLayout(LayoutKind.Sequential, Size = 32)]
    public unsafe struct FixedList32Bytes<T> : INativeList<T>, IEnumerable<T> where T : unmanaged
    {
        ushort m_Length;
        fixed byte m_Bytes[30];
        static int Pad => Math.Max(0, Math.Min(6, (1 << System.Numerics.BitOperations.TrailingZeroCount(sizeof(T))) - 2));
        public int Capacity { readonly get => (30 - Pad) / sizeof(T); set { if (value > Capacity) throw new ArgumentOutOfRangeException(); } }
        public int Length { readonly get => m_Length; set { if ((uint)value > (uint)Capacity) throw new IndexOutOfRangeException(); m_Length = (ushort)value; } }
        public readonly bool IsEmpty => m_Length == 0;
        ref T At(int index)
        {
            if ((uint)index >= m_Length) throw new IndexOutOfRangeException("Index " + index + " is out of range of '" + m_Length + "' Length.");
            return ref U.Add(ref U.As<byte, T>(ref U.Add(ref m_Bytes[0], Pad)), index);
        }
        public T this[int index] { readonly get { var copy = this; return copy.At(index); } set => At(index) = value; }
        public ref T ElementAt(int index) => ref U.AsRef<T>(U.AsPointer(ref At(index)));
        public void Add(in T item)
        {
            if (m_Length == Capacity) throw new InvalidOperationException("FixedList32Bytes is full (capacity " + Capacity + ")");
            m_Length++;
            At(m_Length - 1) = item;
        }
        public void AddNoResize(in T item) => Add(in item);
        public void RemoveAt(int index)
        {
            for (var i = index; i + 1 < m_Length; i++) At(i) = At(i + 1);
            m_Length--;
        }
        public void RemoveAtSwapBack(int index) { At(index) = At(m_Length - 1); m_Length--; }
        public void Clear() => m_Length = 0;
        public T[] ToArray() { var result = new T[m_Length]; for (var i = 0; i < m_Length; i++) result[i] = At(i); return result; }
        public IEnumerator<T> GetEnumerator() => ((IEnumerable<T>)ToArray()).GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }

    [StructLayout(LayoutKind.Sequential, Size = 64)]
    public unsafe struct FixedList64Bytes<T> : INativeList<T>, IEnumerable<T> where T : unmanaged
    {
        ushort m_Length;
        fixed byte m_Bytes[62];
        static int Pad => Math.Max(0, Math.Min(6, (1 << System.Numerics.BitOperations.TrailingZeroCount(sizeof(T))) - 2));
        public int Capacity { readonly get => (62 - Pad) / sizeof(T); set { if (value > Capacity) throw new ArgumentOutOfRangeException(); } }
        public int Length { readonly get => m_Length; set { if ((uint)value > (uint)Capacity) throw new IndexOutOfRangeException(); m_Length = (ushort)value; } }
        public readonly bool IsEmpty => m_Length == 0;
        ref T At(int index)
        {
            if ((uint)index >= m_Length) throw new IndexOutOfRangeException("Index " + index + " is out of range of '" + m_Length + "' Length.");
            return ref U.Add(ref U.As<byte, T>(ref U.Add(ref m_Bytes[0], Pad)), index);
        }
        public T this[int index] { readonly get { var copy = this; return copy.At(index); } set => At(index) = value; }
        public ref T ElementAt(int index) => ref U.AsRef<T>(U.AsPointer(ref At(index)));
        public void Add(in T item)
        {
            if (m_Length == Capacity) throw new InvalidOperationException("FixedList64Bytes is full (capacity " + Capacity + ")");
            m_Length++;
            At(m_Length - 1) = item;
        }
        public void AddNoResize(in T item) => Add(in item);
        public void RemoveAt(int index)
        {
            for (var i = index; i + 1 < m_Length; i++) At(i) = At(i + 1);
            m_Length--;
        }
        public void RemoveAtSwapBack(int index) { At(index) = At(m_Length - 1); m_Length--; }
        public void Clear() => m_Length = 0;
        public T[] ToArray() { var result = new T[m_Length]; for (var i = 0; i < m_Length; i++) result[i] = At(i); return result; }
        public IEnumerator<T> GetEnumerator() => ((IEnumerable<T>)ToArray()).GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }

    [StructLayout(LayoutKind.Sequential, Size = 128)]
    public unsafe struct FixedList128Bytes<T> : INativeList<T>, IEnumerable<T> where T : unmanaged
    {
        ushort m_Length;
        fixed byte m_Bytes[126];
        static int Pad => Math.Max(0, Math.Min(6, (1 << System.Numerics.BitOperations.TrailingZeroCount(sizeof(T))) - 2));
        public int Capacity { readonly get => (126 - Pad) / sizeof(T); set { if (value > Capacity) throw new ArgumentOutOfRangeException(); } }
        public int Length { readonly get => m_Length; set { if ((uint)value > (uint)Capacity) throw new IndexOutOfRangeException(); m_Length = (ushort)value; } }
        public readonly bool IsEmpty => m_Length == 0;
        ref T At(int index)
        {
            if ((uint)index >= m_Length) throw new IndexOutOfRangeException("Index " + index + " is out of range of '" + m_Length + "' Length.");
            return ref U.Add(ref U.As<byte, T>(ref U.Add(ref m_Bytes[0], Pad)), index);
        }
        public T this[int index] { readonly get { var copy = this; return copy.At(index); } set => At(index) = value; }
        public ref T ElementAt(int index) => ref U.AsRef<T>(U.AsPointer(ref At(index)));
        public void Add(in T item)
        {
            if (m_Length == Capacity) throw new InvalidOperationException("FixedList128Bytes is full (capacity " + Capacity + ")");
            m_Length++;
            At(m_Length - 1) = item;
        }
        public void AddNoResize(in T item) => Add(in item);
        public void RemoveAt(int index)
        {
            for (var i = index; i + 1 < m_Length; i++) At(i) = At(i + 1);
            m_Length--;
        }
        public void RemoveAtSwapBack(int index) { At(index) = At(m_Length - 1); m_Length--; }
        public void Clear() => m_Length = 0;
        public T[] ToArray() { var result = new T[m_Length]; for (var i = 0; i < m_Length; i++) result[i] = At(i); return result; }
        public IEnumerator<T> GetEnumerator() => ((IEnumerable<T>)ToArray()).GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }

    [StructLayout(LayoutKind.Sequential, Size = 512)]
    public unsafe struct FixedList512Bytes<T> : INativeList<T>, IEnumerable<T> where T : unmanaged
    {
        ushort m_Length;
        fixed byte m_Bytes[510];
        static int Pad => Math.Max(0, Math.Min(6, (1 << System.Numerics.BitOperations.TrailingZeroCount(sizeof(T))) - 2));
        public int Capacity { readonly get => (510 - Pad) / sizeof(T); set { if (value > Capacity) throw new ArgumentOutOfRangeException(); } }
        public int Length { readonly get => m_Length; set { if ((uint)value > (uint)Capacity) throw new IndexOutOfRangeException(); m_Length = (ushort)value; } }
        public readonly bool IsEmpty => m_Length == 0;
        ref T At(int index)
        {
            if ((uint)index >= m_Length) throw new IndexOutOfRangeException("Index " + index + " is out of range of '" + m_Length + "' Length.");
            return ref U.Add(ref U.As<byte, T>(ref U.Add(ref m_Bytes[0], Pad)), index);
        }
        public T this[int index] { readonly get { var copy = this; return copy.At(index); } set => At(index) = value; }
        public ref T ElementAt(int index) => ref U.AsRef<T>(U.AsPointer(ref At(index)));
        public void Add(in T item)
        {
            if (m_Length == Capacity) throw new InvalidOperationException("FixedList512Bytes is full (capacity " + Capacity + ")");
            m_Length++;
            At(m_Length - 1) = item;
        }
        public void AddNoResize(in T item) => Add(in item);
        public void RemoveAt(int index)
        {
            for (var i = index; i + 1 < m_Length; i++) At(i) = At(i + 1);
            m_Length--;
        }
        public void RemoveAtSwapBack(int index) { At(index) = At(m_Length - 1); m_Length--; }
        public void Clear() => m_Length = 0;
        public T[] ToArray() { var result = new T[m_Length]; for (var i = 0; i < m_Length; i++) result[i] = At(i); return result; }
        public IEnumerator<T> GetEnumerator() => ((IEnumerable<T>)ToArray()).GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }

    [StructLayout(LayoutKind.Sequential, Size = 4096)]
    public unsafe struct FixedList4096Bytes<T> : INativeList<T>, IEnumerable<T> where T : unmanaged
    {
        ushort m_Length;
        fixed byte m_Bytes[4094];
        static int Pad => Math.Max(0, Math.Min(6, (1 << System.Numerics.BitOperations.TrailingZeroCount(sizeof(T))) - 2));
        public int Capacity { readonly get => (4094 - Pad) / sizeof(T); set { if (value > Capacity) throw new ArgumentOutOfRangeException(); } }
        public int Length { readonly get => m_Length; set { if ((uint)value > (uint)Capacity) throw new IndexOutOfRangeException(); m_Length = (ushort)value; } }
        public readonly bool IsEmpty => m_Length == 0;
        ref T At(int index)
        {
            if ((uint)index >= m_Length) throw new IndexOutOfRangeException("Index " + index + " is out of range of '" + m_Length + "' Length.");
            return ref U.Add(ref U.As<byte, T>(ref U.Add(ref m_Bytes[0], Pad)), index);
        }
        public T this[int index] { readonly get { var copy = this; return copy.At(index); } set => At(index) = value; }
        public ref T ElementAt(int index) => ref U.AsRef<T>(U.AsPointer(ref At(index)));
        public void Add(in T item)
        {
            if (m_Length == Capacity) throw new InvalidOperationException("FixedList4096Bytes is full (capacity " + Capacity + ")");
            m_Length++;
            At(m_Length - 1) = item;
        }
        public void AddNoResize(in T item) => Add(in item);
        public void RemoveAt(int index)
        {
            for (var i = index; i + 1 < m_Length; i++) At(i) = At(i + 1);
            m_Length--;
        }
        public void RemoveAtSwapBack(int index) { At(index) = At(m_Length - 1); m_Length--; }
        public void Clear() => m_Length = 0;
        public T[] ToArray() { var result = new T[m_Length]; for (var i = 0; i < m_Length; i++) result[i] = At(i); return result; }
        public IEnumerator<T> GetEnumerator() => ((IEnumerable<T>)ToArray()).GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }

    public static class FixedListExtensions
    {
        public static bool Contains<T, V>(this ref FixedList32Bytes<T> list, V value) where T : unmanaged, IEquatable<V> => list.IndexOf(value) >= 0;
        public static int IndexOf<T, V>(this ref FixedList32Bytes<T> list, V value) where T : unmanaged, IEquatable<V>
        {
            for (var i = 0; i < list.Length; i++) if (list[i].Equals(value)) return i;
            return -1;
        }
        public static bool Contains<T, V>(this ref FixedList64Bytes<T> list, V value) where T : unmanaged, IEquatable<V> => list.IndexOf(value) >= 0;
        public static int IndexOf<T, V>(this ref FixedList64Bytes<T> list, V value) where T : unmanaged, IEquatable<V>
        {
            for (var i = 0; i < list.Length; i++) if (list[i].Equals(value)) return i;
            return -1;
        }
        public static bool Contains<T, V>(this ref FixedList128Bytes<T> list, V value) where T : unmanaged, IEquatable<V> => list.IndexOf(value) >= 0;
        public static int IndexOf<T, V>(this ref FixedList128Bytes<T> list, V value) where T : unmanaged, IEquatable<V>
        {
            for (var i = 0; i < list.Length; i++) if (list[i].Equals(value)) return i;
            return -1;
        }
        public static bool Contains<T, V>(this ref FixedList512Bytes<T> list, V value) where T : unmanaged, IEquatable<V> => list.IndexOf(value) >= 0;
        public static int IndexOf<T, V>(this ref FixedList512Bytes<T> list, V value) where T : unmanaged, IEquatable<V>
        {
            for (var i = 0; i < list.Length; i++) if (list[i].Equals(value)) return i;
            return -1;
        }
        public static bool Contains<T, V>(this ref FixedList4096Bytes<T> list, V value) where T : unmanaged, IEquatable<V> => list.IndexOf(value) >= 0;
        public static int IndexOf<T, V>(this ref FixedList4096Bytes<T> list, V value) where T : unmanaged, IEquatable<V>
        {
            for (var i = 0; i < list.Length; i++) if (list[i].Equals(value)) return i;
            return -1;
        }
    }
}


namespace Unity.Collections.LowLevel.Unsafe
{
    public unsafe struct UnsafeList<T> : INativeDisposable, INativeList<T>, IEnumerable<T> where T : unmanaged
    {
        public T* Ptr;
        public int m_length;
        public int m_capacity;
        public AllocatorManager.AllocatorHandle Allocator;

        public UnsafeList(int initialCapacity, AllocatorManager.AllocatorHandle allocator, NativeArrayOptions options = NativeArrayOptions.UninitializedMemory)
        {
            Ptr = null;
            m_length = 0;
            m_capacity = 0;
            Allocator = allocator;
            SetCapacity(Math.Max(initialCapacity, 1));
            if (options == NativeArrayOptions.ClearMemory) UnsafeUtility.MemClear(Ptr, (long)m_capacity * sizeof(T));
        }

        public UnsafeList(T* ptr, int length)
        {
            Ptr = ptr;
            m_length = length;
            m_capacity = length;
            Allocator = AllocatorManager.None;
        }

        public static UnsafeList<T>* Create(int initialCapacity, AllocatorManager.AllocatorHandle allocator, NativeArrayOptions options = NativeArrayOptions.UninitializedMemory)
        {
            var list = AllocatorManager.Allocate<UnsafeList<T>>(allocator);
            *list = new UnsafeList<T>(initialCapacity, allocator, options);
            return list;
        }

        public static void Destroy(UnsafeList<T>* list)
        {
            var allocator = list->Allocator;
            list->Dispose();
            AllocatorManager.Free(allocator, list);
        }

        public readonly bool IsCreated => Ptr != null;
        public readonly bool IsEmpty => m_length == 0;
        public int Length { readonly get => m_length; set { if (value > m_capacity) Resize(value, NativeArrayOptions.UninitializedMemory); else m_length = value; } }
        public int Capacity { readonly get => m_capacity; set => SetCapacity(value); }
        public T this[int index] { readonly get => *At(index); set => *At(index) = value; }
        public ref T ElementAt(int index) => ref *At(index);
        readonly T* At(int index)
        {
            if ((uint)index >= (uint)m_length) throw new IndexOutOfRangeException("Index " + index + " is out of range in container of '" + m_length + "' Length.");
            return Ptr + index;
        }

        public void SetCapacity(int capacity)
        {
            var size = Math.Max(capacity, 64 / sizeof(T));
            size = (int)System.Numerics.BitOperations.RoundUpToPowerOf2((uint)size);
            if (size == m_capacity) return;
            if (size < m_length) throw new ArgumentOutOfRangeException(nameof(capacity));
            Reallocate(size);
        }

        void Reallocate(int size)
        {
            var next = size == 0 ? null : (T*)StandIn.Heap.Alloc((long)size * sizeof(T), UnsafeUtility.AlignOf<T>(), Allocator.Index);
            if (Ptr != null)
            {
                if (m_length > 0) Buffer.MemoryCopy(Ptr, next, (long)size * sizeof(T), (long)m_length * sizeof(T));
                StandIn.Heap.Release(Ptr, Allocator.Index);
            }
            Ptr = next;
            m_capacity = size;
        }

        public void TrimExcess() { if (m_capacity != m_length) Reallocate(m_length); }
        public void Resize(int length, NativeArrayOptions options = NativeArrayOptions.UninitializedMemory)
        {
            var before = m_length;
            if (length > m_capacity) SetCapacity(length);
            m_length = length;
            if (options == NativeArrayOptions.ClearMemory && length > before) UnsafeUtility.MemClear(Ptr + before, (long)(length - before) * sizeof(T));
        }

        public void Add(in T value)
        {
            var copy = value;
            if (m_length == m_capacity) SetCapacity(m_length + 1);
            Ptr[m_length++] = copy;
        }

        public void AddNoResize(T value)
        {
            if (m_length == m_capacity) throw new InvalidOperationException("AddNoResize assumes that list capacity is sufficient (Capacity " + m_capacity + ", Length " + m_length + ")");
            Ptr[m_length++] = value;
        }

        public void AddRange(void* ptr, int count)
        {
            var at = m_length;
            Resize(m_length + count);
            UnsafeUtility.MemCpy(Ptr + at, ptr, (long)count * sizeof(T));
        }
        public void AddRange(UnsafeList<T> list) => AddRange(list.Ptr, list.m_length);
        public void RemoveAt(int index) => RemoveRange(index, 1);
        public void RemoveAtSwapBack(int index) { Ptr[index] = Ptr[m_length - 1]; m_length--; }
        public void RemoveRange(int index, int count)
        {
            if (index < 0 || count < 0 || index + count > m_length) throw new ArgumentOutOfRangeException(nameof(count));
            UnsafeUtility.MemMove(Ptr + index, Ptr + index + count, (long)(m_length - index - count) * sizeof(T));
            m_length -= count;
        }
        public void InsertRange(int index, int count)
        {
            var before = m_length;
            Resize(m_length + count);
            UnsafeUtility.MemMove(Ptr + index + count, Ptr + index, (long)(before - index) * sizeof(T));
        }
        public void Clear() => m_length = 0;
        public void Dispose()
        {
            if (Ptr == null) return;
            if (Allocator.Index > 1) StandIn.Heap.Release(Ptr, Allocator.Index);
            this = default;
        }
        public JobHandle Dispose(JobHandle inputDeps) { Dispose(); return inputDeps; }
        public IEnumerator<T> GetEnumerator() { for (var i = 0; i < m_length; i++) yield return this[i]; }
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }

    public unsafe struct UnsafeHashMap<TKey, TValue> : INativeDisposable where TKey : unmanaged, IEquatable<TKey> where TValue : unmanaged
    {
        NativeHashMap<TKey, TValue> m_Map;
        public UnsafeHashMap(int capacity, AllocatorManager.AllocatorHandle allocator) => m_Map = new NativeHashMap<TKey, TValue>(capacity, allocator);
        public bool IsCreated => m_Map.IsCreated;
        public bool IsEmpty => m_Map.IsEmpty;
        public int Count => m_Map.Count;
        public int Capacity { get => m_Map.Capacity; set => m_Map.Capacity = value; }
        public void Clear() => m_Map.Clear();
        public bool TryAdd(TKey key, TValue item) => m_Map.TryAdd(key, item);
        public void Add(TKey key, TValue item) => m_Map.Add(key, item);
        public bool Remove(TKey key) => m_Map.Remove(key);
        public bool ContainsKey(TKey key) => m_Map.ContainsKey(key);
        public bool TryGetValue(TKey key, out TValue item) => m_Map.TryGetValue(key, out item);
        public TValue this[TKey key] { get => m_Map[key]; set => m_Map[key] = value; }
        public NativeArray<TKey> GetKeyArray(AllocatorManager.AllocatorHandle allocator) => m_Map.GetKeyArray(allocator);
        public NativeHashMap<TKey, TValue>.Enumerator GetEnumerator() => m_Map.GetEnumerator();
        public void Dispose() => m_Map.Dispose();
        public JobHandle Dispose(JobHandle inputDeps) { Dispose(); return inputDeps; }
    }

    public unsafe struct UnsafeHashSet<T> : INativeDisposable where T : unmanaged, IEquatable<T>
    {
        NativeHashSet<T> m_Set;
        public UnsafeHashSet(int capacity, AllocatorManager.AllocatorHandle allocator) => m_Set = new NativeHashSet<T>(capacity, allocator);
        public bool IsCreated => m_Set.IsCreated;
        public bool IsEmpty => m_Set.IsEmpty;
        public int Count => m_Set.Count;
        public void Clear() => m_Set.Clear();
        public bool Add(T item) => m_Set.Add(item);
        public bool Remove(T item) => m_Set.Remove(item);
        public bool Contains(T item) => m_Set.Contains(item);
        public NativeHashSet<T>.Enumerator GetEnumerator() => m_Set.GetEnumerator();
        public void Dispose() => m_Set.Dispose();
        public JobHandle Dispose(JobHandle inputDeps) { Dispose(); return inputDeps; }
    }
}
