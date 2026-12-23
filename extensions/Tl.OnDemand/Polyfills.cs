global using System.Runtime.CompilerServices;
global using System.Runtime.InteropServices;
global using static System.Runtime.CompilerServices.MethodImplOptions;
#if NET
global using System.Runtime.Intrinsics.X86;
global using static System.Runtime.InteropServices.NativeMemory;
#else
global using static Tl.NativeAlloc;
#endif

[module: SkipLocalsInit]
