# Brutal.Fmod API

**Namespace:** `Brutal.FmodApi`, `Brutal.FmodApi.Studio`
**Library:** `Brutal.Fmod`
**Package version:** `2026.10.4` (sample only)

**Verification scope:** source and package surface. Native behavior is **Unverified**.
**Package differences:** Pinned `Ahwoo.Brutal.Fmod@2026.10.4`: the raw package has 409 public types. Comparison reports 380 checkout types, 399 comparison package types, and 19 package-only nested `Handle` structs. The extra 10 types are compiler-generated fixed buffers, excluded from comparison and listed only in [`fmod.generated-types.md`](fmod.generated-types.md). No checkout type is missing from the package.

**Sample evidence:** the managed checks verified `Fmod.VERSION`, `Result.Ok`, the `ErrInvalidParam` error string, `Check()` throw/return behavior, `AdvancedSettings.CbSize`, `CreateSoundExInfo.Default`, the DSP and user-property sizes/offsets, four reverb presets, and the zero-pointer `FileAsyncDoneFuncPtr.Invoke` path. The native system path did not run. It is **Unverified**.

## Hand-written types

### Namespace `Brutal.FmodApi`

#### `Fmod`
```csharp
public static partial class Fmod
{
    public const int VERSION = 0x00020308;
}
```
- **Behavior:** The single constant is the FMOD Core header version the bindings were generated against. The comment in source decodes the layout as `0xaaaabbcc`, so `0x00020308` is product 2.03.08. The class is partial so the generated Core wrappers and `Fmod.PInvoke` extend it.
- **Parameters:** `SystemCreate(uint headerVersion)` in the generated part receives this value.
- **Verified** (`Brutal.Fmod/FmodCoreApi/Manual/Fmod.cs`, `Fmod.VERSION`; `samples/Docs/DocsFmod.cs`, run printed `Fmod.VERSION is 0x00020308: True`).

#### `ResultExtensions`
```csharp
public static partial class ResultExtensions
{
    public static void Check(this Result result);
    public static string GetErrorString(this Result result);
}
```
- **Parameters:** `result` is the return code to inspect.
- **Returns:** `GetErrorString` returns the text from `fmod_errors.h`. It has a case for every `Result` member and `"Unknown error."` for an unnamed value.
- **Behavior:** `Check` throws `FmodResultException` when `result != Result.Ok`. The message is `"{result}: {result.GetErrorString()}"`. The generated `GetErrorString` is a switch expression with one arm per member.
- **Exceptions:** `Check` throws `FmodResultException` for every non-`Ok` value, including the callback-informational codes such as `ErrDspDontProcess`, `ErrDspSilence`, `ErrChannelStolen`, `ErrFileEndOfData`, and `ErrTruncated`.
- **Verified** (`Brutal.Fmod/FmodCoreApi/Manual/ResultExtensions.cs`, `ResultExtensions.Check`; `Brutal.Fmod/FmodCoreApi/Generated/ResultExtensions.gen.cs`, `GetErrorString`; `samples/Docs/DocsFmod.cs`, run printed `Result.Check message: ErrInvalidParam: An invalid parameter was passed to this function.`).

#### `FmodResultException`
```csharp
public class FmodResultException : Exception
{
    public FmodResultException(string? message);
}
```
- **Parameters:** `message` is the formatted result name and native description.
- **Behavior:** Carries no `Result` field. The code is only in the message, so read it back by text or keep the `Result` value before calling `Check`.
- **Verified** (`Brutal.Fmod/FmodCoreApi/Manual/ResultExtensions.cs`, `FmodResultException`).

#### `FileAsyncDoneFuncPtr`
```csharp
public partial struct FileAsyncDoneFuncPtr(FileAsyncDoneFunc? @delegate)
{
    private nint _ptr;
    public static implicit operator FileAsyncDoneFuncPtr(FileAsyncDoneFunc? @delegate);
    public unsafe void Invoke(AsyncReadInfo* info, Result result);
}
```
- **Parameters:** The constructor takes the delegate to wrap. `Invoke` takes the native `AsyncReadInfo*` and the completed `Result`.
- **Behavior:** The generated part stores `Marshal.GetFunctionPointerForDelegate(@delegate)` in `_ptr`. The hand-written `Invoke` returns without doing anything when `_ptr` is zero, and otherwise calls `Marshal.GetDelegateForFunctionPointer<FileAsyncDoneFunc>(_ptr)` on every invocation and forwards the arguments.
- **Threading or ordering:** The delegate is resolved with `Marshal.GetDelegateForFunctionPointer` on every call. The struct stores no delegate reference.
- **Verified** (`Brutal.Fmod/FmodCoreApi/Manual/CallbackExtensions.cs`, `FileAsyncDoneFuncPtr.Invoke`; `Brutal.Fmod/FmodCoreApi/Generated/Callbacks.gen.cs`, `FileAsyncDoneFuncPtr`; `samples/Docs/DocsFmod.cs`, run printed `FileAsyncDoneFuncPtr.Invoke with a zero pointer returned`).

#### `AdvancedSettings`
```csharp
[StructLayout(LayoutKind.Explicit, Size = 104)]
public unsafe partial struct AdvancedSettings
{
    public unsafe AdvancedSettings();
}
```
- **Behavior:** The constructor sets `CbSize` to `sizeof(AdvancedSettings)`. The generated part supplies the 104-byte explicit layout and the fields.
- **Verified** (`Brutal.Fmod/FmodCoreApi/Manual/Structs/AdvancedSettings.cs`, `AdvancedSettings()`; `Brutal.Fmod/FmodCoreApi/Generated/Structs/AdvancedSettings.gen.cs`, `CbSize`; sample run printed `AdvancedSettings.CbSize: True`).

#### `CreateSoundExInfo`
```csharp
[StructLayout(LayoutKind.Explicit, Size = 224)]
public unsafe partial struct CreateSoundExInfo
{
    public unsafe CreateSoundExInfo();
    public static CreateSoundExInfo Default { get; }
}
```
- **Returns:** `Default` returns a new instance with `CbSize` set and every other field zero. For a raw PCM memory sound, set `Length`, `NumChannels`, `DefaultFrequency`, and `Format` after taking `Default`.
- **Behavior:** The constructor sets `CbSize` to `sizeof(CreateSoundExInfo)`.
- **Verified** (`Brutal.Fmod/FmodCoreApi/Manual/Structs/CreateSoundExInfo.cs`, `CreateSoundExInfo()`, `Default`; `Brutal.Fmod/FmodCoreApi/Generated/Structs/CreateSoundExInfo.gen.cs`, the 224-byte layout; sample run printed `CreateSoundExInfo.Default.CbSize: True`).

#### `InlineArray`
```csharp
public static partial class InlineArray
{
    [InlineArray(8)]
    public struct Attributes3d8
    {
        public Attributes3d Value;
    }
}
```
- **Behavior:** Holds eight `Attributes3d` values for `DspParameter3dAttributesMulti.Relative`. `[InlineArray(8)]` makes the single `Value` field addressable by index.
- **Verified** (`Brutal.Fmod/FmodCoreApi/Manual/Structs/DspParameter3dAttributesMulti.cs`, `InlineArray`, `Attributes3d8`).

#### `ReverbProperties`
```csharp
public partial struct ReverbProperties
{
    public static readonly ReverbProperties Off;
    public static readonly ReverbProperties Generic;
    // 22 more presets
}
```
- **Behavior:** The generated part supplies the 48-byte explicit layout and the 12 `float` fields. The hand-written part supplies 24 `static readonly` presets: `Off`, `Generic`, `PaddedCell`, `Room`, `Bathroom`, `LivingRoom`, `StoneRoom`, `Auditorium`, `ConcertHall`, `Cave`, `Arena`, `Hangar`, `CarpettedHallway`, `Hallway`, `StoneCorridor`, `Alley`, `Forest`, `City`, `Mountains`, `Quarry`, `Plain`, `ParkingLot`, `SewerPipe`, and `Underwater`.
- **Behavior:** Each preset matches the commented `FMOD_PRESET_*` initializer at the bottom of the file, in the same field order.
- **Verified** (`Brutal.Fmod/FmodCoreApi/Manual/Structs/ReverbProperties.cs`, the 24 fields and the `FMOD_PRESET_*` comment block; `Brutal.Fmod/FmodCoreApi/Generated/Structs/ReverbProperties.gen.cs`, the 48-byte layout; sample run asserted `Off`, `Generic`, `Underwater`, and `City` values).

#### `DspParameterDesc`
```csharp
[StructLayout(LayoutKind.Explicit, Size = 96)]
public unsafe partial struct DspParameterDesc
{
    [FieldOffset(0)] public DspParameterType Type;
    [FieldOffset(4)] public fixed byte Name[16];
    [FieldOffset(20)] public fixed byte Label[16];
    [FieldOffset(40)] public byte* Description;
    [FieldOffset(48)] public DspParameterDescFloat FloatDesc;
    [FieldOffset(48)] public DspParameterDescInt IntDesc;
    [FieldOffset(48)] public DspParameterDescBool BoolDesc;
    [FieldOffset(48)] public DspParameterDescData DataDesc;
}
```
- **Behavior:** A hand-written native layout with no generated counterpart. The four `*Desc` fields share offset 48, so a value carries one of them. **Verified** (`Brutal.Fmod/FmodCoreApi/Manual/Structs/DspParameterDesc.cs`, the field offsets); that `Type` names the active member is **Unverified** (no comment or run).
- **Verified** (`Brutal.Fmod/FmodCoreApi/Manual/Structs/DspParameterDesc.cs`, `DspParameterDesc`; sample run printed `DspParameterDesc size: True` and `DspParameterDesc.Label offset: True`).

#### `DspParameterFft`
```csharp
[StructLayout(LayoutKind.Explicit, Size = 264)]
public unsafe partial struct DspParameterFft
{
    [FieldOffset(0)] public int Length;
    [FieldOffset(4)] public int NumChannels;
    [FieldOffset(8)] public fixed ulong Spectrum[32];
}
```
- **Behavior:** Hand-written native layout. `Length` and `NumChannels` precede a fixed 32-entry `Spectrum` buffer of 64-bit bins.
- **Verified** (`Brutal.Fmod/FmodCoreApi/Manual/Structs/DspParameterFft.cs`, `DspParameterFft`; sample run printed `DspParameterFft size: True`).

#### `DspParameter3dAttributesMulti`
```csharp
[StructLayout(LayoutKind.Explicit, Size = 468)]
public unsafe partial struct DspParameter3dAttributesMulti
{
    [FieldOffset(0)] public int NumListeners;
    [FieldOffset(4)] public InlineArray.Attributes3d8 Relative;
    [FieldOffset(388)] public fixed float Weight[8];
    [FieldOffset(420)] public Attributes3d Absolute;
}
```
- **Behavior:** Hand-written native layout that pairs one relative `Attributes3d` per listener with one weight per listener, plus an absolute attribute set.
- **Verified** (`Brutal.Fmod/FmodCoreApi/Manual/Structs/DspParameter3dAttributesMulti.cs`, `DspParameter3dAttributesMulti`; sample run printed the 468-byte size and both offsets).

### Namespace `Brutal.FmodApi.Studio`

#### `FmodStudio`
```csharp
public static partial class FmodStudio
{
    static FmodStudio();
}
```
- **Behavior:** The static constructor calls `NativeLibrary.Load("fmod", typeof(FmodStudio).Assembly, DllImportSearchPath.AssemblyDirectory)`. It exists so the Core library is loaded before the first `fmodstudio` `[LibraryImport]` call. The generated part holds the `PInvoke` class, the Studio wrappers, and `SystemCreate(uint headerVersion)`. **Verified (source shape)** (`Brutal.Fmod/FmodStudioApi/Manual/FmodStudio.cs`, static constructor; `Brutal.Fmod/FmodStudioApi/Generated/PInvokes.gen.cs`, `[LibraryImport("fmodstudio", EntryPoint = "FMOD_Studio_...")]`). The load result is **Unverified**.
- **Threading or ordering:** Source order says the load runs once, on the first access to any `FmodStudio` member, including a call on a `FmodStudioSystem` handle. **Verified (source order)**; runtime behavior **Unverified**.
- **Exceptions:** Source order says a missing Core library fails inside the static constructor, so the first Studio call fails with the type-initializer error. **Unverified**; no native run exercised this path.

#### `UserProperty`
```csharp
[StructLayout(LayoutKind.Explicit)]
public unsafe struct UserProperty
{
    [FieldOffset(0)] public byte* Name;
    [FieldOffset(8)] public UserPropertyType Type;
    [FieldOffset(16)] public int IntValue;
    [FieldOffset(16)] public bool BoolValue;
    [FieldOffset(16)] public float FloatValue;
    [FieldOffset(16)] public byte* StringValue;
}
```
- **Behavior:** A union of four value fields at offset 16, and the struct has no generated counterpart. **Verified** (the field offsets; sample run). The doc comment says to set only one value field and match `Type`. **Unverified** (`Brutal.Fmod/FmodStudioApi/Manual/Structs/UserProperty.cs`, the type summary).
- **Verified** (`Brutal.Fmod/FmodStudioApi/Manual/Structs/UserProperty.cs`, `UserProperty`; sample run printed all four union offsets as `True`).

## Generated bindings

Generator: `Brutal.Fmod.Generate`, named in every generated file header (`// Generated by Brutal.Fmod.Generate; do not edit by hand.`).

Native source: FMOD Engine 2.03.08. The Core entry points carry the `FMOD5_` prefix and the Studio entry points the `FMOD_Studio_` prefix. `Fmod.VERSION` is `0x00020308`, and the package README names FMOD Engine 2.03.08 as the matching runtime. **Verified** (`Brutal.Fmod/FmodCoreApi/Generated/PInvokes.gen.cs`, `FMOD5_Memory_Initialize`; `Brutal.Fmod/FmodStudioApi/Generated/PInvokes.gen.cs`, `FMOD_Studio_ParseID`; `Brutal.Fmod/FmodCoreApi/Manual/Fmod.cs`, `VERSION`). The README version is **Unverified** (`Ahwoo.Brutal.Fmod@2026.10.4`, `README.md`, "FMOD binaries").

The generated surface supplies the P/Invoke declarations, the enum and struct layouts, the handle structs, the unmanaged delegate types and their pointer wrappers, and one static wrapper pair per native function. The hand-written surface adds the version constant, the result-to-exception bridge, the struct layouts and reverb presets, the async-done invocation helper, and the Studio native-loader constructor. **Verified** (`Brutal.Fmod/FmodCoreApi/Generated/`, `Brutal.Fmod/FmodCoreApi/Manual/`).

| Generated group | Contents | Source |
| --- | --- | --- |
| Core wrappers | `Fmod` static class, 766 public static methods. Extension methods on `FmodSystem`, `Sound`, `Channel`, `ChannelGroup`, `Dsp`, `DspConnection`, `Geometry`, `Reverb3d`, `SoundGroup`, plus static `MemoryInitialize`, `DebugInitialize`, `FileSetDiskBusy`, `ThreadSetAttributes`, and `SystemCreate`. | **Verified** (`Brutal.Fmod/FmodCoreApi/Generated/Libraries/`, the 10 files; `dotnet run docs/tools/symbol_index.cs -- Brutal.Fmod --kind method`, 766 `Fmod` methods) |
| Studio wrappers | `FmodStudio` static class, 377 public static methods. Extension methods on `FmodStudioSystem`, `Bank`, `Bus`, `EventDescription`, `EventInstance`, `Vca`, `CommandReplay`, plus static `ParseId` and `SystemCreate`. | **Verified** (`Brutal.Fmod/FmodStudioApi/Generated/Libraries/`, the 8 files; the same symbol-index run, 377 `FmodStudio` methods) |
| P/Invoke | `Fmod.PInvoke` with 383 `[LibraryImport("fmod")]` methods and `FmodStudio.PInvoke` with 192 `[LibraryImport("fmodstudio")]` methods. Entry points keep their native names. | **Verified** (`Brutal.Fmod/FmodCoreApi/Generated/PInvokes.gen.cs`; `Brutal.Fmod/FmodStudioApi/Generated/PInvokes.gen.cs`) |
| Enums | 102 enums, 940 members: 87 Core enums such as `Result`, `InitFlags`, `Mode`, `OutputType`, `SpeakerMode`, `SoundFormat`, `SoundType`, `TimeUnit`, `DspParameterType`, and 15 Studio enums such as `StudioInitFlags`, `LoadBankFlags`, `StopMode`, `EventCallbackType`. | **Verified** (`Brutal.Fmod/FmodCoreApi/Generated/Enums/`, 87 files; `Brutal.Fmod/FmodStudioApi/Generated/Enums/`, 15 files; [`fmod.enums.md`](fmod.enums.md), 940 rows) |
| Structs | 53 generated structs: 38 Core (for example `AsyncReadInfo`, `DspState`, `DspDescription`, `CodecState`, `CpuUsage`, `Tag`, `OutputDescription`) and 15 Studio (for example `BankInfo`, `SoundInfo`, `BufferInfo`, `StudioAdvancedSettings`, `ParameterId`). | **Verified** (`Brutal.Fmod/FmodCoreApi/Generated/Structs/`; `Brutal.Fmod/FmodStudioApi/Generated/Structs/`) |
| Handles | 19 `[InteropHandle]` structs: 12 Core (`FmodSystem`, `Sound`, `ChannelControl`, `Channel`, `ChannelGroup`, `SoundGroup`, `Reverb3d`, `Dsp`, `DspConnection`, `Polygon`, `Geometry`, `SyncPoint`) and 7 Studio (`FmodStudioSystem`, `EventDescription`, `EventInstance`, `Bus`, `Vca`, `Bank`, `CommandReplay`). | **Verified** (`Brutal.Fmod/FmodCoreApi/Generated/Handles.gen.cs`; `Brutal.Fmod/FmodStudioApi/Generated/Handles.gen.cs`) |
| Callbacks | 97 unmanaged delegates with `[UnmanagedFunctionPointer(CallingConvention.Cdecl)]` and 97 matching `*Ptr` wrappers: 92 Core (for example `DebugCallback`, `SystemCallback`, `ChannelControlCallback`, `DspCallback`, `SoundPcmReadCallback`, `FileReadCallback`, `CodecReadCallback`, `DspProcessCallback`, `OutputOpenCallback`) and 5 Studio (`StudioSystemCallback`, `EventCallback`, `CommandReplayFrameCallback`, `CommandReplayLoadBankCallback`, `CommandReplayCreateInstanceCallback`). | **Verified** (`Brutal.Fmod/FmodCoreApi/Generated/Callbacks.gen.cs`; `Brutal.Fmod/FmodStudioApi/Generated/Callbacks.gen.cs`; `dotnet run docs/tools/symbol_index.cs -- Brutal.Fmod --kind delegate`, 97 lines) |

Naming follows the rules in [`LARGE_LIBS_PLAN.md`](../LARGE_LIBS_PLAN.md): types and members are PascalCase with no `FMOD_` prefix. `docs/tools/check_names.py` reports 0 exceptions for this library, recorded in [`fmod.exceptions.md`](fmod.exceptions.md). **Verified** (`docs/api/fmod.exceptions.md`, "Generated source only. 0 exceptions.").

Every wrapper follows one shape. `TryName` returns `Result` and exposes the native outputs as `out` parameters. `Name` calls `TryName(...).Check()` and either returns the single output or returns `void`. **Verified (source shape)** (`Brutal.Fmod/FmodCoreApi/Generated/Libraries/Fmod.FmodSystem.gen.cs`, `TryGetNumDrivers`, `GetNumDrivers`, `TryCreateSound`, `CreateSound`). The native calls in the sample did not execute and remain **Unverified**.

Representative signatures:

```csharp
public static FmodSystem SystemCreate(uint headerVersion);
public static Result TryInit(this FmodSystem system, int maxChannels, InitFlags flags, nint extraDriverData);
public static void Init(this FmodSystem system, int maxChannels, InitFlags flags, nint extraDriverData);
public static Result TryGetNumDrivers(this FmodSystem system, out int numDrivers);
public static Result TryGetDriverInfo(this FmodSystem system, int id, byte* name, int nameLen,
    out Guid guid, out int systemRate, out SpeakerMode speakerMode, out int speakerModeChannels);
public static unsafe Result TryCreateSound(this FmodSystem system, RefString8 nameOrData, Mode mode,
    in CreateSoundExInfo exInfo, out Sound sound);
public static Result TryPlaySound(this FmodSystem system, Sound sound, ChannelGroup channelGroup,
    Bool32 paused, out Channel channel);
public static Result TryUpdate(this FmodSystem system);
public static Result TryClose(this FmodSystem system);
public static Result TryRelease(this FmodSystem system);
public static Result TryRelease(this Sound sound);
public static FmodStudioSystem SystemCreate(uint headerVersion); // FmodStudio
public static Result TryInitialize(this FmodStudioSystem system, int maxChannels, StudioInitFlags studioFlags,
    InitFlags flags, nint extraDriverData);
public static Bank LoadBankFile(this FmodStudioSystem system, RefString8 fileName, LoadBankFlags flags);
public static EventDescription GetEvent(this FmodStudioSystem system, RefString8 pathOrId);
public static EventInstance CreateInstance(this EventDescription eventDescription);
public static void Start(this EventInstance eventInstance);
public static void Release(this EventInstance eventInstance);
public static void Unload(this Bank bank);
```
- **Verified** (`Brutal.Fmod/FmodCoreApi/Generated/Libraries/Fmod.gen.cs`, `SystemCreate`; `Brutal.Fmod/FmodCoreApi/Generated/Libraries/Fmod.FmodSystem.gen.cs`, the `FmodSystem` members; `Brutal.Fmod/FmodCoreApi/Generated/Libraries/Fmod.Sound.gen.cs`, `Release`; `Brutal.Fmod/FmodStudioApi/Generated/Libraries/FmodStudio.gen.cs`, `SystemCreate`; `Brutal.Fmod/FmodStudioApi/Generated/Libraries/FmodStudio.FmodStudioSystem.gen.cs`, `Initialize`, `LoadBankFile`, `GetEvent`; `Brutal.Fmod/FmodStudioApi/Generated/Libraries/FmodStudio.EventDescription.gen.cs`, `CreateInstance`; `Brutal.Fmod/FmodStudioApi/Generated/Libraries/FmodStudio.EventInstance.gen.cs`, `Start`, `Release`; `Brutal.Fmod/FmodStudioApi/Generated/Libraries/FmodStudio.Bank.gen.cs`, `Unload`).

## Skipped public types

Rows give the reason a type has no entry of its own above. Generated types are covered by the generated bindings table and by the two generated reference pages.

| Type | Reason |
| --- | --- |
| `Fmod.PInvoke`, `FmodStudio.PInvoke` | Generated raw `[LibraryImport]` containers; documented as the P/Invoke row. |
| 87 `Brutal.FmodApi` enums | Generated enums; declarations and members are in the enum appendix. |
| 15 `Brutal.FmodApi.Studio` enums | Generated enums; declarations and members are in the enum appendix. |
| 50 Core and Studio structs | Generated explicit-layout interop structs with no hand-written members. The six structs that do have hand-written members are documented above. |
| 19 handle structs | Generated empty `[InteropHandle]` structs. Their members (`Pointer`, `IsNull`) come from the generator and are described in the [interop concept page](../concepts/interop.md). |
| 92 Core delegates and 92 `*Ptr` wrappers | Generated callback signatures. The one wrapper with a hand-written `Invoke` is documented above. |
| 5 Studio delegates and 5 `*Ptr` wrappers | Generated callback signatures. |
| `DspParameterDescFloat`, `DspParameterDescInt`, `DspParameterDescBool`, `DspParameterDescData` | Generated union members used only by `DspParameterDesc`. |
| `DspParameter3dAttributes`, `Attributes3d` | Generated value structs used by `DspParameter3dAttributesMulti`. |
| `DspStateFunctions`, `DspStateDftFunctions`, `DspStatePanFunctions`, `CodecStateFunctions` | Generated function-table structs consumed by custom DSP and codec callbacks. |
| `FmodStudioSystem.Handle`, `Bank.Handle`, and the 17 other nested handles | Package-only `[InteropHandle]` output; listed in [`fmod.generated-types.md`](fmod.generated-types.md). |

## Full type index

[`fmod.index.md`](fmod.index.md) — generated by `python docs/tools/gen_type_index.py Brutal.Fmod --output docs/api/fmod.index.md --enums-output docs/api/fmod.enums.md --command "python docs/tools/gen_type_index.py Brutal.Fmod --output docs/api/fmod.index.md --enums-output docs/api/fmod.enums.md"`.

Full enum member list with values: [`fmod.enums.md`](fmod.enums.md).

## Inferences

| Claim | Evidence | Confidence |
| --- | --- | --- |
| A delegate passed to a `*Ptr` wrapper must be rooted by the caller for as long as FMOD may call it. | The wrapper stores only `Marshal.GetFunctionPointerForDelegate` output and keeps no field that references the delegate. | high |
| Core system callbacks run on the thread that calls `FmodSystem.Update`, while stream and file callbacks run on FMOD's internal threads. | The generated comments link the FMOD 2.03 callback pages but state no thread. The binding does not marshal or queue callbacks. | medium |
| `NativeLibrary.Load("fmod", ..., DllImportSearchPath.AssemblyDirectory)` in `FmodStudio` requires the Core runtime next to `Brutal.Fmod.dll`, not merely on the default search path. | The call passes `AssemblyDirectory` as the only search flag, and no `DefaultDllImportSearchPaths` attribute appears in the assembly. | medium |
