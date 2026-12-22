using System.Reflection;
using System.Text;
var dll = Path.GetFullPath(args[0]);
var dirs = new List<string>(Directory.GetFiles(Path.GetDirectoryName(typeof(object).Assembly.Location)!, "*.dll"));
var names = dirs.Select(Path.GetFileName).ToHashSet();
foreach (var d in args.Skip(1)) foreach (var f in Directory.GetFiles(d, "*.dll", SearchOption.AllDirectories)) if (names.Add(Path.GetFileName(f))) dirs.Add(f);
dirs.RemoveAll(p => Path.GetFileName(p) == Path.GetFileName(dll)); dirs.Add(dll);
using var ctx = new MetadataLoadContext(new PathAssemblyResolver(dirs));
var asm = ctx.LoadFromAssemblyPath(dll);
const BindingFlags All = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
string Hidden(MemberInfo m) => m.GetCustomAttributesData().Any(a => a.AttributeType.Name == "EditorBrowsableAttribute" && Convert.ToInt32(a.ConstructorArguments[0].Value) == 1) ? " [hidden]" : "";
string N(Type t)
{
    if (t.IsByRef) return N(t.GetElementType()) + "&";
    if (t.IsPointer) return N(t.GetElementType()) + "*";
    if (t.IsArray) return N(t.GetElementType()) + "[" + new string(',', t.GetArrayRank() - 1) + "]";
    if (t.IsFunctionPointer) return "delegate*<" + string.Join(",", t.GetFunctionPointerParameterTypes().Select(N).Append(N(t.GetFunctionPointerReturnType()))) + ">";
    if (t.IsGenericParameter) return t.Name;
    var n = (t.Namespace is null or "System" ? "" : t.Namespace + ".") + (t.DeclaringType != null && !t.IsGenericParameter ? N(t.DeclaringType).Split('.')[^1] + "." : "") + t.Name;
    return t.IsGenericType ? n + "<" + string.Join(",", t.GetGenericArguments().Select(N)) + ">" : n;
}
bool Vis(Type t) => t.IsPublic || (t.IsNestedPublic || t.IsNestedFamily || t.IsNestedFamORAssem) && Vis(t.DeclaringType);
string Acc(MethodBase m) => m.IsPublic ? "public" : m.IsFamily ? "protected" : m.IsFamilyOrAssembly ? "protected internal" : null;
string Ps(MethodBase m) => string.Join(", ", m.GetParameters().Select(p => (p.IsOut ? "out " : p.GetRequiredCustomModifiers().Any(x => x.Name == "InAttribute") || p.IsIn && p.ParameterType.IsByRef ? "in " : p.ParameterType.IsByRef ? "ref " : "") + N(p.ParameterType) + " " + p.Name + (p.HasDefaultValue ? "=" + (p.RawDefaultValue ?? "null") : "")));
var lines = new List<string>();
foreach (var t in asm.GetTypes().Where(Vis))
{
    var kind = t.IsEnum ? "enum" : t.IsValueType ? "struct" : t.IsInterface ? "interface" : "class";
    var layout = t.StructLayoutAttribute;
    var tn = N(t);
    lines.Add($"{tn} :: {kind}{(t.IsAbstract && t.IsSealed ? " static" : t.IsSealed && kind == "class" ? " sealed" : "")}{(t.IsByRefLike ? " ref" : "")} : {(t.BaseType == null ? "" : N(t.BaseType))} {string.Join(",", t.GetInterfaces().Select(N).Order())} layout={layout?.Value} size={layout?.Size} pack={layout?.Pack}{Hidden(t)}");
    foreach (var f in t.GetFields(All).Where(f => f.IsPublic || f.IsFamily || f.IsFamilyOrAssembly))
        lines.Add($"{tn} :: field {(f.IsStatic ? "static " : "")}{(f.IsInitOnly ? "readonly " : "")}{N(f.FieldType)} {f.Name}{(f.IsLiteral ? " = " + f.GetRawConstantValue() : "")}{Hidden(f)}");
    foreach (var m in t.GetMethods(All).Where(m => Acc(m) != null))
        lines.Add($"{tn} :: {Acc(m)} method {(m.IsStatic ? "static " : "")}{(m.IsVirtual && !m.IsFinal ? "virtual " : "")}{N(m.ReturnType)} {m.Name}{(m.IsGenericMethod ? "<" + string.Join(",", m.GetGenericArguments().Select(g => g.Name + ":" + string.Join("&", g.GetGenericParameterConstraints().Select(N)) + g.GenericParameterAttributes)) + ">" : "")}({Ps(m)}){(Hidden(m) != "" ? " [hidden]" : m.IsSpecialName && t.GetProperties(All).FirstOrDefault(p => p.GetMethod?.Name == m.Name || p.SetMethod?.Name == m.Name) is { } q ? Hidden(q) : "")}");
    foreach (var c in t.GetConstructors(All).Where(c => Acc(c) != null))
        lines.Add($"{tn} :: {Acc(c)} ctor({Ps(c)}){Hidden(c)}");
}
var hideTypes = asm.GetTypes().Where(Vis).Where(t => Hidden(t) != "").Select(N).ToHashSet();
foreach (var l in lines.Order(StringComparer.Ordinal)) Console.WriteLine(hideTypes.Contains(l.Split(" :: ")[0]) && !l.EndsWith("[hidden]") ? l + " [in hidden type]" : l);
