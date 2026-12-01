#:package System.Reflection.MetadataLoadContext@10.0.14
using System.Reflection;
using System.Text;

if (args.Length != 2)
{
    Console.Error.WriteLine("usage: package_symbol_index.cs <manifest.json> <output-dir>");
    return 2;
}

var manifestLines = File.ReadAllLines(args[0]);
var resolverPaths = manifestLines.Where(l => l.StartsWith("resolver\t")).Select(l => l.Split('\t')[1]).ToList();
var packages = manifestLines.Where(l => l.StartsWith("package\t")).Select(l => l.Split('\t')).Select(p => new Entry { Library = p[1], Package = p[2], Assembly = p[3] }).ToList();
Directory.CreateDirectory(args[1]);

var tpa = ((string?)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES") ?? "")
    .Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries);
var tpaNames = tpa.Select(Path.GetFileNameWithoutExtension).ToHashSet(StringComparer.OrdinalIgnoreCase);
var extra = resolverPaths
    .Where(p => !tpaNames.Contains(Path.GetFileNameWithoutExtension(p)))
    .Where(p => !Path.GetFileNameWithoutExtension(p).Equals("mscorlib", StringComparison.OrdinalIgnoreCase))
    .Where(p => !Path.GetFileNameWithoutExtension(p).Equals("netstandard", StringComparison.OrdinalIgnoreCase))
    .GroupBy(p => Path.GetFileNameWithoutExtension(p), StringComparer.OrdinalIgnoreCase)
    .Select(g => g.First());
var resolver = new PathAssemblyResolver(extra.Concat(tpa));

long totalLines = 0, totalBytes = 0;
foreach (var entry in packages)
{
    using var mlc = new MetadataLoadContext(resolver);
    Assembly asm;
    try { asm = mlc.LoadFromAssemblyPath(entry.Assembly); }
    catch (Exception ex) { Console.Error.WriteLine($"SKIP {entry.Package}: {ex.Message}"); continue; }
    var lines = new List<string>();
    foreach (var type in asm.GetTypes().Where(IsPublicType).OrderBy(TypeKey, StringComparer.Ordinal))
        EmitType(type, entry.Package, lines);
    var text = string.Join('\n', lines) + (lines.Count > 0 ? "\n" : "");
    var file = Path.Combine(args[1], entry.Library + ".symbols.txt");
    File.WriteAllText(file, text, new UTF8Encoding(false));
    var bytes = new FileInfo(file).Length;
    totalLines += lines.Count; totalBytes += bytes;
    Console.WriteLine($"{entry.Library}: {lines.Count} lines, {bytes} bytes");
}
Console.WriteLine($"TOTAL: {totalLines} lines, {totalBytes} bytes");
return 0;

static bool IsPublicType(Type t) =>
    (t.IsPublic || t.IsNestedPublic) && t.FullName is not null
    && !t.Name.Contains("<Module>") && !t.Name.Contains("PrivateImplementationDetails");

static string TypeKey(Type t) => t.FullName ?? t.Name;

static string Normalize(string s)
{
    var sb = new StringBuilder();
    for (var i = 0; i < s.Length; i++)
    {
        if (s[i] == '`' && i + 1 < s.Length && char.IsDigit(s[i + 1]))
        {
            var j = i + 1;
            while (j < s.Length && char.IsDigit(s[j])) j++;
            sb.Append('<').Append(s[(i + 1)..j]).Append('>');
            i = j - 1;
        }
        else sb.Append(s[i]);
    }
    return sb.ToString().Replace('+', '.');
}

static string ShortType(Type t)
{
    var full = Normalize(t.FullName ?? t.Name);
    var ns = t.Namespace ?? "";
    if (ns.Length > 0 && full.StartsWith(ns + ".", StringComparison.Ordinal))
        full = full[(ns.Length + 1)..];
    return full;
}

static string TypeName(Type t)
{
    if (t.IsByRef) return TypeName(t.GetElementType()!) + "&";
    if (t.IsPointer) return TypeName(t.GetElementType()!) + "*";
    if (t.IsArray) return TypeName(t.GetElementType()!) + "[" + new string(',', t.GetArrayRank() - 1) + "]";
    if (t.IsGenericParameter) return t.Name;
    var name = ShortType(t.IsGenericType ? t.GetGenericTypeDefinition() : t);
    if (t.IsGenericType)
    {
        var tick = name.IndexOf('<');
        if (tick >= 0) name = name[..tick];
        name += "<" + string.Join(", ", t.GetGenericArguments().Select(TypeName)) + ">";
    }
    return name;
}

static string Modifiers(MethodBase m)
{
    var parts = new List<string> { "public" };
    if (m.IsStatic) parts.Add("static");
    if (m.IsAbstract) parts.Add("abstract");
    else if (m.IsVirtual && !m.IsFinal) parts.Add("virtual");
    if (m.IsFinal && m.IsVirtual) parts.Add("sealed");
    return string.Join(' ', parts);
}

static string Params(MethodBase m) => string.Join(", ", m.GetParameters().Select(p =>
    (p.IsOut ? "out " : p.ParameterType.IsByRef ? (p.IsIn ? "in " : "ref ") : "") + TypeName(p.ParameterType.IsByRef ? p.ParameterType.GetElementType()! : p.ParameterType) + " " + p.Name));

static void EmitType(Type t, string package, List<string> lines)
{
    var ns = t.Namespace ?? "";
    var kind = t.IsEnum ? "enum" : t.IsInterface ? "interface" : t.IsValueType ? "struct" : typeof(Delegate).IsAssignableFrom(t) ? "delegate" : "class";
    var typeName = ShortType(t);
    lines.Add($"{ns}|{kind}|-|{typeName}|public|{package}");
    const BindingFlags flags = BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
    if (t.IsEnum)
    {
        foreach (var f in t.GetFields(BindingFlags.Public | BindingFlags.Static).OrderBy(f => f.Name, StringComparer.Ordinal))
            lines.Add($"{ns}|enum-member|{ShortType(t)}|{ShortType(t)} {f.Name} = {f.GetRawConstantValue()}|public|{package}");
        return;
    }
    foreach (var c in t.GetConstructors(flags).OrderBy(c => c.ToString(), StringComparer.Ordinal))
        lines.Add($"{ns}|constructor|{ShortType(t)}|{ShortType(t)}({Params(c)})|{Modifiers(c)}|{package}");
    foreach (var m in t.GetMethods(flags).Where(m => !m.IsSpecialName).OrderBy(m => m.Name, StringComparer.Ordinal).ThenBy(m => m.ToString(), StringComparer.Ordinal))
    {
        var generic = m.IsGenericMethod ? "<" + string.Join(", ", m.GetGenericArguments().Select(a => a.Name)) + ">" : "";
        lines.Add($"{ns}|method|{ShortType(t)}|{TypeName(m.ReturnType)} {m.Name}{generic}({Params(m)})|{Modifiers(m)}|{package}");
    }
    foreach (var p in t.GetProperties(flags).OrderBy(p => p.Name, StringComparer.Ordinal).ThenBy(p => p.ToString(), StringComparer.Ordinal))
    {
        var index = p.GetIndexParameters();
        var suffix = index.Length == 0 ? "" : "[" + string.Join(", ", index.Select(i => TypeName(i.ParameterType) + " " + i.Name)) + "]";
        lines.Add($"{ns}|property|{ShortType(t)}|{TypeName(p.PropertyType)} {p.Name}{suffix}|public|{package}");
    }
    foreach (var f in t.GetFields(flags).Where(f => !f.IsSpecialName).OrderBy(f => f.Name, StringComparer.Ordinal))
        lines.Add($"{ns}|field|{ShortType(t)}|{TypeName(f.FieldType)} {f.Name}|public{(f.IsLiteral ? " const" : f.IsInitOnly ? " readonly" : f.IsStatic ? " static" : "")}|{package}");
    foreach (var e in t.GetEvents(flags).OrderBy(e => e.Name, StringComparer.Ordinal))
        lines.Add($"{ns}|event|{ShortType(t)}|{TypeName(e.EventHandlerType!)} {e.Name}|public|{package}");
}

sealed class Entry { public string Library { get; set; } = ""; public string Package { get; set; } = ""; public string Assembly { get; set; } = ""; }
