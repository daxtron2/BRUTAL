using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Text.RegularExpressions;

if (args.Length is < 1 or > 2 || (args.Length == 2 && args[1] != "--include-compiler"))
{
    Console.Error.WriteLine("usage: dotnet run docs/tools/list_public_types.cs -- <assembly.dll> [--include-compiler]");
    return 2;
}
var includeCompiler = args.Length == 2;

using var stream = File.OpenRead(args[0]);
using var pe = new PEReader(stream);
var md = pe.GetMetadataReader();

foreach (var handle in md.TypeDefinitions)
{
    var type = md.GetTypeDefinition(handle);
    var visibility = type.Attributes & TypeAttributes.VisibilityMask;
    if (visibility != TypeAttributes.Public && visibility != TypeAttributes.NestedPublic)
        continue;

    var name = md.GetString(type.Name);
    if (!includeCompiler && (name.Contains("<G>$") || name.Contains("<M>$") || name.Contains("PrivateImplementationDetails") || name == "<Module>"))
        continue;

    var ns = md.GetString(type.Namespace);
    var declaring = type.GetDeclaringType();
    var chainPublic = true;
    while (!declaring.IsNil)
    {
        var parent = md.GetTypeDefinition(declaring);
        var parentVisibility = parent.Attributes & TypeAttributes.VisibilityMask;
        if (parentVisibility != TypeAttributes.Public && parentVisibility != TypeAttributes.NestedPublic)
        {
            chainPublic = false;
            break;
        }
        name = md.GetString(parent.Name) + "." + name;
        var parentNs = md.GetString(parent.Namespace);
        if (!string.IsNullOrEmpty(parentNs))
            ns = parentNs;
        declaring = parent.GetDeclaringType();
    }
    if (!chainPublic)
        continue;

    var normalized = Regex.Replace(name, @"`(\d+)", "<$1>");
    var kind = TypeKind(md, type);
    var compilerGenerated = HasCompilerGenerated(md, type);
    Console.WriteLine($"{ns}\t{normalized}\t{kind}\t{(compilerGenerated ? "1" : "0")}");
}
return 0;

static bool HasCompilerGenerated(MetadataReader md, TypeDefinition type)
{
    foreach (var handle in type.GetCustomAttributes())
    {
        var attribute = md.GetCustomAttribute(handle);
        if (attribute.Constructor.Kind != HandleKind.MemberReference) continue;
        var member = md.GetMemberReference((MemberReferenceHandle)attribute.Constructor);
        if (member.Parent.Kind != HandleKind.TypeReference) continue;
        var constructorType = md.GetTypeReference((TypeReferenceHandle)member.Parent);
        if (md.GetString(constructorType.Name) == "CompilerGeneratedAttribute") return true;
    }
    return false;
}

static string TypeKind(MetadataReader md, TypeDefinition type)
{
    if ((type.Attributes & TypeAttributes.Interface) != 0) return "interface";
    if (type.BaseType.IsNil) return "class";
    var baseName = "";
    if (type.BaseType.Kind == HandleKind.TypeReference)
        baseName = md.GetString(md.GetTypeReference((TypeReferenceHandle)type.BaseType).Name);
    else if (type.BaseType.Kind == HandleKind.TypeDefinition)
        baseName = md.GetString(md.GetTypeDefinition((TypeDefinitionHandle)type.BaseType).Name);
    return baseName switch
    {
        "Enum" => "enum",
        "ValueType" => "struct",
        "MulticastDelegate" => "delegate",
        _ => "class",
    };
}
