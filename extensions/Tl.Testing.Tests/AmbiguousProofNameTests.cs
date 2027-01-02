using System.Reflection;
using System.Reflection.Emit;
using Xunit;

namespace Tl.Testing.Tests;

public sealed class AmbiguousProofNameTests
{
    const string Label = "BeepClip in Samples.Replays";

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AmbiguousLabelCannotDispatchEitherNamespace(bool reverse)
    {
        var assembly = NewAssembly(out var module);
        var first = reverse ? "Bad" : "Good";
        var second = reverse ? "Good" : "Bad";
        AddSample(module, first + ".Samples", first);
        AddSample(module, second + ".Samples", second);
        AddSample(module, "Control.Solo", "ordinary");
        AddSample(module, "Recorded.Samples", "recorded", GoesBackMode.Recorded);

        var methods = GoesBack.Samples(assembly);
        Assert.Equal(4, methods.Count);
        foreach (var method in methods.Where(method => method.DeclaringType!.Namespace is "Good" or "Bad"))
            Assert.Equal(method.DeclaringType!.Namespace, Assert.Throws<ApplicationException>(() => GoesBack.Check(method)).Message);

        Assert.Throws<InvalidOperationException>(() => GoesBack.Prove(assembly, Label));
        var names = GoesBack.Cases(assembly);
        Assert.Equal("every clip has a proof", names[0]);
        Assert.Equal(4, names.Count);
        Assert.Single(names, name => name == Label);
        Assert.Contains("BeepClip in Solo.Replays", names);
        Assert.Contains(Label + " [recorded]", names);
        Assert.Equal("ordinary", Assert.Throws<ApplicationException>(() => GoesBack.Prove(assembly, "BeepClip in Solo.Replays")).Message);
        Assert.Equal("recorded", Assert.Throws<ApplicationException>(() => GoesBack.Prove(assembly, Label + " [recorded]")).Message);
    }

    [Fact]
    public void RecordedAndDirectionalLabelsRemainDistinct()
    {
        var assembly = NewAssembly(out var module);
        AddSample(module, "First.Samples", "directional");
        AddSample(module, "Second.Samples", "recorded", GoesBackMode.Recorded);
        var names = GoesBack.Cases(assembly);
        Assert.Equal(3, names.Count);
        Assert.Contains(Label, names);
        Assert.Contains(Label + " [recorded]", names);
        Assert.Equal("directional", Assert.Throws<ApplicationException>(() => GoesBack.Prove(assembly, Label)).Message);
        Assert.Equal("recorded", Assert.Throws<ApplicationException>(() => GoesBack.Prove(assembly, Label + " [recorded]")).Message);
    }

    [Fact]
    public void AmbiguousOverloadsCannotDispatchEitherMethod()
    {
        var assembly = NewAssembly(out var module);
        var type = SampleType(module, "Samples");
        AddMethod(type, typeof(Stage), "stage", GoesBackMode.Directional);
        AddMethod(type, typeof(object), "object", GoesBackMode.Directional);
        type.CreateType();

        var methods = GoesBack.Samples(assembly);
        Assert.Equal(2, methods.Count);
        foreach (var method in methods)
        {
            var marker = method.GetParameters()[0].ParameterType == typeof(Stage) ? "stage" : "object";
            Assert.Equal(marker, Assert.Throws<ApplicationException>(() => GoesBack.Check(method)).Message);
        }
        Assert.Throws<InvalidOperationException>(() => GoesBack.Prove(assembly, Label));
        Assert.Equal(new[] { "every clip has a proof", Label }, GoesBack.Cases(assembly));
    }

    [Fact]
    public void TheSameUniqueLabelInSeparateAssembliesDispatchesLocally()
    {
        var left = NewAssembly(out var first);
        AddSample(first, "Samples", "left");
        var right = NewAssembly(out var second);
        AddSample(second, "Samples", "right");

        foreach (var assembly in new[] { left, right })
            Assert.Equal(new[] { "every clip has a proof", Label }, GoesBack.Cases(assembly));
        Assert.Equal("right", Assert.Throws<ApplicationException>(() => GoesBack.Prove(right, Label)).Message);
        Assert.Equal("left", Assert.Throws<ApplicationException>(() => GoesBack.Prove(left, Label)).Message);
        Assert.Equal("left", Assert.Throws<ApplicationException>(() => GoesBack.Prove(left, Label)).Message);
        Assert.Equal("right", Assert.Throws<ApplicationException>(() => GoesBack.Prove(right, Label)).Message);
    }

    static AssemblyBuilder NewAssembly(out ModuleBuilder module)
    {
        var assembly = AssemblyBuilder.DefineDynamicAssembly(new AssemblyName("AmbiguousProofNames_" + Guid.NewGuid().ToString("N")), AssemblyBuilderAccess.RunAndCollect);
        module = assembly.DefineDynamicModule("Samples");
        return assembly;
    }

    static TypeBuilder SampleType(ModuleBuilder module, string name)
        => module.DefineType(name, TypeAttributes.NotPublic | TypeAttributes.Abstract | TypeAttributes.Sealed);

    static void AddSample(ModuleBuilder module, string name, string sentinel, GoesBackMode mode = GoesBackMode.Directional)
    {
        var type = SampleType(module, name);
        AddMethod(type, typeof(Stage), sentinel, mode);
        type.CreateType();
    }

    static void AddMethod(TypeBuilder type, Type parameter, string sentinel, GoesBackMode mode)
    {
        var method = type.DefineMethod("Replays", MethodAttributes.Private | MethodAttributes.Static, typeof(void), new[] { parameter });
        method.SetCustomAttribute(new CustomAttributeBuilder(
            typeof(GoesBackAttribute).GetConstructor(new[] { typeof(Type), typeof(Type), typeof(Type[]) })!,
            new object[] { typeof(BeepClip), typeof(Events<Beep>), Type.EmptyTypes },
            new[] { typeof(GoesBackAttribute).GetProperty(nameof(GoesBackAttribute.Mode))! }, new object[] { mode }));
        var code = method.GetILGenerator();
        code.Emit(OpCodes.Ldstr, sentinel);
        code.Emit(OpCodes.Newobj, typeof(ApplicationException).GetConstructor(new[] { typeof(string) })!);
        code.Emit(OpCodes.Throw);
    }
}
