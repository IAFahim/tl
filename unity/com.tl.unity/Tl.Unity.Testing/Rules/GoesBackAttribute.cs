using System;
using System.Collections.Generic;

namespace Tl.Testing
{
    [AttributeUsage(AttributeTargets.Method)]
    public sealed class GoesBackAttribute : Attribute
    {
        public GoesBackAttribute(Type clip, Type changes, params Type[] alsoChanges)
        {
            Clip = clip;
            var all = new Type[alsoChanges.Length + 1];
            all[0] = changes;
            alsoChanges.CopyTo(all, 1);
            Changes = all;
        }

        public Type Clip { get; }

        public IReadOnlyList<Type> Changes { get; }

        public int Ticks { get; set; } = 24;
    }
}
