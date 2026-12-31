using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Tl.Gen.CSharp;

var source = File.ReadAllText(args[0]).Replace("\r", "");
source = Regex.Replace(source, @"\[TimelineSystemMember\([^\n]*\)\]\n", "");
source = Regex.Replace(source, @"\[TimelineSystem\]\npublic ref partial struct \w+\n\{\n(?:[^}\n]*\n)*\}\n", "");
foreach (var name in args.Skip(3)) source = Regex.Replace(source, @"^public struct " + name + @"\b(?! *:)", "[TlState]\npublic partial struct " + name, RegexOptions.Multiline);
if (source.Contains("ref partial")) throw new InvalidOperationException("A declared system is left in the game; both hosts must generate their own.");
foreach (var folder in args.Skip(1).Take(2))
{
    Directory.CreateDirectory(folder);
    File.WriteAllText(Path.Combine(folder, "PackGame.cs"), source);
}
var parse = new CSharpParseOptions(LanguageVersion.Latest, preprocessorSymbols: ["NET", "NET8_0_OR_GREATER", "NET10_0_OR_GREATER"]);
var references = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator).Append(typeof(Tl.KindStore).Assembly.Location).Distinct().Select(static path => MetadataReference.CreateFromFile(path));
var compilation = CSharpCompilation.Create("CrossPlain", [CSharpSyntaxTree.ParseText(source, parse, "PackGame.cs")], references, new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, allowUnsafe: true));
foreach (var artifact in SystemGeneration.Emit(compilation, "CrossPlain").Artifacts)
    File.WriteAllText(Path.Combine(args[1], artifact.RelativePath.Replace('/', '_')), artifact.Content);
