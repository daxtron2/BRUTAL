# Brutal.NativeFileDialog API

**Namespace:** `Brutal.NativeFileDialogApi`
**Library:** `Brutal.NativeFileDialog`
**Package version:** `2026.10.3` (sample only)

**Verification scope:** both (source and `Ahwoo.Brutal.NativeFileDialog@2026.10.3`)
**Package differences:** Pinned `Ahwoo.Brutal.NativeFileDialog@2026.10.3`: None found.

The checkout has no project files, so this page documents the two source files in `Brutal.NativeFileDialog/`. **Verified** (the repository root holds no `.sln`, `.csproj`, `.props` or `.targets` file). The library declares eight public types: one static class, one nested enum and six structs. It declares no interfaces, delegates or generated types. **Verified** (`Brutal.NativeFileDialog/NativeFileDialog.cs`, `NativeFileDialog`, `Result`; `Brutal.NativeFileDialog/NativeFileDialogTypes.cs`, six structs).

`python docs/tools/compare_types.py --package-id Ahwoo.Brutal.NativeFileDialog --version 2026.10.3 --assembly Brutal.NativeFileDialog --library Brutal.NativeFileDialog` reports 8 checkout types, 8 package types, no type missing from the checkout index and no type missing from the package. **Verified** (run output). A reflection dump of the pinned assembly lists the same eight types, the same fields, the same ten `OpenDialog` overloads and the same enum values as the source, with no extra public member. **Verified** (reflection dump of `Ahwoo.Brutal.NativeFileDialog@2026.10.3`; `samples/Docs/DocsNativeFileDialog.cs` asserts the exported type list, every info-struct field name, the enum values and all ten overload signatures, and prints 61 passing assertions). Behavior quoted from that sample is verified against the pinned package, not against this checkout.

## In-page type index

| Type | Kind | Declared in | Section |
| --- | --- | --- | --- |
| `NativeFileDialog` | static class | `Brutal.NativeFileDialog/NativeFileDialog.cs` | [`NativeFileDialog`](#nativefiledialog) |
| `NativeFileDialog.Result` | nested enum | `Brutal.NativeFileDialog/NativeFileDialog.cs` | [`NativeFileDialog.Result`](#nativefiledialogresult) |
| `FilterItem` | struct | `Brutal.NativeFileDialog/NativeFileDialogTypes.cs` | [`FilterItem`](#filteritem) |
| `FileDialogInfo` | ref struct | `Brutal.NativeFileDialog/NativeFileDialogTypes.cs` | [`FileDialogInfo`](#filedialoginfo) |
| `MultipleFileDialogInfo` | ref struct | `Brutal.NativeFileDialog/NativeFileDialogTypes.cs` | [`MultipleFileDialogInfo`](#multiplefiledialoginfo) |
| `SaveFileDialogInfo` | ref struct | `Brutal.NativeFileDialog/NativeFileDialogTypes.cs` | [`SaveFileDialogInfo`](#savefiledialoginfo) |
| `FolderDialogInfo` | struct | `Brutal.NativeFileDialog/NativeFileDialogTypes.cs` | [`FolderDialogInfo`](#folderdialoginfo) |
| `MultipleFolderDialogInfo` | struct | `Brutal.NativeFileDialog/NativeFileDialogTypes.cs` | [`MultipleFolderDialogInfo`](#multiplefolderdialoginfo) |

All eight types are documented below, so this page has no skipped public types.

## Hand-written types

### Namespace `Brutal.NativeFileDialogApi`

#### `NativeFileDialog`

```csharp
public static partial class NativeFileDialog
{
    public static void Initialize();
    public static void Shutdown();

    public static string OpenDialog(FileDialogInfo inArgs = default);
    public static string OpenDialog(FileDialogInfo inArgs, out Result result);

    public static string[] OpenDialog(MultipleFileDialogInfo inArgs = default);
    public static string[] OpenDialog(MultipleFileDialogInfo inArgs, out Result result);

    public static string OpenDialog(SaveFileDialogInfo inArgs = default);
    public static string OpenDialog(SaveFileDialogInfo inArgs, out Result result);

    public static string OpenDialog(FolderDialogInfo inArgs = default);
    public static string OpenDialog(FolderDialogInfo inArgs, out Result result);

    public static string[] OpenDialog(MultipleFolderDialogInfo inArgs = default);
    public static string[] OpenDialog(MultipleFolderDialogInfo inArgs, out Result result);
}
```

| Member | Returns | Behavior | Tag |
| --- | --- | --- | --- |
| `Initialize` | `void` | Calls `NFD_Init` through `Native.Init`. | **Verified** (`NativeFileDialog.cs`, `Initialize`, `Native.Init`) |
| `Shutdown` | `void` | Calls `NFD_Quit` through `Native.Quit`. | **Verified** (`NativeFileDialog.cs`, `Shutdown`, `Native.Quit`) |
| `OpenDialog(FileDialogInfo, out Result)` | `string` | Encodes the filters and `DefaultPath` into a 1024-byte cleared buffer and calls `NFD_OpenDialogU8_With_Impl`. Returns the selected path on `Okay` and `""` otherwise. Never calls `FreePath`. | **Verified** (`NativeFileDialog.cs`, `OpenDialog(FileDialogInfo, out Result)`, `Native.OpenDialog`) |
| `OpenDialog(FileDialogInfo)` | `string` | Passes the arguments to the overload above and discards the result. | **Verified** (`NativeFileDialog.cs`, `OpenDialog(FileDialogInfo)`) |
| `OpenDialog(MultipleFileDialogInfo, out Result)` | `string[]` | Same encoding into a 1024-byte buffer, then `NFD_OpenDialogMultipleU8_With_Impl`. Returns `[]` for any result other than `Okay`, otherwise `LoadPathSet` decodes and frees each path. | **Verified** (`NativeFileDialog.cs`, `OpenDialog(MultipleFileDialogInfo, out Result)`, `LoadPathSet`) |
| `OpenDialog(MultipleFileDialogInfo)` | `string[]` | Passes the arguments to the overload above and discards the result. | **Verified** (`NativeFileDialog.cs`, `OpenDialog(MultipleFileDialogInfo)`) |
| `OpenDialog(SaveFileDialogInfo, out Result)` | `string` | Encodes filters, `DefaultPath` and `DefaultName` into a 1024-byte buffer and calls `NFD_SaveDialogU8_With_Impl`. Returns the chosen path on `Okay` and `""` otherwise. Never calls `FreePath`. | **Verified** (`NativeFileDialog.cs`, `OpenDialog(SaveFileDialogInfo, out Result)`, `Native.SaveDialog`) |
| `OpenDialog(SaveFileDialogInfo)` | `string` | Passes the arguments to the overload above and discards the result. | **Verified** (`NativeFileDialog.cs`, `OpenDialog(SaveFileDialogInfo)`) |
| `OpenDialog(FolderDialogInfo, out Result)` | `string` | Encodes `DefaultPath` into a 256-byte buffer and calls `NFD_PickFolderU8_With_Impl`. On `Okay` decodes the path and frees it with `NFD_FreePathU8`. | **Verified** (`NativeFileDialog.cs`, `OpenDialog(FolderDialogInfo, out Result)`) |
| `OpenDialog(FolderDialogInfo)` | `string` | Passes the arguments to the overload above and discards the result. | **Verified** (`NativeFileDialog.cs`, `OpenDialog(FolderDialogInfo)`) |
| `OpenDialog(MultipleFolderDialogInfo, out Result)` | `string[]` | Encodes `DefaultPath` into a 256-byte buffer and calls `NFD_PickFolderMultipleU8_With_Impl`. Returns `[]` for any result other than `Okay`, otherwise `LoadPathSet` decodes and frees each path. | **Verified** (`NativeFileDialog.cs`, `OpenDialog(MultipleFolderDialogInfo, out Result)`) |
| `OpenDialog(MultipleFolderDialogInfo)` | `string[]` | Passes the arguments to the overload above and discards the result. | **Verified** (`NativeFileDialog.cs`, `OpenDialog(MultipleFolderDialogInfo)`) |

- **Parameters:** `inArgs` holds the dialog request. All five convenience overloads default it to `default`, so a call with no argument matches all five and fails to compile with CS0121. **Verified** (`NativeFileDialog.cs`, the `inArgs = default` declarations; compiling `NativeFileDialog.OpenDialog()` against the pinned package reports the ambiguity between `OpenDialog(FileDialogInfo)` and `OpenDialog(MultipleFileDialogInfo)`).
- **Returns:** the selected path as `string` for single selection and `string[]` for multiple selection. A failed or cancelled call returns `""` or an empty array, never `null`. **Verified** (`NativeFileDialog.cs`, every return path; `samples/Docs/DocsNativeFileDialog.cs` prints `PASS the four multi-select overloads return string[]`).
- **Behavior:** `out Result` receives the native `Result` value unchanged. The single-argument overloads discard it. Filter names and specs are validated and encoded before the native call, so a rejected filter throws without loading `nfd`. **Verified** (`NativeFileDialog.cs`, the filter loop precedes `Native.OpenDialog`; `samples/Docs/DocsNativeFileDialog.cs` prints `PASS filter encoding runs before the native call, so the encoder fails first`).
- **Threading or ordering:** no member takes a lock, and none declares a thread affinity. Each call is a synchronous P/Invoke, so the calling thread waits until the user answers. **Verified** (`NativeFileDialog.cs`, the twelve synchronous `[LibraryImport]` declarations and the absence of any synchronization).
- **Exceptions:** `ArgumentException` with the message `Filter name is empty` or `Filter spec is empty` for an empty filter field. `ArgumentException` from the UTF-8 encoder when the filter text and default path do not fit the staging buffer. `IndexOutOfRangeException` when the payload fills the buffer to the last byte and a terminator write falls past the end. **Verified** (`NativeFileDialog.cs`, the filter loop and terminator writes; `samples/Docs/DocsNativeFileDialog.cs` prints the three matching `PASS` lines).
- **Verified** (`Brutal.NativeFileDialog/NativeFileDialog.cs`, `NativeFileDialog`; `samples/Docs/DocsNativeFileDialog.cs`)

#### `NativeFileDialog.Result`

```csharp
public enum Result
{
    Error,
    Okay,
    Cancel,
}
```

- **Behavior:** `Error` is `0`, `Okay` is `1` and `Cancel` is `2`, so `default(Result)` reads as a failure. **Verified** (`NativeFileDialog.cs`, `Result`; `samples/Docs/DocsNativeFileDialog.cs` prints `PASS Result.Error is 0`, `PASS Result.Okay is 1`, `PASS Result.Cancel is 2` and `PASS default(Result) is Error, so an unassigned result reads as failure`). The source comments give the meanings: `Error` for a programmatic failure such as an allocation failure, `Okay` for a completed selection, `Cancel` for a dismissed dialog. **Unverified** (`NativeFileDialog.cs`, the `<summary>` of each `Result` member).
- **Verified** (`NativeFileDialog.cs`, `Result`; `samples/Docs/DocsNativeFileDialog.cs` prints `PASS Result is a public nested enum of NativeFileDialog`)

#### `FilterItem`

```csharp
public struct FilterItem()
{
    public string Name = "";
    public string Spec = "";
}
```

- **Parameters:** `Name` is the text shown for the filter. `Spec` is the nfd filter specification, passed to the native library unchanged.
- **Behavior:** a plain mutable struct. `new FilterItem()` sets both fields to `""`, while `default(FilterItem)` leaves both `null`. **Verified** (`NativeFileDialogTypes.cs`, `FilterItem`; `samples/Docs/DocsNativeFileDialog.cs` prints `PASS new FilterItem() initializes Name and Spec to empty strings` and `PASS default(FilterItem) skips the field initializers and leaves null text`).
- **Exceptions:** none. The dialog methods reject an empty `Name` or `Spec` when the filter is used.
- **Verified** (`Brutal.NativeFileDialog/NativeFileDialogTypes.cs`, `FilterItem`)

#### `FileDialogInfo`

```csharp
public ref struct FileDialogInfo()
{
    public ReadOnlySpan<FilterItem> FilterList = [];
    public string DefaultPath = "";
    public nint ParentWindow = 0;
}
```

- **Parameters:** `FilterList` is the filter list in display order. `DefaultPath` is the directory or file the dialog opens at. `ParentWindow` is accepted and ignored.
- **Behavior:** `ref struct` because it holds a span. `new FileDialogInfo()` gives an empty filter list, an empty default path and a zero parent window. **Verified** (`NativeFileDialogTypes.cs`, `FileDialogInfo`; `samples/Docs/DocsNativeFileDialog.cs` prints `PASS new FileDialogInfo() has no filters, an empty default path and no parent window`).
- **Threading or ordering:** the filter array must stay alive for the duration of the call, because the span points into it.
- **Verified** (`Brutal.NativeFileDialog/NativeFileDialogTypes.cs`, `FileDialogInfo`; `NativeFileDialog.cs`, `OpenDialog(FileDialogInfo, out Result)`)

#### `MultipleFileDialogInfo`

```csharp
public ref struct MultipleFileDialogInfo()
{
    public ReadOnlySpan<FilterItem> FilterList = [];
    public string DefaultPath = "";
    public nint ParentWindow = 0;
}
```

- **Parameters:** the same three fields as `FileDialogInfo`.
- **Behavior:** identical layout and defaults to `FileDialogInfo`, and it selects `OpenDialog(MultipleFileDialogInfo, out Result)` and its convenience overload. **Verified** (`NativeFileDialogTypes.cs`, `MultipleFileDialogInfo`; `samples/Docs/DocsNativeFileDialog.cs` prints `PASS new MultipleFileDialogInfo() matches the single-file defaults`).
- **Threading or ordering:** the filter array must stay alive for the duration of the call.
- **Verified** (`Brutal.NativeFileDialog/NativeFileDialogTypes.cs`, `MultipleFileDialogInfo`)

#### `SaveFileDialogInfo`

```csharp
public ref struct SaveFileDialogInfo()
{
    public ReadOnlySpan<FilterItem> FilterList = [];
    public string DefaultPath = "";
    public string DefaultName = "";
    public nint ParentWindow = 0;
}
```

- **Parameters:** adds `DefaultName`, the pre-filled file name, to the three fields of `FileDialogInfo`.
- **Behavior:** the only info type with four fields. `new SaveFileDialogInfo()` gives an empty filter list, default path and default name. **Verified** (`NativeFileDialogTypes.cs`, `SaveFileDialogInfo`; `samples/Docs/DocsNativeFileDialog.cs` prints `PASS new SaveFileDialogInfo() adds an empty DefaultName` and `PASS SaveFileDialogInfo is the only info type with DefaultName`).
- **Threading or ordering:** the filter array must stay alive for the duration of the call.
- **Verified** (`Brutal.NativeFileDialog/NativeFileDialogTypes.cs`, `SaveFileDialogInfo`; `NativeFileDialog.cs`, `OpenDialog(SaveFileDialogInfo, out Result)`)

#### `FolderDialogInfo`

```csharp
public struct FolderDialogInfo()
{
    public string DefaultPath = "";
    public nint ParentWindow = 0;
}
```

- **Parameters:** `DefaultPath` is the directory the picker opens at. `ParentWindow` is accepted and ignored.
- **Behavior:** an ordinary struct with no filter list, so folder pickers take no filters. It can be stored in a field or an array. **Verified** (`NativeFileDialogTypes.cs`, `FolderDialogInfo`; `samples/Docs/DocsNativeFileDialog.cs` prints `PASS FolderDialogInfo holds only a default path and a parent window` and `PASS FilterItem and the two folder info types are ordinary structs`).
- **Verified** (`Brutal.NativeFileDialog/NativeFileDialogTypes.cs`, `FolderDialogInfo`)

#### `MultipleFolderDialogInfo`

```csharp
public struct MultipleFolderDialogInfo()
{
    public string DefaultPath = "";
    public nint ParentWindow = 0;
}
```

- **Parameters:** the same two fields as `FolderDialogInfo`.
- **Behavior:** identical to `FolderDialogInfo` and selects `OpenDialog(MultipleFolderDialogInfo, out Result)` and its convenience overload. **Verified** (`NativeFileDialogTypes.cs`, `MultipleFolderDialogInfo`; `samples/Docs/DocsNativeFileDialog.cs` prints `PASS MultipleFolderDialogInfo holds the same two fields`).
- **Verified** (`Brutal.NativeFileDialog/NativeFileDialogTypes.cs`, `MultipleFolderDialogInfo`)

## Generated bindings

Generator: none in the repository. The P/Invoke layer is the `internal static partial class Native` inside `NativeFileDialog`, declared with `[LibraryImport]`, so the marshalling stubs are emitted by the .NET 10 `LibraryImport` source generator at build time.
Native source: the `nfd` library, which the third-party notices attribute to nativefiledialog-extended. **Unverified** (`Brutal.NativeFileDialog/LICENSES/BRUTAL-NATIVEFILEDIALOG-THIRD-PARTY-NOTICES.txt`). Every dialog entry point is the versioned UTF-8 `*_With_Impl` form and receives `Native.INTERFACE_VERSION`, which is `1`. **Verified** (`NativeFileDialog.cs`, `Native.INTERFACE_VERSION`; `samples/Docs/DocsNativeFileDialog.cs` prints `PASS every dialog call passes interface version 1`).

The whole library is hand-written: the six public structs, the dialog class and the twelve entry-point declarations. Nothing in the package adds public members beyond the checkout. **Verified** (`compare_types.py` output; `samples/Docs/DocsNativeFileDialog.cs` asserts the same eight exported types and their members against the pinned assembly).

| Managed member | Entry point | Signature |
| --- | --- | --- |
| `Native.Init` | `NFD_Init` | `Result Init()` |
| `Native.Quit` | `NFD_Quit` | `Result Quit()` |
| `Native.GetError` | `NFD_GetError` | `byte* GetError()` |
| `Native.FreePath` | `NFD_FreePathU8` | `void FreePath(byte* filePath)` |
| `Native.OpenDialog` | `NFD_OpenDialogU8_With_Impl` | `Result(nuint version, byte** outPath, NfdOpenDialogArgs* args)` |
| `Native.OpenDialogMultiple` | `NFD_OpenDialogMultipleU8_With_Impl` | `Result(nuint version, NfdPathSet** outPaths, NfdOpenDialogArgs* args)` |
| `Native.SaveDialog` | `NFD_SaveDialogU8_With_Impl` | `Result(nuint version, byte** outPath, NfdSaveDialogArgs* args)` |
| `Native.PickFolder` | `NFD_PickFolderU8_With_Impl` | `Result(nuint version, byte** outPath, NfdPickFolderArgs* args)` |
| `Native.PickFolderMultiple` | `NFD_PickFolderMultipleU8_With_Impl` | `Result(nuint version, NfdPathSet** outPaths, NfdPickFolderArgs* args)` |
| `Native.PathSet_GetCount` | `NFD_PathSet_GetCount` | `Result(NfdPathSet* pathSet, uint* count)` |
| `Native.PathSet_GetPath` | `NFD_PathSet_GetPathU8` | `Result(NfdPathSet* pathSet, uint index, byte** outPath)` |
| `Native.PathSet_FreePath` | `NFD_PathSet_FreePathU8` | `void(byte* filePath)` |

`Native.GetError` has no caller, and no binding frees the path-set container. **Verified** (`NativeFileDialog.cs`, `Native`; `samples/Docs/DocsNativeFileDialog.cs` prints `PASS no binding frees the path set container itself` and the twelve-entry-point list).

| Internal struct | Fields in declaration order | Size on x64 |
| --- | --- | --- |
| `NfdFilterItem` | `byte* Name`, `byte* Spec` | 16 |
| `NfdWindowHandle` | `ulong Type`, `void* Handle` | 16 |
| `NfdOpenDialogArgs` | `NfdFilterItem* FilterList`, `int FilterCount`, `byte* DefaultPath`, `NfdWindowHandle ParentWindow` | 40 |
| `NfdSaveDialogArgs` | `NfdFilterItem* FilterList`, `int FilterCount`, `byte* DefaultPath`, `byte* DefaultName`, `NfdWindowHandle ParentWindow` | 48 |
| `NfdPickFolderArgs` | `byte* DefaultPath`, `NfdWindowHandle ParentWindow` | 24 |

`NfdPathSet` is an empty internal struct used only as an opaque pointer target, so it has no field to marshal. **Verified** (`NativeFileDialogTypes.cs`, `NfdPathSet`).

Every field and size in the table above is asserted by the sample. **Verified** (`NativeFileDialogTypes.cs`, the five `Nfd*` structs; `samples/Docs/DocsNativeFileDialog.cs` prints `PASS NfdOpenDialogArgs is 40 bytes on x64`, `PASS NfdSaveDialogArgs is 48 bytes on x64` and the three layout assertions).

## Full type index

[`native-file-dialog.index.md`](native-file-dialog.index.md) — generated by `python docs/tools/gen_type_index.py Brutal.NativeFileDialog --output docs/api/native-file-dialog.index.md --enums-output docs/api/native-file-dialog.enums.md --command "python docs/tools/gen_type_index.py Brutal.NativeFileDialog --output docs/api/native-file-dialog.index.md --enums-output docs/api/native-file-dialog.enums.md"`.

Full enum member list with values: [`native-file-dialog.enums.md`](native-file-dialog.enums.md).

## Inferences

| Claim | Evidence | Confidence |
| --- | --- | --- |
| The `Nfd*` structs mirror the native nfd argument structs field for field, so a pointer to `NfdOpenDialogArgs` is a valid argument for `NFD_OpenDialogU8_With_Impl`. | The struct names and field orders follow the argument layout implied by the entry-point names, and the sample confirms the managed layout and x64 sizes. The native header is not in the repository, so the native side is unchecked. | medium |
