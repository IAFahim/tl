using Microsoft.CodeAnalysis; using Microsoft.CodeAnalysis.CSharp; using Microsoft.CodeAnalysis.CSharp.Syntax;
var lines = new SortedSet<string>(StringComparer.Ordinal);
bool Vis(MemberDeclarationSyntax m) { if (m.Parent is InterfaceDeclarationSyntax) return true; var k = m.Modifiers; return k.Any(SyntaxKind.PublicKeyword) || k.Any(SyntaxKind.ProtectedKeyword) && !k.Any(SyntaxKind.PrivateKeyword); }
foreach (var root in args) foreach (var f in Directory.GetFiles(root, "*.cs", SearchOption.AllDirectories).Where(f => !f.Contains("/Tests/") && !f.Contains("~/")))
{
    var tree = CSharpSyntaxTree.ParseText(File.ReadAllText(f), new CSharpParseOptions(LanguageVersion.Preview, preprocessorSymbols: ["UNITY_5_3_OR_NEWER", "UNITY_EDITOR", "ENABLE_UNITY_COLLECTIONS_CHECKS"]));
    void Walk(SyntaxNode n, string at)
    {
        foreach (var c in n.ChildNodes())
        {
            if (c is BaseNamespaceDeclarationSyntax ns) { Walk(ns, ns.Name.ToString()); continue; }
            if (c is not MemberDeclarationSyntax m || !Vis(m)) continue;
            string attrs = string.Join("", m.AttributeLists.Select(a => a.ToString())); var hide = attrs.Contains("EditorBrowsable") ? " [hidden]" : "";
            var lay = attrs.Contains("StructLayout") || attrs.Contains("InternalBufferCapacity") ? " " + attrs.Replace("\n", " ") : "";
            if (m is TypeDeclarationSyntax t)
            {
                var name = at + "." + t.Identifier + (t.TypeParameterList?.ToString() ?? "");
                lines.Add($"{name} :: {t.Modifiers} {t.Keyword} {t.BaseList}{lay}{hide}");
                if (t.ParameterList != null) lines.Add($"{name} :: ctor{t.ParameterList}");
                if (t is StructDeclarationSyntax s) lines.Add($"{name} :: ALLFIELDS " + string.Join("; ", s.Members.OfType<FieldDeclarationSyntax>().Where(x => !x.Modifiers.Any(SyntaxKind.StaticKeyword) && !x.Modifiers.Any(SyntaxKind.ConstKeyword)).Select(x => x.Declaration.ToString())));
                Walk(t, name);
            }
            else if (m is EnumDeclarationSyntax e) lines.Add($"{at}.{e.Identifier} :: enum {e.BaseList} " + string.Join(",", e.Members.Select(x => x.ToString())));
            else if (m is FieldDeclarationSyntax fd) lines.Add($"{at} :: field {fd.Modifiers} {(fd.Modifiers.Any(SyntaxKind.ConstKeyword) ? fd.Declaration.ToString() : fd.Declaration.Type + " " + string.Join(",", fd.Declaration.Variables.Select(v => v.Identifier)))}{hide}");
            else if (m is MethodDeclarationSyntax md) lines.Add($"{at} :: method {md.Modifiers} {md.ReturnType} {md.Identifier}{md.TypeParameterList}{md.ParameterList.NormalizeWhitespace()}{hide}");
            else if (m is PropertyDeclarationSyntax pd) lines.Add($"{at} :: property {pd.Modifiers} {pd.Type} {pd.Identifier}{hide}");
            else if (m is ConstructorDeclarationSyntax cd) lines.Add($"{at} :: ctor {cd.Modifiers} {cd.ParameterList.NormalizeWhitespace()}{hide}");
            else lines.Add($"{at} :: {m.Kind()} {m.ToString().Split('{')[0].Split('\n')[0].Trim()}{hide}");
        }
    }
    Walk(tree.GetRoot(), "");
}
foreach (var l in lines) Console.WriteLine(l.Replace("\r", " ").Replace("\n", " "));
