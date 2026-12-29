using System;
using NUnit.Framework;
using Tl.Unity.Editor;
using UnityEditor;

namespace Tl.Unity.Tracks.Tests
{
    public class TlClipSourceTests
    {
        static string DeclarationOf(Type type)
        {
            var source = TlClipSource.Of(null, type);
            Assert.IsNotNull(source.Script, type.FullName);
            return AssetDatabase.GetAssetPath(source.Script) + ": " + source.Script.text.Split('\n')[source.Line - 1].Trim();
        }

        [Test]
        public void AClipLeadsToTheFileAndLineThatDeclareIt()
        {
            Assert.AreEqual("Packages/com.tl.unity/Tl.Unity.Tracks/TlLift.cs: public struct Lift : IBlend<Lift>", DeclarationOf(typeof(Lift)));
        }

        [Test]
        public void ClipsWithOneNameInTwoNamespacesAndNestedClipsKeepTheirOwnLines()
        {
            const string here = "Packages/com.tl.unity/Tl.Unity.Tracks.Tests/TlClipSourceTests.cs: ";
            Assert.AreEqual(here + "public struct Twin { public int First; }", DeclarationOf(typeof(SourceFirst.Twin)));
            Assert.AreEqual(here + "public struct Twin { public int Second; }", DeclarationOf(typeof(SourceSecond.Twin)));
            Assert.AreEqual(here + "public struct Twin { public int Nested; }", DeclarationOf(typeof(SourceSecond.Holder.Twin)));
        }

        [Test]
        public void CommentsStringsAndConstraintsAreNotTakenForDeclarations()
        {
            const string text = "// struct Twin {\n/* struct Twin\n{ */\nnamespace SourceFirst\n{\n    class Other<T> where T : struct\n    {\n        const string Trap = \"struct Twin {\";\n        const char Open = '{';\n    }\n    public struct Twin\n    {\n    }\n}\n";
            Assert.AreEqual(11, TlClipSource.LineOf(text, typeof(SourceFirst.Twin)));
            Assert.AreEqual(0, TlClipSource.LineOf(text, typeof(SourceSecond.Twin)));
            Assert.AreEqual(2, TlClipSource.LineOf("namespace SourceSecond;\nstruct Twin { }", typeof(SourceSecond.Twin)));
        }

        [Test]
        public void ATypeWithoutSourceHasNoScriptAndNoLine()
        {
            var source = TlClipSource.Of(null, typeof(Guid));
            Assert.IsNull(source.Script);
            Assert.AreEqual(0, source.Line);
        }

        [Test]
        public void TheSourceIsLookedUpOncePerClipType()
        {
            var source = TlClipSource.Of(null, typeof(Lift));
            Assert.AreSame(source, TlClipSource.Of(source, typeof(Lift)));
            Assert.AreNotSame(source, TlClipSource.Of(source, typeof(Visible)));
            Assert.IsNull(TlClipSource.Of(source, null));
        }
    }
}

namespace SourceFirst
{
    public struct Twin { public int First; }
}

namespace SourceSecond
{
    public struct Twin { public int Second; }

    public static class Holder
    {
        public struct Twin { public int Nested; }
    }
}
