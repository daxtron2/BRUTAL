/*
 * DocsNativeFileDialog
 *
 * Builds dialog filter lists and dialog info structs, then checks the contract the library
 * enforces before it calls nfd: the filter validation order, the UTF-8 buffer budget shared by
 * the filter text and the default path, the native argument structs and entry points, the
 * Result enum values, and the OpenDialog overload surface.
 *
 * No dialog is opened. Every OpenDialog call in this sample is rejected before the native
 * library is touched, so the sample runs headless and needs no nfd binary.
 *
 * Prints each result and asserts it.
 */

#:package Ahwoo.Brutal.NativeFileDialog@2026.10.3

using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using Brutal.NativeFileDialogApi;

const int FileDialogBufferBytes = 1024;
const int FolderDialogBufferBytes = 256;

var assembly = typeof(NativeFileDialog).Assembly;
var checks = 0;

// ------------------------------------------------------------------ filter struct
// FilterItem is an ordinary mutable struct. The primary constructor body runs the field
// initializers, so new FilterItem() is empty text while default(FilterItem) is null text.
var empty = new FilterItem();
Check(empty.Name == "" && empty.Spec == "", "new FilterItem() initializes Name and Spec to empty strings");
Check(default(FilterItem).Name is null && default(FilterItem).Spec is null,
    "default(FilterItem) skips the field initializers and leaves null text");

var imagesFilter = new FilterItem { Name = "Images", Spec = "png,jpg,jpeg" };
Check(imagesFilter.Name == "Images" && imagesFilter.Spec == "png,jpg,jpeg",
    "FilterItem accepts a display name and a native filter spec");

// ------------------------------------------------------------------ filter list
// A filter list is a ReadOnlySpan<FilterItem>, so it aliases the caller's array instead of
// copying it.
var filters = new[]
{
    new FilterItem { Name = "Images", Spec = "png,jpg,jpeg" },
    new FilterItem { Name = "All files", Spec = "*" },
};

var openInfo = new FileDialogInfo { FilterList = filters, DefaultPath = "C:/screenshots" };
Check(openInfo.FilterList.Length == 2, "FileDialogInfo.FilterList accepts a two-entry filter array");
Check(openInfo.FilterList[1].Spec == "*", "FilterList indexes into the supplied filters");

filters[1] = new FilterItem { Name = "Text", Spec = "txt" };
Check(openInfo.FilterList[1].Name == "Text",
    "FilterList is a view over the caller's array, so later element writes are visible");

// ------------------------------------------------------------------ struct defaults
var freshOpen = new FileDialogInfo();
Check(freshOpen.FilterList.IsEmpty && freshOpen.DefaultPath == "" && freshOpen.ParentWindow == 0,
    "new FileDialogInfo() has no filters, an empty default path and no parent window");
Check(default(FileDialogInfo).DefaultPath is null,
    "default(FileDialogInfo) leaves DefaultPath null instead of empty");

var freshMultiple = new MultipleFileDialogInfo();
Check(freshMultiple.FilterList.IsEmpty && freshMultiple.DefaultPath == "" && freshMultiple.ParentWindow == 0,
    "new MultipleFileDialogInfo() matches the single-file defaults");

var freshSave = new SaveFileDialogInfo();
Check(freshSave.FilterList.IsEmpty && freshSave.DefaultPath == "" && freshSave.DefaultName == ""
    && freshSave.ParentWindow == 0, "new SaveFileDialogInfo() adds an empty DefaultName");

var freshFolder = new FolderDialogInfo();
Check(freshFolder.DefaultPath == "" && freshFolder.ParentWindow == 0,
    "new FolderDialogInfo() has a default path and no parent window");

var freshMultipleFolder = new MultipleFolderDialogInfo();
Check(freshMultipleFolder.DefaultPath == "" && freshMultipleFolder.ParentWindow == 0,
    "new MultipleFolderDialogInfo() matches the single-folder defaults");

// ------------------------------------------------------------------ struct kinds
Check(typeof(FileDialogInfo).IsByRefLike && typeof(MultipleFileDialogInfo).IsByRefLike
    && typeof(SaveFileDialogInfo).IsByRefLike,
    "the three file dialog info types are ref structs because they hold a span");
Check(!typeof(FolderDialogInfo).IsByRefLike && !typeof(MultipleFolderDialogInfo).IsByRefLike
    && !typeof(FilterItem).IsByRefLike,
    "FilterItem and the two folder info types are ordinary structs");

Check(FieldNames(typeof(FolderDialogInfo)) == "DefaultPath,ParentWindow",
    "FolderDialogInfo holds only a default path and a parent window");
Check(FieldNames(typeof(MultipleFolderDialogInfo)) == "DefaultPath,ParentWindow",
    "MultipleFolderDialogInfo holds the same two fields");
Check(FieldNames(typeof(SaveFileDialogInfo)) == "FilterList,DefaultPath,DefaultName,ParentWindow",
    "SaveFileDialogInfo is the only info type with DefaultName");
Check(typeof(FileDialogInfo).GetField("ParentWindow")!.FieldType == typeof(nint),
    "ParentWindow is an nint window handle");

// ------------------------------------------------------------------ validation
// Both checks reject the input before the byte buffer is written and before nfd is called.
Check(ExceptionOf(() => { NativeFileDialog.OpenDialog(new FileDialogInfo
{
    FilterList = [new FilterItem { Name = "", Spec = "*" }],
}, out _); }) is ArgumentException { Message: "Filter name is empty" },
    "an empty filter name throws ArgumentException('Filter name is empty')");

Check(ExceptionOf(() => { NativeFileDialog.OpenDialog(new FileDialogInfo
{
    FilterList = [new FilterItem { Name = "Text", Spec = "" }],
}, out _); }) is ArgumentException { Message: "Filter spec is empty" },
    "an empty filter spec throws ArgumentException('Filter spec is empty')");

Check(ExceptionOf(() => { NativeFileDialog.OpenDialog(new SaveFileDialogInfo
{
    FilterList = [new FilterItem { Name = "", Spec = "*" }],
}, out _); }) is ArgumentException { Message: "Filter name is empty" },
    "the save overload applies the same filter validation");

// ------------------------------------------------------------------ UTF-8 buffer budget
// Filter names, filter specs and the default path share one cleared buffer: 1024 bytes for
// file dialogs and 256 bytes for folder dialogs. Each name and spec is followed by a NUL.
var filterBytes = MarshalledBytes(openInfo.FilterList, openInfo.DefaultPath);
Console.WriteLine($"INFO two-filter open request needs {filterBytes} of {FileDialogBufferBytes} bytes");
Check(filterBytes <= FileDialogBufferBytes, "a two-filter open request fits the 1024-byte buffer");
Check(FileDialogBufferBytes > FolderDialogBufferBytes, "folder dialogs use the smaller 256-byte buffer");

var oversizeName = new string('a', FileDialogBufferBytes + 512);
var oversize = ExceptionOf(() => { NativeFileDialog.OpenDialog(new FileDialogInfo
{
    FilterList = [new FilterItem { Name = oversizeName, Spec = "*" }],
}, out _); });
Check(oversize is ArgumentException { Message: var message } && message.Contains("too small"),
    "filter text past the buffer end throws ArgumentException from the UTF-8 encoder");
Check(oversize is not DllNotFoundException,
    "filter encoding runs before the native call, so the encoder fails first");

// The save form writes its own terminator after the default name, so a path that fills the
// buffer to the last byte leaves no room for it.
var exactFill = ExceptionOf(() => { NativeFileDialog.OpenDialog(new SaveFileDialogInfo
{
    DefaultPath = new string('b', FileDialogBufferBytes - 1),
}, out _); });
Check(exactFill is IndexOutOfRangeException,
    "a default path that fills the buffer to the last byte throws IndexOutOfRangeException at the terminator");

// ------------------------------------------------------------------ native argument structs
var filterItemType = Internal("NfdFilterItem");
var openArgsType = Internal("NfdOpenDialogArgs");
var saveArgsType = Internal("NfdSaveDialogArgs");
var folderArgsType = Internal("NfdPickFolderArgs");
var windowHandleType = Internal("NfdWindowHandle");

Check(FieldLayout(filterItemType) == "Name:Byte*,Spec:Byte*",
    "NfdFilterItem maps a name pointer and a spec pointer");
Check(FieldLayout(windowHandleType) == "Type:UInt64,Handle:Void*",
    "NfdWindowHandle maps a handle kind and a handle pointer");
Check(FieldLayout(openArgsType)
        == "FilterList:NfdFilterItem*,FilterCount:Int32,DefaultPath:Byte*,ParentWindow:NfdWindowHandle",
    "NfdOpenDialogArgs lists filters, count, default path, then parent window in native order");
Check(FieldLayout(saveArgsType)
        == "FilterList:NfdFilterItem*,FilterCount:Int32,DefaultPath:Byte*,DefaultName:Byte*,ParentWindow:NfdWindowHandle",
    "NfdSaveDialogArgs inserts DefaultName before the parent window");
Check(FieldLayout(folderArgsType) == "DefaultPath:Byte*,ParentWindow:NfdWindowHandle",
    "NfdPickFolderArgs carries no filters, so folder dialogs take none");

if (IntPtr.Size == 8)
{
    Check(Marshal.SizeOf(filterItemType) == 16, "NfdFilterItem is 16 bytes on x64");
    Check(Marshal.SizeOf(windowHandleType) == 16, "NfdWindowHandle is 16 bytes on x64");
    Check(Marshal.SizeOf(openArgsType) == 40, "NfdOpenDialogArgs is 40 bytes on x64");
    Check(Marshal.SizeOf(saveArgsType) == 48, "NfdSaveDialogArgs is 48 bytes on x64");
    Check(Marshal.SizeOf(folderArgsType) == 24, "NfdPickFolderArgs is 24 bytes on x64");
}
else
    Console.WriteLine("SKIP pointer-size layout assertions on this 32-bit pointer size");

// ------------------------------------------------------------------ native binding
var nativeType = Internal("NativeFileDialog+Native");
Check((string)nativeType.GetField("DLL")!.GetValue(null)! == "nfd",
    "the bindings import the nfd library by that name");
Check((int)nativeType.GetField("INTERFACE_VERSION")!.GetValue(null)! == 1,
    "every dialog call passes interface version 1");

string[] EntryPoints()
{
    return nativeType.GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly)
        .Select(method => method.GetCustomAttribute<DllImportAttribute>()?.EntryPoint ?? "<none>")
        .OrderBy(name => name, StringComparer.Ordinal)
        .ToArray();
}

var entryPoints = EntryPoints();
Console.WriteLine($"INFO entry points: {string.Join(", ", entryPoints)}");
Check(entryPoints.Length == 12, "twelve nfd entry points are declared");
Check(entryPoints.Contains("NFD_OpenDialogU8_With_Impl")
    && entryPoints.Contains("NFD_OpenDialogMultipleU8_With_Impl")
    && entryPoints.Contains("NFD_SaveDialogU8_With_Impl")
    && entryPoints.Contains("NFD_PickFolderU8_With_Impl")
    && entryPoints.Contains("NFD_PickFolderMultipleU8_With_Impl"),
    "the dialog entry points are the versioned UTF-8 With_Impl forms");
Check(entryPoints.Contains("NFD_PathSet_GetCount")
    && entryPoints.Contains("NFD_PathSet_GetPathU8")
    && entryPoints.Contains("NFD_PathSet_FreePathU8"),
    "multi-select reads paths through the PathSet entry points");
Check(!entryPoints.Contains("NFD_PathSet_Free"),
    "no binding frees the path set container itself");
Check(entryPoints.Contains("NFD_FreePathU8"),
    "the single-path free entry point is bound");

// ------------------------------------------------------------------ result enum
Check((int)NativeFileDialog.Result.Error == 0, "Result.Error is 0");
Check((int)NativeFileDialog.Result.Okay == 1, "Result.Okay is 1");
Check((int)NativeFileDialog.Result.Cancel == 2, "Result.Cancel is 2");
Check(default(NativeFileDialog.Result) == NativeFileDialog.Result.Error,
    "default(Result) is Error, so an unassigned result reads as failure");

var resultValues = Enum.GetValues<NativeFileDialog.Result>();
Check(resultValues.Length == 3 && resultValues[0] == NativeFileDialog.Result.Error
    && resultValues[1] == NativeFileDialog.Result.Okay
    && resultValues[2] == NativeFileDialog.Result.Cancel,
    "Result declares Error, Okay, Cancel in that order");
Check(Enum.GetUnderlyingType(typeof(NativeFileDialog.Result)) == typeof(int), "Result is int-backed");
Check(typeof(NativeFileDialog.Result).IsNestedPublic
    && typeof(NativeFileDialog.Result).DeclaringType == typeof(NativeFileDialog),
    "Result is a public nested enum of NativeFileDialog");

// ------------------------------------------------------------------ overload surface
var openOverloads = typeof(NativeFileDialog)
    .GetMethods(BindingFlags.Public | BindingFlags.Static)
    .Where(method => method.Name == "OpenDialog")
    .ToArray();
Check(openOverloads.Length == 10, "OpenDialog has ten overloads, one pair per info type");
Check(openOverloads.Count(method => method.ReturnType == typeof(string[])) == 4,
    "the four multi-select overloads return string[]");
Check(openOverloads.Count(method => method.ReturnType == typeof(string)) == 6,
    "the six single-select overloads return one string");
Check(openOverloads.Count(method => method.GetParameters() is [_, { ParameterType.IsByRef: true } info]
        && info.Name == "result") == 5,
    "each info type has an (info, out Result) overload");
Check(openOverloads.Count(method => method.GetParameters() is [{ ParameterType.IsByRef: false } info]
        && info.HasDefaultValue) == 5,
    "the other overloads default inArgs to default, which makes OpenDialog() ambiguous");

var infoTypes = new[]
{
    typeof(FileDialogInfo), typeof(MultipleFileDialogInfo), typeof(SaveFileDialogInfo),
    typeof(FolderDialogInfo), typeof(MultipleFolderDialogInfo),
};
Check(infoTypes.All(type => openOverloads.Count(method => method.GetParameters()[0].ParameterType == type) == 2),
    "every info type has exactly two OpenDialog overloads");

Check(typeof(NativeFileDialog).IsAbstract && typeof(NativeFileDialog).IsSealed,
    "NativeFileDialog is a static class");
Check(typeof(NativeFileDialog).GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly)
        .Count(method => method.Name is "Initialize" or "Shutdown") == 2,
    "Initialize and Shutdown are declared on NativeFileDialog");

// ------------------------------------------------------------------ assembly surface
var publicTypes = assembly.GetExportedTypes().Select(type => type.Name).OrderBy(name => name).ToArray();
Console.WriteLine($"INFO public types: {string.Join(", ", publicTypes)}");
Check(publicTypes.Length == 8, "the assembly exports eight public types");
Check(publicTypes.All(name => name is "NativeFileDialog" or "Result" or "FilterItem"
        or "FileDialogInfo" or "MultipleFileDialogInfo" or "SaveFileDialogInfo"
        or "FolderDialogInfo" or "MultipleFolderDialogInfo"),
    "the public surface is the dialog class, its Result enum and the five info types");
Check(assembly.GetExportedTypes().All(type => type.Namespace == "Brutal.NativeFileDialogApi"),
    "every public type sits in Brutal.NativeFileDialogApi");

Console.WriteLine($"{checks} assertions passed");
return 0;

// ------------------------------------------------------------------ helpers
static int MarshalledBytes(ReadOnlySpan<FilterItem> filters, string defaultPath)
{
    var total = Encoding.UTF8.GetByteCount(defaultPath) + 1;
    foreach (var filter in filters)
        total += Encoding.UTF8.GetByteCount(filter.Name) + 1 + Encoding.UTF8.GetByteCount(filter.Spec) + 1;
    return total;
}

static Exception? ExceptionOf(Action action)
{
    try
    {
        action();
        return null;
    }
    catch (Exception exception)
    {
        return exception;
    }
}

static string FieldNames(Type type) => string.Join(",", type.GetFields().Select(field => field.Name));

static string FieldLayout(Type type) => string.Join(",", type.GetFields()
    .Select(field => $"{field.Name}:{field.FieldType.Name}"));

Type Internal(string name)
{
    return assembly.GetType($"Brutal.NativeFileDialogApi.{name}", throwOnError: true)!;
}

void Check(bool condition, string name)
{
    if (!condition)
        throw new InvalidOperationException($"Assertion failed: {name}");
    checks++;
    Console.WriteLine($"PASS {name}");
}
