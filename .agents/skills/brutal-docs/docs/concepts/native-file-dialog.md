# Native file dialogs

**Subsystem:** `native-file-dialog`
**Libraries:** `Brutal.NativeFileDialog` (`Brutal.NativeFileDialogApi`)
**Sample:** [`samples/Docs/DocsNativeFileDialog.cs`](../../samples/Docs/DocsNativeFileDialog.cs) pinned to `Ahwoo.Brutal.NativeFileDialog@2026.10.3`

**Verification scope:** both (source and `Ahwoo.Brutal.NativeFileDialog@2026.10.3`)
**Package differences:** Pinned `Ahwoo.Brutal.NativeFileDialog@2026.10.3`: None found.

## Purpose

`Brutal.NativeFileDialog` opens the operating system dialogs for opening files, saving a file and picking folders. The library is a wrapper over the `nfd` native library: one static class, one result enum and five argument structs. **Verified** (`Brutal.NativeFileDialog/NativeFileDialog.cs`, `NativeFileDialog`, `NativeFileDialog.Result`; `Brutal.NativeFileDialog/NativeFileDialogTypes.cs`, `FilterItem`, `FileDialogInfo`, `MultipleFileDialogInfo`, `SaveFileDialogInfo`, `FolderDialogInfo`, `MultipleFolderDialogInfo`).

A request carries text only: a filter list, a default path, an optional default file name and a parent-window field. The library keeps no dialog state and returns no handle. Each call blocks the calling thread and returns the selection. **Verified** (`NativeFileDialog.cs`, the five dialog bodies are synchronous `[LibraryImport]` calls whose return value is the chosen path).

`Initialize` calls `NFD_Init` and `Shutdown` calls `NFD_Quit`. The managed layer keeps no flag for either call and no dialog method calls them. **Verified** (`NativeFileDialog.cs`, `Initialize`, `Shutdown`, and the five `OpenDialog` bodies, which call only their own dialog entry point).

The checkout has no project files, so this page documents the two source files in `Brutal.NativeFileDialog/`. **Verified** (the repository root holds no `.sln`, `.csproj`, `.props` or `.targets` file). `samples/Docs/DocsNativeFileDialog.cs` pins `Ahwoo.Brutal.NativeFileDialog@2026.10.3` and prints 61 passing assertions. Behavior confirmed by that run is verified against the pinned package, not against this checkout. The sample opens no dialog: every `OpenDialog` call in it is rejected before the native library is touched.

The third-party notices name nativefiledialog-extended as the shipped `nfd` library, version `v1.2.1-10-g6db343a`. **Unverified** (`Brutal.NativeFileDialog/LICENSES/BRUTAL-NATIVEFILEDIALOG-THIRD-PARTY-NOTICES.txt`, the `nativefiledialog-extended` entry).

## Key types

| Type | Namespace | Role | Evidence |
| --- | --- | --- | --- |
| `NativeFileDialog` | `Brutal.NativeFileDialogApi` | Static class with `Initialize`, `Shutdown` and ten `OpenDialog` overloads. | **Verified** (`NativeFileDialog.cs`, `NativeFileDialog`) |
| `NativeFileDialog.Result` | `Brutal.NativeFileDialogApi` | Nested enum `Error = 0`, `Okay = 1`, `Cancel = 2`. | **Verified** (`NativeFileDialog.cs`, `Result`; `samples/Docs/DocsNativeFileDialog.cs` prints `PASS Result.Error is 0`, `PASS Result.Okay is 1`, `PASS Result.Cancel is 2`) |
| `FilterItem` | `Brutal.NativeFileDialogApi` | One filter: `Name` for the user, `Spec` passed to nfd. | **Verified** (`NativeFileDialogTypes.cs`, `FilterItem`) |
| `FileDialogInfo` | `Brutal.NativeFileDialogApi` | `ref struct` with `FilterList`, `DefaultPath` and `ParentWindow` for opening one file. | **Verified** (`NativeFileDialogTypes.cs`, `FileDialogInfo`) |
| `MultipleFileDialogInfo` | `Brutal.NativeFileDialogApi` | `ref struct` with the same three fields for opening several files. | **Verified** (`NativeFileDialogTypes.cs`, `MultipleFileDialogInfo`) |
| `SaveFileDialogInfo` | `Brutal.NativeFileDialogApi` | `ref struct` that adds `DefaultName` for saving one file. | **Verified** (`NativeFileDialogTypes.cs`, `SaveFileDialogInfo`) |
| `FolderDialogInfo` | `Brutal.NativeFileDialogApi` | `struct` with `DefaultPath` and `ParentWindow`. Takes no filters. | **Verified** (`NativeFileDialogTypes.cs`, `FolderDialogInfo`) |
| `MultipleFolderDialogInfo` | `Brutal.NativeFileDialogApi` | `struct` with the same two fields for picking several folders. | **Verified** (`NativeFileDialogTypes.cs`, `MultipleFolderDialogInfo`) |

## Dialog kinds

| Info type | Filters | Returns | Staging buffer | Returned path freed |
| --- | --- | --- | --- | --- |
| `FileDialogInfo` | yes | `string` | 1024 bytes | no |
| `MultipleFileDialogInfo` | yes | `string[]` | 1024 bytes | each path, not the set |
| `SaveFileDialogInfo` | yes | `string` | 1024 bytes | no |
| `FolderDialogInfo` | no | `string` | 256 bytes | yes |
| `MultipleFolderDialogInfo` | no | `string[]` | 256 bytes | each path, not the set |

Every row is a separate `OpenDialog` overload. **Verified** (`NativeFileDialog.cs`, `OpenDialog(FileDialogInfo, out Result)` allocates 1024 bytes and never calls `FreePath`; `OpenDialog(MultipleFileDialogInfo, out Result)` allocates 1024 bytes and frees each path in `LoadPathSet`; `OpenDialog(SaveFileDialogInfo, out Result)` allocates 1024 bytes and never calls `FreePath`; `OpenDialog(FolderDialogInfo, out Result)` allocates 256 bytes and calls `FreePath`; `OpenDialog(MultipleFolderDialogInfo, out Result)` allocates 256 bytes and frees each path in `LoadPathSet`).

## Multi-select

- Both multi-select methods return `string[]` and return an empty array for every result other than `Okay`, including `Cancel` and `Error`. **Verified** (`NativeFileDialog.cs`, `OpenDialog(MultipleFileDialogInfo, out Result)`, `OpenDialog(MultipleFolderDialogInfo, out Result)`, `return result != Result.Okay ? [] : LoadPathSet(pathSet)`).
- On `Okay` the count comes from `NFD_PathSet_GetCount` and each path from `NFD_PathSet_GetPathU8`. Each path pointer is freed with `NFD_PathSet_FreePathU8` after it is decoded. **Verified** (`NativeFileDialog.cs`, `LoadPathSet`).
- A failed count call returns an empty array. A failed path call stores `""` at that index, so the array length always matches the count. **Verified** (`NativeFileDialog.cs`, `LoadPathSet`).
- The path-set container itself is never released. None of the twelve bound entry points frees it, and the sample asserts that. **Verified** (`NativeFileDialog.cs`, `NativeFileDialog.Native`; `samples/Docs/DocsNativeFileDialog.cs` prints `PASS no binding frees the path set container itself`).
- Filters apply to multiple files and are absent from multiple folders, whose argument struct carries only a default path and a parent window. **Verified** (`NativeFileDialogTypes.cs`, `NfdPickFolderArgs`; `NativeFileDialog.cs`, `OpenDialog(MultipleFolderDialogInfo, out Result)`).

## Lifecycle

1. Initialize. `NativeFileDialog.Initialize()` calls `NFD_Init`. It returns nothing and records nothing. **Verified** (`NativeFileDialog.cs`, `Initialize`, `NativeFileDialog.Native.Init`).
2. Build the filters. Each `FilterItem` pairs a display name with an nfd spec string, for example `new FilterItem { Name = "Images", Spec = "png,jpg,jpeg" }`. A name or spec that is empty throws `ArgumentException` before the native call. **Verified** (`NativeFileDialog.cs`, the filter loop of `OpenDialog(FileDialogInfo, out Result)`; `samples/Docs/DocsNativeFileDialog.cs` prints `PASS an empty filter name throws ArgumentException('Filter name is empty')`).
3. Fill the info struct. `FilterList` is a `ReadOnlySpan<FilterItem>` over the caller's array, so the array must stay alive for the call. `DefaultPath` and `ParentWindow` are plain fields. **Verified** (`NativeFileDialogTypes.cs`, `FileDialogInfo`; `samples/Docs/DocsNativeFileDialog.cs` prints `PASS FilterList is a view over the caller's array, so later element writes are visible`).
4. Call the overload that matches the info type, and take the result when you need to tell a cancel from a failure. **Verified** (`NativeFileDialog.cs`, the five `(inArgs, out Result)` overloads).
5. Read the result. `Okay` returns the path or the paths. `Cancel` and `Error` return `""` or an empty array. **Verified** (`NativeFileDialog.cs`, each body ends in `result == Result.Okay ? … : string.Empty` or `[]`).
6. Decode and use the UTF-8 path. The library already returns a managed `string`. **Verified** (`Utf8.GetString` at each return).
7. Shutdown. `NativeFileDialog.Shutdown()` calls `NFD_Quit`. **Verified** (`NativeFileDialog.cs`, `Shutdown`, `NativeFileDialog.Native.Quit`).

## Interactions

| Direction | Detail | Source |
| --- | --- | --- |
| Uses `strings` | Filter text and paths cross the boundary as UTF-8. `Utf8.GetBytes` writes the name, spec, default path and default name, and `Utf8.GetString` decodes the returned pointer. See [strings](strings.md). | **Verified** (`NativeFileDialog.cs`, `using Brutal.Strings;`, every dialog body) |
| Uses `core` | `AsPointer()` from `Brutal.Pointers.Extensions` turns each span slice into the pointer stored in an `Nfd*` struct. See [core](core.md). | **Verified** (`NativeFileDialog.cs`, `using Brutal.Pointers.Extensions;`, `name.AsPointer()`, `defaultPath.AsPointer()`) |
| Uses a pooled staging buffer | `SpanOwner<byte>` from `CommunityToolkit.HighPerformance.Buffers` supplies the cleared buffer that holds all dialog text. The documentation has no page for that package. | **Verified** (`NativeFileDialog.cs`, `SpanOwner<byte>.Allocate(1024, AllocationMode.Clear)` and `Allocate(256, AllocationMode.Clear)`) |
| Calls `nfd` | Twelve `[LibraryImport("nfd")]` declarations. The pinned package ships no `nfd` binary, so the application supplies one. | **Verified** (`NativeFileDialog.cs`, `NativeFileDialog.Native`, `DLL = "nfd"`; the package folder `lib/net10.0` holds only `Brutal.NativeFileDialog.dll`, its `.pdb` and its `.xml`) |
| Ignores the host window | `ParentWindow` is never read. Each method builds a zeroed `NfdWindowHandle` instead. See the constraints list. | **Verified** (`NativeFileDialog.cs`, `NfdWindowHandle nfdHandle = new()` in all five bodies) |

## Related pages

- [strings](strings.md) and [strings API](../api/strings.md)
- [core](core.md) and [core API](../api/core.md)
- [Brutal.NativeFileDialog API](../api/native-file-dialog.md)

## Constraints and gotchas

- `OpenDialog()` does not compile. All five convenience overloads declare `inArgs = default`, so the call matches every candidate and the compiler reports CS0121. Compiling `NativeFileDialog.OpenDialog()` against the pinned package reports the ambiguity between `OpenDialog(FileDialogInfo)` and `OpenDialog(MultipleFileDialogInfo)`. **Verified** (`NativeFileDialog.cs`, the five `OpenDialog(inArgs = default)` overloads; `samples/Docs/DocsNativeFileDialog.cs` prints `PASS the other overloads default inArgs to default, which makes OpenDialog() ambiguous`).
- `ParentWindow` is accepted and ignored. Each method passes a zeroed `NfdWindowHandle`, so the native dialog is never owned by your window. **Verified** (`NativeFileDialog.cs`, `NfdOpenDialogArgs` construction with `ParentWindow = nfdHandle` after `NfdWindowHandle nfdHandle = new()`).
- `new FileDialogInfo()` runs the field initializers and gives `""` for `DefaultPath`. `default(FileDialogInfo)` does not, and gives `null` for `DefaultPath`. `default(FilterItem)` gives `null` for `Name` and `Spec`. **Verified** (`NativeFileDialogTypes.cs`, field initializers; `samples/Docs/DocsNativeFileDialog.cs` prints `PASS default(FileDialogInfo) leaves DefaultPath null instead of empty` and `PASS default(FilterItem) skips the field initializers and leaves null text`).
- Filter names, filter specs and the default path share one cleared buffer of 1024 bytes for file dialogs and 256 bytes for folder dialogs. Text that does not fit makes the UTF-8 encoder throw `ArgumentException` before the native call. **Verified** (`NativeFileDialog.cs`, `SpanOwner<byte>.Allocate(1024, AllocationMode.Clear)` and the filter loop; `samples/Docs/DocsNativeFileDialog.cs` prints `INFO two-filter open request needs 44 of 1024 bytes` and `PASS filter text past the buffer end throws ArgumentException from the UTF-8 encoder`).
- A request that fills the buffer to the last byte throws `IndexOutOfRangeException` at the terminator write instead of `ArgumentException`. **Verified** (`samples/Docs/DocsNativeFileDialog.cs` prints `PASS a default path that fills the buffer to the last byte throws IndexOutOfRangeException at the terminator`).
- `OpenDialog(FileDialogInfo, out Result)` writes no terminator after the default path. It relies on the cleared buffer, so a path that reaches the last byte leaves nfd an unterminated string. The other four methods write an explicit NUL. **Verified** (`NativeFileDialog.cs`, that body writes the path and then builds the arguments, while the other four write `bytes.Span[writtenCount] = 0`).
- An empty filter name or spec throws `ArgumentException`, with the message `Filter name is empty` or `Filter spec is empty`. **Verified** (`NativeFileDialog.cs`, the filter loop; `samples/Docs/DocsNativeFileDialog.cs` prints `PASS an empty filter spec throws ArgumentException('Filter spec is empty')`).
- A save path and a single open path are never freed. Those two methods return the pointer contents without `FreePath`, while the single-folder method frees it. **Verified** (`NativeFileDialog.cs`, `OpenDialog(SaveFileDialogInfo, out Result)` and `OpenDialog(FileDialogInfo, out Result)` return `Utf8.GetString(pathPtr)` only, `OpenDialog(FolderDialogInfo, out Result)` calls `Native.FreePath(pathPtr)`).
- `NFD_GetError` is bound but never called, so the native error text never reaches the caller. A failed dialog reports only `Result.Error`. **Verified** (`NativeFileDialog.cs`, `Native.GetError` has no caller, and every body returns an empty value for a failed result).
- The filter pointer array is a `stackalloc` sized by `FilterList.Length`, so the filter count is unbounded on the stack. **Verified** (`NativeFileDialog.cs`, `stackalloc NfdFilterItem[inArgs.FilterList.Length]` in the three file-dialog bodies).
- The convenience overloads drop the result. A cancel and a native error both come back as `""` or `[]`. **Verified** (`NativeFileDialog.cs`, the five `OpenDialog(inArgs = default)` bodies return `OpenDialog(inArgs, out _)`).
- The three file info types are `ref struct` values because they hold a span, so they cannot be boxed, stored in a field, or captured by a lambda. **Verified** (`NativeFileDialogTypes.cs`, `FileDialogInfo`, `MultipleFileDialogInfo`, `SaveFileDialogInfo` are `ref struct`; `samples/Docs/DocsNativeFileDialog.cs` prints `PASS the three file dialog info types are ref structs because they hold a span`).

## Minimal example

```csharp
var filters = new[]
{
    new FilterItem { Name = "Images", Spec = "png,jpg,jpeg" },
    new FilterItem { Name = "All files", Spec = "*" },
};

var openInfo = new FileDialogInfo { FilterList = filters, DefaultPath = "C:/screenshots" };
Check(openInfo.FilterList.Length == 2, "FileDialogInfo.FilterList accepts a two-entry filter array");
```

The sample then submits a rejected request to show the call shape without opening a dialog:

```csharp
Check(ExceptionOf(() => { NativeFileDialog.OpenDialog(new FileDialogInfo
{
    FilterList = [new FilterItem { Name = "", Spec = "*" }],
}, out _); }) is ArgumentException { Message: "Filter name is empty" },
    "an empty filter name throws ArgumentException('Filter name is empty')");
```

Full sample: [`samples/Docs/DocsNativeFileDialog.cs`](../../samples/Docs/DocsNativeFileDialog.cs).

## Inferences

| Claim | Evidence | Confidence |
| --- | --- | --- |
| `NFD_Init` must run before any dialog call, so an application calls `Initialize` once at startup. | `Initialize` binds `NFD_Init`, and no dialog body calls it or checks a flag. The notices name nativefiledialog-extended, whose documented usage initialises the library before any dialog. | medium |
