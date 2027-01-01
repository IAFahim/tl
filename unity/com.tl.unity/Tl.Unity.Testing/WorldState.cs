using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Tl.Unity;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Entities;
using Unity.Transforms;

namespace Tl.Testing
{
    sealed class Cast
    {
        public readonly Dictionary<Entity, string> Names = new Dictionary<Entity, string>();
        public readonly Dictionary<Entity, string> AttributionNames = new Dictionary<Entity, string>();
        public readonly HashSet<Entity> Background = new HashSet<Entity>();
        public readonly HashSet<Type> TlsOwn = new HashSet<Type>();
    }

    sealed class WorldState
    {
        const int SpawnedLater = -1;
        const int NoLongerThere = -2;

        readonly Dictionary<Entity, SortedDictionary<string, Part>> cast = new Dictionary<Entity, SortedDictionary<string, Part>>();
        IReadOnlyDictionary<Entity, string> names;
        IReadOnlyDictionary<Entity, string> attributionNames;
        readonly List<string> spawned = new List<string>();
        readonly List<SortedDictionary<string, Part>> spawnedParts = new List<SortedDictionary<string, Part>>();

        public static WorldState Of(EntityManager manager, Cast known)
        {
            manager.CompleteAllTrackedJobs();
            var state = new WorldState { names = known.Names, attributionNames = known.AttributionNames };
            using var all = manager.GetAllEntities(Allocator.Temp);
            foreach (var entity in all)
            {
                if (known.Background.Contains(entity) || manager.HasComponent<TlDestroyed>(entity)) continue;
                var parts = PartsOf(manager, entity, known);
                if (known.Names.ContainsKey(entity)) state.cast.Add(entity, parts);
                else if (parts.Count > 0)
                {
                    state.spawned.Add(string.Join(", ", parts.Select(part => part.Key + part.Value)));
                    state.spawnedParts.Add(parts);
                }
            }
            state.spawned.Sort(StringComparer.Ordinal);
            return state;
        }

        public bool Differs(WorldState other, Type component)
        {
            foreach (var pair in cast)
            {
                pair.Value.TryGetValue(component.FullName, out var mine);
                Part theirs = null;
                if (other.cast.TryGetValue(pair.Key, out var parts)) parts.TryGetValue(component.FullName, out theirs);
                if (mine == null ? theirs != null : theirs == null || !mine.Same(theirs)) return true;
            }
            var name = component.FullName;
            return spawned.Count(one => one.Contains(name)) != other.spawned.Count(one => one.Contains(name));
        }

        public bool AttributionDiffers(WorldState other, Type type)
        {
            if (!ReferenceEquals(attributionNames, other.attributionNames) &&
                !attributionNames.Values.OrderBy(name => name, StringComparer.Ordinal)
                    .SequenceEqual(other.attributionNames.Values.OrderBy(name => name, StringComparer.Ordinal))) return true;
            var mine = Declared(type);
            var theirs = other.Declared(type);
            if (mine.Count != theirs.Count) return true;
            foreach (var pair in mine)
                if (!theirs.TryGetValue(pair.Key, out var part) || !pair.Value.SameAttributed(part, this, other)) return true;

            var remaining = other.spawnedParts.Select(parts => DeclaredPart(parts, type)).Where(part => part != null).ToList();
            foreach (var parts in spawnedParts)
            {
                var part = DeclaredPart(parts, type);
                if (part == null) continue;
                var index = remaining.FindIndex(one => part.SameAttributed(one, this, other));
                if (index < 0) return true;
                remaining.RemoveAt(index);
            }
            return remaining.Count != 0;
        }

        Dictionary<string, Part> Declared(Type type)
        {
            var found = new Dictionary<string, Part>(StringComparer.Ordinal);
            foreach (var pair in cast)
            {
                var part = DeclaredPart(pair.Value, type);
                if (part != null) found.Add(attributionNames[pair.Key], part);
            }
            return found;
        }

        static Part DeclaredPart(SortedDictionary<string, Part> parts, Type type)
            => parts.TryGetValue(type.FullName, out var part) && part.Component == type ? part : null;

        string AttributionIdentity(Entity entity)
        {
            if (entity == Entity.Null) return "null";
            if (entity.Index == SpawnedLater) return "spawned";
            if (entity.Index == NoLongerThere) return "gone";
            return attributionNames.TryGetValue(entity, out var identity) ? "known:" + identity : "unknown";
        }

        public string WhatDiffers(WorldState right)
        {
            foreach (var pair in right.cast)
            {
                if (!cast.TryGetValue(pair.Key, out var mine)) return $"{names[pair.Key]} is gone";
                foreach (var type in pair.Value.Keys.Union(mine.Keys))
                {
                    pair.Value.TryGetValue(type, out var expected);
                    mine.TryGetValue(type, out var found);
                    var name = type.Substring(type.LastIndexOf('.') + 1);
                    if (found == null) return $"{names[pair.Key]} has no {name}, but it had one";
                    if (expected == null) return $"{names[pair.Key]} still has {name}, and it had none";
                    var difference = found.WhatDiffers(expected);
                    if (difference != null) return $"{name}{difference} on {names[pair.Key]}";
                }
            }
            foreach (var entity in cast.Keys)
                if (!right.cast.ContainsKey(entity)) return $"{names[entity]} is back, but it was gone";
            var extra = new List<string>(spawned);
            foreach (var one in right.spawned)
                if (!extra.Remove(one)) return spawned.Count < right.spawned.Count ? $"something that was spawned is gone: {Short(one)}" : $"something that was spawned is different: {Short(one)}";
            return extra.Count == 0 ? null : $"something that was spawned is still there: {Short(extra[0])}";
        }

        static string Short(string text) => text.Length < 160 ? text : text.Substring(0, 160) + "...";

        static unsafe SortedDictionary<string, Part> PartsOf(EntityManager manager, Entity entity, Cast known)
        {
            var parts = new SortedDictionary<string, Part>(StringComparer.Ordinal);
            var stored = manager.GetStorageInfo(entity);
            using var types = manager.GetComponentTypes(entity, Allocator.Temp);
            foreach (var component in types)
            {
                var type = component.GetManagedType();
                if (type == null || component.IsSharedComponent || type.IsClass || component.IsChunkComponent || known.TlsOwn.Contains(type) || IsBookkeeping(type)) continue;
                var part = new Part { Component = type, Fields = Field.Of(type), IsEnabled = !component.IsEnableable || manager.IsComponentEnabled(entity, component), Size = 1 };
                var handle = manager.GetDynamicComponentTypeHandle(ComponentType.ReadOnly(component.TypeIndex));
                if (component.IsBuffer)
                {
                    var buffers = stored.Chunk.GetUntypedBufferAccessor(ref handle);
                    var at = buffers.GetUnsafeReadOnlyPtrAndLength(stored.IndexInChunk, out var length);
                    part.Size = buffers.ElementSize;
                    part.Data = Copy(at, length * part.Size);
                    if (length == 0 || component.TypeIndex == TypeManager.GetTypeIndex<LinkedEntityGroup>() && length == 1 && *(Entity*)at == entity) continue;
                }
                else if (component.IsZeroSized) part.Data = Array.Empty<byte>();
                else
                {
                    var size = TypeManager.GetTypeInfo(component.TypeIndex).SizeInChunk;
                    var column = stored.Chunk.GetDynamicComponentDataArrayReinterpret<byte>(ref handle, size);
                    part.Size = size;
                    part.Data = Copy((byte*)column.GetUnsafeReadOnlyPtr() + stored.IndexInChunk * size, size);
                }
                part.Rename(manager, known.Names);
                parts.Add(type.FullName, part);
            }
            return parts;
        }

        static bool IsBookkeeping(Type type)
            => type.Assembly == typeof(Tl.Unity.Playback).Assembly || type.IsGenericType && type.GetGenericTypeDefinition().Assembly == typeof(Tl.Unity.Playback).Assembly || IsWorkedOutAgain(type);

        static bool IsWorkedOutAgain(Type type) => type == typeof(LocalToWorld) || type == typeof(Child) || type == typeof(PreviousParent) || type == typeof(Simulate);

        static unsafe byte[] Copy(void* from, int size)
        {
            var bytes = new byte[size];
            if (size > 0)
                fixed (byte* to = bytes) UnsafeUtility.MemCpy(to, from, size);
            return bytes;
        }

        sealed class Part
        {
            public Type Component;
            public Field[] Fields;
            public byte[] Data;
            public int Size;
            public bool IsEnabled;

            int Length => Data.Length / Size;

            public bool Same(Part other) => WhatDiffers(other) == null;

            public bool SameAttributed(Part right, WorldState mine, WorldState theirs)
            {
                if (Component != right.Component || IsEnabled != right.IsEnabled || Size != right.Size || Data.Length != right.Data.Length)
                    return false;
                for (var element = 0; element * Size < Data.Length; element++)
                    foreach (var field in Fields)
                    {
                        var at = element * Size + field.Offset;
                        if (field.Type == typeof(Entity))
                        {
                            if (mine.AttributionIdentity(field.EntityAt(Data, at)) != theirs.AttributionIdentity(field.EntityAt(right.Data, at)))
                                return false;
                        }
                        else if (!Data.AsSpan(at, field.Size).SequenceEqual(right.Data.AsSpan(at, field.Size)))
                            return false;
                    }
                return true;
            }

            public string WhatDiffers(Part right)
            {
                if (IsEnabled != right.IsEnabled) return IsEnabled ? " is switched on, and it was off" : " is switched off, and it was on";
                if (Data.Length != right.Data.Length) return $" holds {Length} instead of {right.Length}";
                for (var element = 0; element * Size < Data.Length; element++)
                    foreach (var field in Fields)
                    {
                        var at = element * Size + field.Offset;
                        if (Data.AsSpan(at, field.Size).SequenceEqual(right.Data.AsSpan(at, field.Size))) continue;
                        return $"{(Length > 1 ? $"[{element}]" : "")}{field.Path} is {field.Read(Data, at)} instead of {field.Read(right.Data, at)}";
                    }
                return null;
            }

            public unsafe void Rename(EntityManager manager, IReadOnlyDictionary<Entity, string> cast)
            {
                fixed (byte* data = Data)
                    for (var element = 0; element * Size < Data.Length; element++)
                        foreach (var field in Fields)
                        {
                            if (field.Type != typeof(Entity)) continue;
                            var named = (Entity*)(data + element * Size + field.Offset);
                            if (*named == Entity.Null || cast.ContainsKey(*named)) continue;
                            *named = new Entity { Index = manager.Exists(*named) && !manager.HasComponent<TlDestroyed>(*named) ? SpawnedLater : NoLongerThere };
                        }
            }

            public override string ToString()
            {
                var said = IsEnabled ? " {" : " off {";
                for (var element = 0; element * Size < Data.Length; element++)
                    foreach (var field in Fields) said += $"{field.Path} {field.Read(Data, element * Size + field.Offset)} ";
                return said + "}";
            }
        }

        sealed class Field
        {
            static MethodInfo Reading => typeof(Field).GetMethod(nameof(ReadAs), BindingFlags.NonPublic | BindingFlags.Static);

            public string Path;
            public int Offset;
            public int Size;
            public Type Type;

            public static Field[] Of(Type type)
            {
                var found = new List<Field>();
                Add(found, type, "", 0);
                return found.ToArray();
            }

            public Entity EntityAt(byte[] data, int at) => (Entity)ReadAs<Entity>(data, at);

            public string Read(byte[] data, int at)
            {
                if (Type == typeof(Entity)) return NameOf((Entity)ReadAs<Entity>(data, at));
                if (Type == null) return BitConverter.ToString(data, at, Size);
                var value = Reading.MakeGenericMethod(Type).Invoke(null, new object[] { data, at });
                return value is IFormattable number && !(value is Enum) ? number.ToString(value is float ? "R" : null, System.Globalization.CultureInfo.InvariantCulture) : value.ToString();
            }

            static string NameOf(Entity entity) => entity == Entity.Null ? "nobody" : entity.Index == SpawnedLater ? "something spawned" : entity.Index == NoLongerThere ? "something that is gone" : entity.ToString();

            static unsafe object ReadAs<T>(byte[] data, int at) where T : unmanaged
            {
                fixed (byte* from = data) return *(T*)(from + at);
            }

            static void Add(List<Field> found, Type type, string path, int offset)
            {
                if (type == typeof(Entity) || type.IsPrimitive || type.IsEnum)
                {
                    found.Add(new Field { Path = path, Offset = offset, Size = UnsafeUtility.SizeOf(type), Type = type });
                    return;
                }
                if (type.IsExplicitLayout || type.IsPointer || type.IsDefined(typeof(System.Runtime.CompilerServices.UnsafeValueTypeAttribute)))
                {
                    found.Add(new Field { Path = path, Offset = offset, Size = type.IsPointer ? IntPtr.Size : UnsafeUtility.SizeOf(type) });
                    return;
                }
                foreach (var field in type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)) Add(found, field.FieldType, path + "." + field.Name, offset + UnsafeUtility.GetFieldOffset(field));
            }
        }
    }
}
