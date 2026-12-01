using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;

if (args.Length != 1) { Console.Error.WriteLine("usage: list_public_members.cs <assembly.dll>"); return 2; }
using var stream = File.OpenRead(args[0]);
using var pe = new PEReader(stream);
var md = pe.GetMetadataReader();

foreach (var th in md.TypeDefinitions)
{
    var type = md.GetTypeDefinition(th);
    var vis = type.Attributes & TypeAttributes.VisibilityMask;
    if (vis != TypeAttributes.Public && vis != TypeAttributes.NestedPublic) continue;
    var ns = md.GetString(type.Namespace);
    var name = md.GetString(type.Name);
    var declaring = type.GetDeclaringType();
    var publicChain = true;
    while (!declaring.IsNil)
    {
        var parent = md.GetTypeDefinition(declaring);
        var pv = parent.Attributes & TypeAttributes.VisibilityMask;
        if (pv != TypeAttributes.Public && pv != TypeAttributes.NestedPublic) { publicChain = false; break; }
        name = md.GetString(parent.Name) + "." + name;
        var pns = md.GetString(parent.Namespace);
        if (!string.IsNullOrEmpty(pns)) ns = pns;
        declaring = parent.GetDeclaringType();
    }
    if (!publicChain) continue;
    var full = System.Text.RegularExpressions.Regex.Replace(ns + "." + name, @"`(\d+)", "<$1>");
    var isEnum = false;
    var isDelegate = false;
    if (!type.BaseType.IsNil && type.BaseType.Kind == HandleKind.TypeReference)
    {
        var baseName = md.GetString(md.GetTypeReference((TypeReferenceHandle)type.BaseType).Name);
        isEnum = baseName == "Enum";
        isDelegate = baseName == "MulticastDelegate";
    }
    if (isDelegate) continue;

    foreach (var mh in type.GetMethods())
    {
        var m = md.GetMethodDefinition(mh);
        if ((m.Attributes & MethodAttributes.MemberAccessMask) != MethodAttributes.Public) continue;
        var mname = md.GetString(m.Name);
        var special = (m.Attributes & MethodAttributes.SpecialName) != 0;
        var isCtor = mname is ".ctor" or ".cctor";
        if (isCtor && mname == ".cctor") continue;
        if (special && !isCtor) continue;
        var count = m.GetParameters().Count(p => md.GetParameter(p).SequenceNumber > 0);
        var kind = isCtor ? "constructor" : "method";
        var outName = isCtor ? ".ctor" : mname;
        Console.WriteLine($"{ns}|{full}|{kind}|{outName}|{count}");
    }
    foreach (var fh in type.GetFields())
    {
        if (isEnum) continue;
        var f = md.GetFieldDefinition(fh);
        if ((f.Attributes & FieldAttributes.FieldAccessMask) != FieldAttributes.Public) continue;
        Console.WriteLine($"{ns}|{full}|field|{md.GetString(f.Name)}|0");
    }
    foreach (var ph in type.GetProperties())
    {
        var p = md.GetPropertyDefinition(ph);
        var acc = p.GetAccessors();
        var visible = false;
        if (!acc.Getter.IsNil) visible |= (md.GetMethodDefinition(acc.Getter).Attributes & MethodAttributes.MemberAccessMask) == MethodAttributes.Public;
        if (!acc.Setter.IsNil) visible |= (md.GetMethodDefinition(acc.Setter).Attributes & MethodAttributes.MemberAccessMask) == MethodAttributes.Public;
        if (visible) Console.WriteLine($"{ns}|{full}|property|{md.GetString(p.Name)}|0");
    }
    foreach (var eh in type.GetEvents())
    {
        var e = md.GetEventDefinition(eh);
        var acc = e.GetAccessors();
        var visible = false;
        if (!acc.Adder.IsNil) visible |= (md.GetMethodDefinition(acc.Adder).Attributes & MethodAttributes.MemberAccessMask) == MethodAttributes.Public;
        if (!acc.Remover.IsNil) visible |= (md.GetMethodDefinition(acc.Remover).Attributes & MethodAttributes.MemberAccessMask) == MethodAttributes.Public;
        if (visible) Console.WriteLine($"{ns}|{full}|event|{md.GetString(e.Name)}|0");
    }
}
return 0;
