using System;

namespace Tl.Testing
{
    public sealed class DoesNotGoBackException : Exception
    {
        public DoesNotGoBackException(string message) : base(message)
        {
        }
    }
}
