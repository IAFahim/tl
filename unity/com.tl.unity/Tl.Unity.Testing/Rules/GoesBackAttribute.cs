using System;
using System.Collections.Generic;

namespace Tl.Testing;

public enum GoesBackMode
{
    Directional = 0,
    Recorded = 1
}

[AttributeUsage(AttributeTargets.Method)]
public sealed class GoesBackAttribute(Type clip, Type changes, params Type[] alsoChanges) : Attribute
{
    public Type Clip { get; } = clip;

    public IReadOnlyList<Type> Changes { get; } = (Type[])[changes, .. alsoChanges];

    public GoesBackMode Mode { get; set; }

    public int Ticks { get; set; } = 24;
}
