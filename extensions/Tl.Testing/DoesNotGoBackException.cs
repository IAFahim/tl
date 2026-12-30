using System;

namespace Tl.Testing;

public sealed class DoesNotGoBackException(string message) : Exception(message) { }
