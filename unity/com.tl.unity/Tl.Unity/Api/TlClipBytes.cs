using System;
#if UNITY_EDITOR || TL_STANDIN
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
#endif
using Unity.Collections.LowLevel.Unsafe;

namespace Tl.Unity
{
    public static class TlClipBytes
    {
#if UNITY_EDITOR || TL_STANDIN
        static class Layout<T> where T : unmanaged
        {
            internal static readonly int[] Padding = FindPadding();

            static int[] FindPadding()
            {
                var used = new bool[UnsafeUtility.SizeOf<T>()];
                Mark(typeof(T), 0, used);
                var padding = new List<int>();
                for (int i = 0; i < used.Length; i++)
                    if (!used[i]) padding.Add(i);
                return padding.ToArray();
            }
        }

        static void Mark(Type type, int start, bool[] used)
        {
            if (type.IsEnum) type = Enum.GetUnderlyingType(type);
            if (type.IsPrimitive || type.IsPointer)
            {
                int bytes = type.IsPointer ? IntPtr.Size : UnsafeUtility.SizeOf(type);
                Array.Fill(used, true, start, bytes);
                return;
            }
            var fields = type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            foreach (var attribute in type.CustomAttributes)
                if (attribute.AttributeType.FullName == "System.Runtime.CompilerServices.InlineArrayAttribute")
                {
                    int count = (int)attribute.ConstructorArguments[0].Value;
                    if (fields.Length != 1 || count < 1 || UnsafeUtility.SizeOf(type) != count * UnsafeUtility.SizeOf(fields[0].FieldType))
                        throw new InvalidOperationException($"Tl: cannot determine the inline element layout of {type.FullName}. Use a fixed buffer.");
                    var element = fields[0].FieldType;
                    int stride = UnsafeUtility.SizeOf(element);
                    for (int i = 0; i < count; i++) Mark(element, start + i * stride, used);
                    return;
                }
            foreach (var field in fields)
            {
                int offset = start + UnsafeUtility.GetFieldOffset(field);
                var buffer = field.GetCustomAttribute<FixedBufferAttribute>();
                if (buffer == null)
                    Mark(field.FieldType, offset, used);
                else
                    Array.Fill(used, true, offset, buffer.Length * UnsafeUtility.SizeOf(buffer.ElementType));
            }
        }
#endif

        public static int SizeOf<T>() where T : unmanaged
        {
            return UnsafeUtility.SizeOf<T>();
        }

        public static unsafe void Write<T>(in T clip, byte[] destination, int offset) where T : unmanaged
        {
            var size = UnsafeUtility.SizeOf<T>();
            if (destination == null || offset < 0 || offset + size > destination.Length)
                throw new ArgumentOutOfRangeException(nameof(offset));
#if UNITY_EDITOR || TL_STANDIN
            var padding = Layout<T>.Padding;
#endif
            var copy = clip;
            fixed (byte* target = &destination[offset])
                UnsafeUtility.MemCpy(target, &copy, size);
#if UNITY_EDITOR || TL_STANDIN
            foreach (var index in padding)
                destination[offset + index] = 0;
#endif
        }
    }
}
