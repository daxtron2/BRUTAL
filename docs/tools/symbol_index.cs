#!/usr/bin/env dotnet
#:package Microsoft.CodeAnalysis.CSharp@5.9.0
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

var library = args.Length > 0 ? args[0] : throw new ArgumentException("library");
var limit = 0;
var pathContains = "";
var symbols = new List<string>();
var kinds = new List<string>();
var defines = new List<string>();
for (var i = 1; i < args.Length; i++)
{
    if (args[i] == "--limit" && i + 1 < args.Length) limit = int.Parse(args[++i]);
    else if (args[i] == "--path-contains" && i + 1 < args.Length) pathContains = args[++i];
    else if (args[i] == "--symbol" && i + 1 < args.Length) symbols.Add(args[++i]);
    else if (args[i] == "--kind" && i + 1 < args.Length) kinds.Add(args[++i]);
    else if (args[i] == "--define" && i + 1 < args.Length) defines.Add(args[++i]);
}
var rootDir = Path.GetFullPath(library);
var rows = new List<string>();
var typeKinds = new HashSet<string>(StringComparer.Ordinal)
{
    "class", "struct", "interface", "enum", "record", "record-struct", "delegate",
};
foreach (var file in Directory.EnumerateFiles(rootDir, "*.cs", SearchOption.AllDirectories).OrderBy(x => x))
{
    var rel = Path.GetRelativePath(Directory.GetCurrentDirectory(), file).Replace('\\', '/');
    if (pathContains.Length > 0 && !rel.Contains(pathContains, StringComparison.Ordinal)) continue;
    var tree = CSharpSyntaxTree.ParseText(
        File.ReadAllText(file),
        new CSharpParseOptions(LanguageVersion.Preview, preprocessorSymbols: defines),
        path: file
    );
    var root = tree.GetRoot();
    foreach (var node in root.DescendantNodes())
    {
        if (node is BaseTypeDeclarationSyntax || node is DelegateDeclarationSyntax)
        {
            var type = node as TypeDeclarationSyntax;
            var name = node switch
            {
                TypeDeclarationSyntax t => t.Identifier.ValueText,
                DelegateDeclarationSyntax d => d.Identifier.ValueText,
                BaseTypeDeclarationSyntax b => b.Identifier.ValueText,
                _ => ""
            };
            var arity = type?.TypeParameterList?.Parameters.Count ?? 0;
            var kind = node switch
            {
                ClassDeclarationSyntax => "class",
                StructDeclarationSyntax => "struct",
                InterfaceDeclarationSyntax => "interface",
                EnumDeclarationSyntax => "enum",
                RecordDeclarationSyntax r when r.ClassOrStructKeyword.IsKind(SyntaxKind.StructKeyword) => "record-struct",
                RecordDeclarationSyntax => "record",
                DelegateDeclarationSyntax => "delegate",
                _ => ""
            };
            if (kind.Length == 0) continue;
            var mods = Mods(node);
            if (!IsPublic(node, mods) || !DeclaringPublic(node)) continue;
            var declaring = Declaring(node, node);
            var typeName = arity == 0 ? name : $"{name}<{arity}>";
            rows.Add(Line(node, kind, declaring, typeName, mods, rel));
            if (type?.ParameterList is { } primary)
            {
                var fullName = declaring == "-" ? typeName : $"{declaring}.{typeName}";
                var primaryParams = string.Join(", ", primary.Parameters.Select(Param));
                rows.Add(Line(node, "constructor", fullName, $"{fullName}({primaryParams})", mods, rel));
            }
        }
        else if (node is MethodDeclarationSyntax m)
        {
            var declaring = Declaring(node, null);
            if (declaring == "-" || !DeclaringPublic(node) || (!VisibleMember(node, Mods(node)) && m.ExplicitInterfaceSpecifier is null)) continue;
            var explicitName = m.ExplicitInterfaceSpecifier is null
                ? m.Identifier.ValueText
                : $"{m.ExplicitInterfaceSpecifier.Name}.{m.Identifier.ValueText}";
            var pars = string.Join(", ", m.ParameterList.Parameters.Select(Param));
            var receiver = m.Ancestors().OfType<ExtensionBlockDeclarationSyntax>().FirstOrDefault()
                ?.ParameterList.Parameters.FirstOrDefault();
            var isStatic = Mods(node).Split(' ', StringSplitOptions.RemoveEmptyEntries).Contains("static");
            if (receiver is not null && !isStatic)
                pars = pars.Length == 0 ? Param(receiver) : $"{Param(receiver)}, {pars}";
            rows.Add(Line(node, "method", declaring, $"{m.ReturnType} {explicitName}({pars})", Mods(node), rel));
        }
        else if (node is IndexerDeclarationSyntax ix)
        {
            var declaring = Declaring(node, null);
            if (declaring == "-" || !DeclaringPublic(node) || !VisibleMember(node, Mods(node))) continue;
            var pars = string.Join(", ", ix.ParameterList.Parameters.Select(Param));
            rows.Add(Line(node, "indexer", declaring, $"{ix.Type} this[{pars}]", Mods(node), rel));
        }
        else if (node is OperatorDeclarationSyntax op)
        {
            var declaring = Declaring(node, null);
            if (declaring == "-" || !DeclaringPublic(node) || !VisibleMember(node, Mods(node))) continue;
            var pars = string.Join(", ", op.ParameterList.Parameters.Select(Param));
            rows.Add(Line(node, "operator", declaring, $"{op.ReturnType} operator {op.OperatorToken.ValueText}({pars})", Mods(node), rel));
        }
        else if (node is ConversionOperatorDeclarationSyntax cv)
        {
            var declaring = Declaring(node, null);
            if (declaring == "-" || !DeclaringPublic(node) || !VisibleMember(node, Mods(node))) continue;
            var pars = string.Join(", ", cv.ParameterList.Parameters.Select(Param));
            rows.Add(Line(node, "operator", declaring, $"{cv.ImplicitOrExplicitKeyword.ValueText} operator {cv.Type}({pars})", Mods(node), rel));
        }
        else if (node is DestructorDeclarationSyntax d)
        {
            var declaring = Declaring(node, null);
            if (declaring == "-" || !DeclaringPublic(node)) continue;
            rows.Add(Line(node, "destructor", declaring, $"void ~{d.Identifier.ValueText}()", "public", rel));
        }
        else if (node is EventDeclarationSyntax ev)
        {
            var declaring = Declaring(node, null);
            if (declaring == "-" || !DeclaringPublic(node) || !VisibleMember(node, Mods(node))) continue;
            var explicitName = ev.ExplicitInterfaceSpecifier is null
                ? ev.Identifier.ValueText
                : $"{ev.ExplicitInterfaceSpecifier.Name}.{ev.Identifier.ValueText}";
            rows.Add(Line(node, "event", declaring, $"{ev.Type} {explicitName}", Mods(node), rel));
        }
        else if (node is ConstructorDeclarationSyntax c)
        {
            var declaring = Declaring(node, null);
            if (declaring == "-" || !DeclaringPublic(node) || !IsPublic(node, Mods(node))) continue;
            var pars = string.Join(", ", c.ParameterList.Parameters.Select(Param));
            rows.Add(Line(node, "constructor", declaring, $"{declaring}({pars})", Mods(node), rel));
        }
        else if (node is PropertyDeclarationSyntax p)
        {
            var declaring = Declaring(node, null);
            if (declaring == "-" || !DeclaringPublic(node) || (!VisibleMember(node, Mods(node)) && p.ExplicitInterfaceSpecifier is null)) continue;
            var accessors = (p.AccessorList is null ? "" : " { " + string.Join(" ", p.AccessorList.Accessors.Select(a => a.Keyword.ValueText + ";")) + " }");
            var propertyName = p.ExplicitInterfaceSpecifier is null
                ? p.Identifier.ValueText
                : $"{p.ExplicitInterfaceSpecifier.Name}.{p.Identifier.ValueText}";
            var propertyKind = p.Ancestors().OfType<ExtensionBlockDeclarationSyntax>().Any()
                ? "extension-property" : "property";
            rows.Add(Line(node, propertyKind, declaring, $"{p.Type} {propertyName}{accessors}", Mods(node), rel));
        }
        else if (node is FieldDeclarationSyntax f)
        {
            var declaring = Declaring(node, null);
            if (declaring == "-" || !DeclaringPublic(node) || !VisibleMember(node, Mods(node))) continue;
            foreach (var v in f.Declaration.Variables)
                rows.Add(Line(node, "field", declaring, $"{f.Declaration.Type} {v.Identifier.ValueText}", Mods(node), rel));
        }
        else if (node is EventFieldDeclarationSyntax e)
        {
            var declaring = Declaring(node, null);
            if (declaring == "-" || !DeclaringPublic(node) || !VisibleMember(node, Mods(node))) continue;
            foreach (var v in e.Declaration.Variables)
                rows.Add(Line(node, "event", declaring, $"{e.Declaration.Type} {v.Identifier.ValueText}", Mods(node), rel));
        }
        else if (node is EnumMemberDeclarationSyntax em)
        {
            var declaring = Declaring(node, null);
            if (declaring == "-" || !DeclaringPublic(node)) continue;
            var value = em.EqualsValue is null ? "" : " = " + em.EqualsValue.Value;
            rows.Add(Line(node, "enum-member", declaring, $"{declaring} {em.Identifier.ValueText}{value}", "public", rel));
        }
    }
}
var filtered = symbols.Count == 0 ? rows : rows.Where(r => symbols.Any(s => SymbolName(r) == s)).ToList();
if (kinds.Count > 0) filtered = filtered.Where(r => kinds.Contains(r.Split('|')[1])).ToList();
var seenTypes = new HashSet<string>(StringComparer.Ordinal);
var deduped = filtered.Distinct().Where(row =>
{
    var parts = row.Split('|');
    if (parts.Length != 6 || !typeKinds.Contains(parts[1])) return true;
    return seenTypes.Add(string.Join("|", parts.Take(5)));
});
var ordered = deduped.OrderBy(x => x, StringComparer.Ordinal).ToList();
if (limit > 0) ordered = ordered.Take(limit).ToList();
Console.WriteLine(string.Join(Environment.NewLine, ordered));

static string Mods(Microsoft.CodeAnalysis.SyntaxNode node) => node switch
{
    MemberDeclarationSyntax m => string.Join(" ", m.Modifiers.Select(x => x.ValueText)),
    _ => ""
};

static bool IsPublic(Microsoft.CodeAnalysis.SyntaxNode node, string mods) => mods.Split(' ', StringSplitOptions.RemoveEmptyEntries).Contains("public");

static bool InInterface(Microsoft.CodeAnalysis.SyntaxNode node) =>
    node.Ancestors().OfType<InterfaceDeclarationSyntax>().Any();

static bool VisibleMember(Microsoft.CodeAnalysis.SyntaxNode node, string mods)
{
    if (IsPublic(node, mods)) return true;
    if (!InInterface(node)) return false;
    var words = mods.Split(' ', StringSplitOptions.RemoveEmptyEntries);
    return !words.Any(x => x is "private" or "protected" or "internal");
}

static bool DeclaringPublic(Microsoft.CodeAnalysis.SyntaxNode node) =>
    node.Ancestors().OfType<BaseTypeDeclarationSyntax>()
        .Where(t => t is not ExtensionBlockDeclarationSyntax)
        .All(t => t.Modifiers.Any(m => m.IsKind(SyntaxKind.PublicKeyword)));

static string Declaring(Microsoft.CodeAnalysis.SyntaxNode node, Microsoft.CodeAnalysis.SyntaxNode? self)
{
    var types = node.Ancestors().OfType<BaseTypeDeclarationSyntax>()
        .Where(t => t is not ExtensionBlockDeclarationSyntax)
        .Reverse().ToList();
    if (types.Count == 0) return "-";
    return string.Join(".", types.Select(t =>
    {
        var arity = (t as TypeDeclarationSyntax)?.TypeParameterList?.Parameters.Count ?? 0;
        return t.Identifier.ValueText + (arity == 0 ? "" : "<" + arity + ">");
    }));
}

static string Param(ParameterSyntax p) => $"{string.Join(" ", p.Modifiers.Select(m => m.ValueText))} {p.Type} {p.Identifier.ValueText}".Trim();

static string SymbolName(string row)
{
    var p = row.Split('|');
    if (p.Length < 4) return "";
    var kind = p[1];
    var sig = p[3];
    if (kind is "class" or "struct" or "interface" or "enum" or "record" or "record-struct" or "delegate") return sig.Split('<')[0];
    if (kind is "method" or "constructor") return sig.Split('(')[0].Split(' ')[^1].Split('.').Last();
    if (kind == "enum-member") return sig.Split(' ').Length > 1 ? sig.Split(' ')[1] : "";
    return sig.Split('{')[0].Trim().Split(' ')[^1];
}

static string Line(Microsoft.CodeAnalysis.SyntaxNode node, string kind, string declaring, string signature, string mods, string path)
{
    var ns = node.Ancestors().OfType<BaseNamespaceDeclarationSyntax>().LastOrDefault()?.Name.ToString() ?? "";
    return $"{ns}|{kind}|{declaring}|{Flat(signature)}|{Flat(mods)}|{path}";
}

static string Flat(string text) =>
    string.Join(" ", text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

