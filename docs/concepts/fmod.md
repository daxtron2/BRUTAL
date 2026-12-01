# FMOD audio

**Subsystem:** `fmod`
**Libraries:** `Brutal.Fmod` (`Brutal.FmodApi`, `Brutal.FmodApi.Studio`)
**Sample:** [`samples/Docs/DocsFmod.cs`](../../samples/Docs/DocsFmod.cs) pinned to `Ahwoo.Brutal.Fmod@2026.10.4`

**Verification scope:** source and `Ahwoo.Brutal.Fmod@2026.10.4` surface. Native behavior is **Unverified**.
**Package differences:** Pinned `Ahwoo.Brutal.Fmod@2026.10.4`: raw package 409 types; comparison 399 package types and 19 package-only nested `Handle` structs. The 10 compiler-generated fixed buffers are excluded from comparison and listed only in [`api/fmod.generated-types.md`](../api/fmod.generated-types.md). No checkout type is missing from the package.

## Purpose

`Brutal.Fmod` binds the FMOD Engine 2.03.08 Core and Studio APIs as typed C# handles and static wrappers. The Core namespace covers systems, sounds, channels, channel groups, DSP, geometry, and 3D reverb. The Studio namespace covers banks, events, event instances, buses, VCAs, and command replay. **Verified** (`Brutal.Fmod/FmodCoreApi/Generated/Libraries/`, the ten Core files; `Brutal.Fmod/FmodStudioApi/Generated/Libraries/`, the eight Studio files).

Every native function is exposed twice. `TryName` returns `Result` and reports outputs through `out` parameters. `Name` calls `TryName(...).Check()` and returns the output or `void`. **Verified** (`Brutal.Fmod/FmodCoreApi/Generated/Libraries/Fmod.FmodSystem.gen.cs`, `TryInit` and `Init`, `TryCreateSound` and `CreateSound`).

The package ships the managed assembly only. It contains no `runtimes/` folder and no native FMOD binary, so the application supplies the FMOD Engine runtime. **Verified** (`Ahwoo.Brutal.Fmod@2026.10.4`, package contents: `lib/net10.0/Brutal.Fmod.dll` only; `samples/Docs/DocsFmod.cs` run printed `SKIPPED: native fmod library not found next to Brutal.Fmod.dll; install the FMOD 2.03.08 Core runtime`). The required file names are **Unverified** (`Ahwoo.Brutal.Fmod@2026.10.4`, `README.md`, "FMOD binaries": `fmod.dll` and `fmodstudio.dll` on win-x64, `libfmod.so` and `libfmodstudio.so` on linux-x64, `libfmod.dylib` and `libfmodstudio.dylib` on osx-arm64).

The sample built and ran on Windows against the pinned package. The native branch did not execute because no `fmod` library is installed here. The managed checks printed `True` and the process exited 0 after the skip. That verifies the managed checks only, not the FMOD pilot. **Verified** (`dotnet build samples/Docs/DocsFmod.cs`, `dotnet run samples/Docs/DocsFmod.cs`, exit 0).

### What the sample verified

- `Fmod.VERSION == 0x00020308`.
- `Result.Ok == 0` and `ErrInvalidParam.GetErrorString()` returned the expected text.
- `Result.Check()` threw `FmodResultException` for `ErrInvalidParam`, with the expected prefix, and returned for `Ok`.
- `AdvancedSettings.CbSize`, `CreateSoundExInfo.Default.CbSize`, and the zeroed fields of `CreateSoundExInfo.Default`.
- Sizes of `DspParameterDesc`, `DspParameterFft`, and `DspParameter3dAttributesMulti`.
- `UserProperty` union offsets and `DspParameterDesc.Label`, `DspParameterFft`, and `DspParameter3dAttributesMulti` offsets.
- `ReverbProperties` values for `Off`, `Generic`, `Underwater`, and `City`.
- `FileAsyncDoneFuncPtr.Invoke` with a zero pointer returned without doing work.

The native `SystemCreate`, `Init`, driver query, sound creation, playback, update, and release path did not run. It remains **Unverified**.

## Key types

| Type | Namespace | Role | Evidence |
| --- | --- | --- | --- |
| `Fmod` | `Brutal.FmodApi` | Static entry point. Holds `VERSION`, `SystemCreate`, and the Core static and extension wrappers, including every `FmodSystem` member. | **Verified** (`Brutal.Fmod/FmodCoreApi/Manual/Fmod.cs`, `Fmod`; `Brutal.Fmod/FmodCoreApi/Generated/Libraries/Fmod.gen.cs`, `SystemCreate`) |
| `FmodSystem` | `Brutal.FmodApi` | Handle to `FMOD_SYSTEM`. Owns initialization, output configuration, sound creation, playback, and update. | **Verified** (`Brutal.Fmod/FmodCoreApi/Generated/Handles.gen.cs`, `FmodSystem`; `Brutal.Fmod/FmodCoreApi/Generated/Libraries/Fmod.FmodSystem.gen.cs`, `TryInit`, `TryCreateSound`, `TryPlaySound`) |
| `Sound`, `Channel`, `ChannelGroup`, `SoundGroup` | `Brutal.FmodApi` | Handles for loaded sounds and their playback objects. `ChannelControl` is the shared base API for channels and channel groups. | **Verified** (`Brutal.Fmod/FmodCoreApi/Generated/Handles.gen.cs`, the four types; `Brutal.Fmod/FmodCoreApi/Generated/Libraries/Fmod.Sound.gen.cs`, `Fmod.Channel.gen.cs`) |
| `Dsp`, `DspConnection`, `Geometry`, `Reverb3d`, `Polygon`, `SyncPoint` | `Brutal.FmodApi` | DSP graph, geometry, and reverb objects. | **Verified** (`Brutal.Fmod/FmodCoreApi/Generated/Handles.gen.cs`, the six types) |
| `FmodStudio` | `Brutal.FmodApi.Studio` | Static entry point for Studio. Holds `ParseId`, `SystemCreate`, and every Studio wrapper. Its static constructor loads the Core library. | **Verified** (`Brutal.Fmod/FmodStudioApi/Manual/FmodStudio.cs`, static constructor; `Brutal.Fmod/FmodStudioApi/Generated/Libraries/FmodStudio.gen.cs`) |
| `FmodStudioSystem` | `Brutal.FmodApi.Studio` | Handle to `FMOD_STUDIO_SYSTEM`. Owns initialization, bank loading, event lookup, update, and unload. | **Verified** (`Brutal.Fmod/FmodStudioApi/Generated/Handles.gen.cs`, `FmodStudioSystem`; `Brutal.Fmod/FmodStudioApi/Generated/Libraries/FmodStudio.FmodStudioSystem.gen.cs`) |
| `Bank`, `EventDescription`, `EventInstance`, `Bus`, `Vca`, `CommandReplay` | `Brutal.FmodApi.Studio` | Studio object handles. `EventDescription` is the event asset, `EventInstance` is one playing instance. | **Verified** (`Brutal.Fmod/FmodStudioApi/Generated/Handles.gen.cs`, the six types) |
| `Result` | `Brutal.FmodApi` | 82-member result enum shared by Core, Studio, and callbacks. `Ok` is 0. | **Verified** (`Brutal.Fmod/FmodCoreApi/Generated/Enums/Result.gen.cs`, `Result`; [`api/fmod.enums.md`](../api/fmod.enums.md), `Ok = 0`, `ErrTooManySamples = 81`) |
| `ResultExtensions`, `FmodResultException` | `Brutal.FmodApi` | `Check()` turns a non-`Ok` result into an exception, and `GetErrorString()` returns the native description. | **Verified** (`Brutal.Fmod/FmodCoreApi/Manual/ResultExtensions.cs`, `Check`, `FmodResultException`) |
| Callback delegates and `*Ptr` wrappers | both | 97 `[UnmanagedFunctionPointer(Cdecl)]` delegates with one pointer wrapper each. | **Verified** (`Brutal.Fmod/FmodCoreApi/Generated/Callbacks.gen.cs`; `Brutal.Fmod/FmodStudioApi/Generated/Callbacks.gen.cs`) |
| `AdvancedSettings`, `CreateSoundExInfo`, `ReverbProperties`, `DspParameterDesc`, `DspParameterFft`, `DspParameter3dAttributesMulti`, `UserProperty` | both | Hand-written native layouts and presets. | **Verified** (`Brutal.Fmod/FmodCoreApi/Manual/Structs/`; `Brutal.Fmod/FmodStudioApi/Manual/Structs/UserProperty.cs`) |

The 102 enums carry the native constants. Their members are in the [enum appendix](../api/fmod.enums.md).

## Lifecycle

1. **Load the runtime.** Core P/Invokes use the logical name `fmod` and the runtime's default native library probing. Nothing in the Core source loads the library explicitly. **Verified (source shape)** (`Brutal.Fmod/FmodCoreApi/Generated/PInvokes.gen.cs`, `[LibraryImport("fmod", EntryPoint = "FMOD5_...")]`; no loader file under `Brutal.Fmod/FmodCoreApi/`). The load result is **Unverified**.
2. **Create the system.** `Fmod.SystemCreate(Fmod.VERSION)` returns a `FmodSystem` handle or throws. The header version must be the one the bindings target: `0x00020308`. Signature **Verified** (`Brutal.Fmod/FmodCoreApi/Generated/Libraries/Fmod.gen.cs`, `SystemCreate`; `Brutal.Fmod/FmodCoreApi/Manual/Fmod.cs`, `VERSION`); native behavior **Unverified**.
3. **Inspect the output hardware.** `TryGetNumDrivers(out int)` reports the driver count. `TryGetDriverInfo` fills a name buffer and reports the GUID, sample rate, speaker mode, and channel count. Signature **Verified** (`Brutal.Fmod/FmodCoreApi/Generated/Libraries/Fmod.FmodSystem.gen.cs`, `TryGetNumDrivers`, `TryGetDriverInfo`); native behavior **Unverified** because the sample skipped before the call.
4. **Choose output and format.** `SetOutput(OutputType)` selects the mixer backend. `SetSoftwareFormat(sampleRate, SpeakerMode, numRawSpeakers)` sets the mixer rate and channel layout. The generated summaries do not state when these settings take effect. **Unverified** (`Brutal.Fmod/FmodCoreApi/Generated/Libraries/Fmod.FmodSystem.gen.cs`, `TrySetOutput`, `TrySetSoftwareFormat`).
5. **Initialize.** `Init(maxChannels, InitFlags, extraDriverData)` opens the output. `extraDriverData` is a native pointer and is `0` when unused. Signature **Verified** (`Brutal.Fmod/FmodCoreApi/Generated/Libraries/Fmod.FmodSystem.gen.cs`, `TryInit`); native behavior **Unverified**.
6. **Create content.** `CreateSound` and `CreateStream` take a UTF-8 path or a memory buffer as `RefString8`, a `Mode` bitmask, and a `CreateSoundExInfo`. `CreateSoundExInfo.Default` supplies the required `CbSize`. Signature and default **Verified** (`Brutal.Fmod/FmodCoreApi/Generated/Libraries/Fmod.FmodSystem.gen.cs`, `TryCreateSound`; `Brutal.Fmod/FmodCoreApi/Manual/Structs/CreateSoundExInfo.cs`, `Default`); native behavior **Unverified**.
7. **Play and update.** `PlaySound(sound, channelGroup, paused)` returns a `Channel`. Call `Update()` to run the mixer and raise system callbacks. Signatures **Verified** (`Brutal.Fmod/FmodCoreApi/Generated/Libraries/Fmod.FmodSystem.gen.cs`, `TryPlaySound`, `TryUpdate`); native behavior and callback behavior are **Unverified**.
8. **Release children first.** Release every `Sound`, `ChannelGroup`, `Geometry`, and `Dsp` before `Close()`. `Close` returns the system to the uninitialized state and keeps the pre-init settings, so `Init` can run again. **Unverified** (`Brutal.Fmod/FmodCoreApi/Generated/Libraries/Fmod.FmodSystem.gen.cs`, `TryClose` summary).
9. **Close, then release.** `Release()` frees the system and internally closes it, so the earlier `Close()` is optional but allowed. **Unverified** (`Brutal.Fmod/FmodCoreApi/Generated/Libraries/Fmod.FmodSystem.gen.cs`, `TryRelease` summary). The sample's code calls `Close()` then `Release()`, but the native calls did not run.
10. **Studio path.** `FmodStudio.SystemCreate(Fmod.VERSION)` returns a `FmodStudioSystem`. Call `Initialize(maxChannels, StudioInitFlags, InitFlags, extraDriverData)`, then `LoadBankFile`, then `GetEvent(path)` and `CreateInstance()`. Call `Start()`, later `Stop(StopMode)` and `Release()` on the instance, `Unload()` on the bank, and `Release()` on the system. **Verified** signatures (`Brutal.Fmod/FmodStudioApi/Generated/Libraries/FmodStudio.gen.cs`, `SystemCreate`; `FmodStudio.FmodStudioSystem.gen.cs`, `Initialize`, `LoadBankFile`, `GetEvent`, `Release`; `FmodStudio.EventDescription.gen.cs`, `CreateInstance`; `FmodStudio.EventInstance.gen.cs`, `Start`, `Stop`, `Release`; `FmodStudio.Bank.gen.cs`, `Unload`). The claim that `Release` frees everything created under the Studio system is **Unverified** (`Brutal.Fmod/FmodStudioApi/Generated/Libraries/FmodStudio.FmodStudioSystem.gen.cs`, `TryRelease` summary).

The sample implements steps 2 to 9 for Core: create, read drivers, set format, init, create a raw PCM sound, play it paused, update, stop, release the sound, close, release. On this machine it stops after step 1 because the native library is absent.

## Native library load

| Namespace | Load path | Evidence |
| --- | --- | --- |
| `Brutal.FmodApi` | Lazy, first call. `[LibraryImport("fmod")]` uses the runtime's default native library probing. | **Verified** (`Brutal.Fmod/FmodCoreApi/Generated/PInvokes.gen.cs`, every declaration; no `NativeLibrary.Load` or module initializer in `Brutal.Fmod/FmodCoreApi/`) |
| `Brutal.FmodApi.Studio` | Eager, in the `FmodStudio` static constructor. `NativeLibrary.Load("fmod", typeof(FmodStudio).Assembly, DllImportSearchPath.AssemblyDirectory)` runs before any Studio import. Studio imports then bind `fmodstudio`. | **Verified** (`Brutal.Fmod/FmodStudioApi/Manual/FmodStudio.cs`, static constructor; `Brutal.Fmod/FmodStudioApi/Generated/PInvokes.gen.cs`, `[LibraryImport("fmodstudio")]`) |

The Studio constructor passes `AssemblyDirectory` as the search flag. The Core runtime must therefore sit next to `Brutal.Fmod.dll` for the first Studio call to succeed. **Verified** (the call arguments); the search-consequence is **Inferred** (see below).

The sample detects the runtime with `NativeLibrary.TryLoad("fmod", typeof(Fmod).Assembly, DllImportSearchPath.AssemblyDirectory, out var nativeHandle)` and frees the handle in a `finally` block. That performs the same assembly-directory search the Studio loader uses without touching a P/Invoke. **Verified** (`samples/Docs/DocsFmod.cs`; run printed the skip line).

## Hardware detection

- `TryGetNumDrivers(out int numDrivers)` reports how many output drivers the selected output type has. **Verified** signature (`Brutal.Fmod/FmodCoreApi/Generated/Libraries/Fmod.FmodSystem.gen.cs`, `TryGetNumDrivers`).
- `TryGetDriverInfo(system, id, byte* name, int nameLen, out Guid guid, out int systemRate, out SpeakerMode speakerMode, out int speakerModeChannels)` reads one driver. The caller owns the name buffer. **Verified** signature (`Brutal.Fmod/FmodCoreApi/Generated/Libraries/Fmod.FmodSystem.gen.cs`, `TryGetDriverInfo`).
- The driver count can be zero. In that case select `OutputType.NoSound` before `Init` so the mixer still runs without a device. The sample has this branch. **Unverified** (`Brutal.Fmod/FmodCoreApi/Generated/Enums/OutputType.gen.cs`, `NoSound`; the branch did not execute).
- `OutputType.Autodetect` lets FMOD choose the backend. `OutputType.NoSoundNrt` and `WavWriterNrt` drive the mixer from `Update` instead of a device thread. **Unverified** (`Brutal.Fmod/FmodCoreApi/Generated/Enums/OutputType.gen.cs`, members; generated `TryUpdate` summary).

## Result codes

`Result` has 82 members with implicit values from `0` (`Ok`) to `81` (`ErrTooManySamples`). **Verified** (`Brutal.Fmod/FmodCoreApi/Generated/Enums/Result.gen.cs`; [`api/fmod.enums.md`](../api/fmod.enums.md)).

- `GetErrorString()` maps each member to the text from `fmod_errors.h` and returns `"Unknown error."` for an unnamed value. **Verified** (`Brutal.Fmod/FmodCoreApi/Generated/ResultExtensions.gen.cs`, `GetErrorString`; sample run printed the `ErrInvalidParam` text).
- `Check()` throws `FmodResultException` for every value other than `Ok`. There is no allow-list for the informational codes. `ErrChannelStolen`, `ErrDspDontProcess`, `ErrDspSilence`, `ErrFileEndOfData`, and `ErrTruncated` therefore throw if they are passed to `Check`. **Verified** (`Brutal.Fmod/FmodCoreApi/Manual/ResultExtensions.cs`, `Check`; `Brutal.Fmod/FmodCoreApi/Generated/Enums/Result.gen.cs`, the five members).
- The exception message is `"{Result}: {description}"`, for example `ErrInvalidParam: An invalid parameter was passed to this function.`. The exception carries no result field. **Verified** (`samples/Docs/DocsFmod.cs` run output; `Brutal.Fmod/FmodCoreApi/Manual/ResultExtensions.cs`, `FmodResultException`).
- `Result.ErrHeaderMismatch` exists for a version mismatch between the header and the native library. **Verified** (`Brutal.Fmod/FmodCoreApi/Generated/Enums/Result.gen.cs`, `ErrHeaderMismatch`); whether the current loader reports it is **Unverified**.

## Callbacks and threading

- Every delegate is `[UnmanagedFunctionPointer(CallingConvention.Cdecl)]` and returns `Result` or a void or pointer value. **Verified** (`Brutal.Fmod/FmodCoreApi/Generated/Callbacks.gen.cs`, `DebugCallback`, `SystemCallback`, `ChannelControlCallback`, `DspCallback`, `SoundPcmReadCallback`, `FileAsyncReadCallback`; `Brutal.Fmod/FmodStudioApi/Generated/Callbacks.gen.cs`, `EventCallback`, `StudioSystemCallback`).
- Each delegate has a `*Ptr` struct. The struct stores `Marshal.GetFunctionPointerForDelegate(@delegate)` in a private `nint` and exposes an implicit conversion from the delegate. It keeps no other field. **Verified** (`Brutal.Fmod/FmodCoreApi/Generated/Callbacks.gen.cs`, `DebugCallbackPtr`, `SystemCallbackPtr`; `Brutal.Fmod/FmodStudioApi/Generated/Callbacks.gen.cs`, `EventCallbackPtr`).
- Register a Core system callback with `system.SetCallback(SystemCallbackPtr, SystemCallbackType)`, a Studio system callback with `FmodStudioSystem.SetCallback(StudioSystemCallbackPtr, StudioSystemCallbackType)`, and an event callback with `EventInstance.SetCallback(EventCallbackPtr, EventCallbackType)`. **Verified** (`Brutal.Fmod/FmodCoreApi/Generated/Libraries/Fmod.FmodSystem.gen.cs`, `TrySetCallback`; `Brutal.Fmod/FmodStudioApi/Generated/Libraries/FmodStudio.FmodStudioSystem.gen.cs`, `TrySetCallback`; `FmodStudio.EventInstance.gen.cs`, `TrySetCallback`).
- The binding does not queue, marshal, or synchronize callbacks. A managed exception that leaves a callback crosses the native frame. **Verified** (no callback trampoline, queue, or try/catch in `Brutal.Fmod/FmodCoreApi/Generated/Callbacks.gen.cs` or `Brutal.Fmod/FmodStudioApi/Generated/Callbacks.gen.cs`).
- `FileAsyncDoneFuncPtr.Invoke` is the only wrapper with a callable `Invoke`. It returns immediately for a zero pointer and resolves the delegate with `Marshal.GetDelegateForFunctionPointer` on each call. **Verified** (`Brutal.Fmod/FmodCoreApi/Manual/CallbackExtensions.cs`, `Invoke`).
- The generated Studio `Release` summary states that `Studio::System::create` and `Studio::System::release` are not thread-safe, while other Studio calls are thread-safe unless documented otherwise. **Unverified** (`Brutal.Fmod/FmodStudioApi/Generated/Libraries/FmodStudio.FmodStudioSystem.gen.cs`, `TryRelease` summary).

## Interactions

| Direction | Detail | Source |
| --- | --- | --- |
| Uses `Brutal.Interop` | Every handle struct carries `[InteropHandle]`. The generator emits the nested `Handle` type, `Pointer`, `IsNull()`, and the native marshaller. `Bool32` parameters come from `Brutal.Core`. | **Verified** (`Brutal.Fmod/FmodCoreApi/Generated/Handles.gen.cs`, `[InteropHandle]`; `Brutal.Fmod/FmodCoreApi/Generated/Libraries/Fmod.FmodSystem.gen.cs`, `Bool32 paused`) |
| Uses `Brutal.Strings` | Sound, stream, bank, and event names are `RefString8`, a null-terminated UTF-8 byte reference. A `byte[]`, `Span<byte>`, or `String8` converts implicitly. | **Verified** (`Brutal.Fmod/FmodCoreApi/Generated/Libraries/Fmod.FmodSystem.gen.cs`, `TryCreateSound(RefString8 ...)`; `Brutal.Strings/String8/RefString8.cs`, the implicit operators) |
| Uses `Brutal.Numerics` | Vector and 3D attribute structs use `float3` and `Attributes3d` from the framework. | **Verified** (`Brutal.Fmod/GlobalUsings.gen.cs`, `global using Brutal.Numerics;`; `Brutal.Fmod/FmodCoreApi/Generated/Structs/Attributes3d.gen.cs`) |
| Used by the audio layer | The library is independent of `Brutal.OpenAl`; no type from `Brutal.OpenAl` appears in `Brutal.Fmod`. | **Verified** (`Brutal.Fmod/GlobalUsings.gen.cs`, the four global usings; `Brutal.Fmod/FmodCoreApi/Generated/Libraries/Fmod.FmodSystem.gen.cs`, the parameter and return types) |

The `interop`, `strings`, `core`, and `numerics` concept pages exist.

## Related pages

- [core](core.md)
- [interop](interop.md)
- [numerics](numerics.md)
- [strings](strings.md)
- [fmod API](../api/fmod.md)
- [fmod type index](../api/fmod.index.md)
- [fmod enum members](../api/fmod.enums.md)
- [fmod package-only generated types](../api/fmod.generated-types.md)

## Constraints and gotchas

- The package has no native binaries. A missing runtime fails at the first P/Invoke, or at the `FmodStudio` static constructor, not at assembly load. **Verified (source path)** (package contents; `Brutal.Fmod/FmodStudioApi/Manual/FmodStudio.cs`); the native failure path was not exercised, so the failure behavior is **Unverified**.
- `Fmod.VERSION` is `0x00020308`. `SystemCreate` takes the header version as a `uint`, and a mismatch with the installed runtime is the intended `ErrHeaderMismatch` case. **Verified** constant and parameter (`Brutal.Fmod/FmodCoreApi/Manual/Fmod.cs`; `Brutal.Fmod/FmodCoreApi/Generated/Libraries/Fmod.gen.cs`); the failure path is **Unverified**.
- The Studio `SystemCreate` also takes a header version. The package exposes only `Fmod.VERSION`, so pass that value. **Verified** (`Brutal.Fmod/FmodStudioApi/Generated/Libraries/FmodStudio.gen.cs`, `SystemCreate(uint headerVersion)`; no version constant in `Brutal.Fmod/FmodStudioApi/`).
- Touching any `FmodStudio` member runs the static constructor first. A missing Core runtime fails there even if you only wanted `FmodStudio.ParseId`. **Verified** (`Brutal.Fmod/FmodStudioApi/Manual/FmodStudio.cs`).
- `Check()` throws for all non-`Ok` results. Do not route callback return values through it, because `ErrDspDontProcess`, `ErrDspSilence`, and `ErrChannelStolen` are control values. **Verified** (`Brutal.Fmod/FmodCoreApi/Manual/ResultExtensions.cs`, `Check`; enum members).
- Handles are plain value structs with no finalizer and no `IDisposable`. Two copies refer to the same native object, and `IsNull()` only tests `Pointer.Value == 0`. Calling `Release` twice is not guarded by the binding. **Verified** (`Brutal.Fmod/FmodCoreApi/Generated/Handles.gen.cs`, the `readonly partial struct` declarations; `Release` is a `static` extension that calls the native function directly).
- Release order matters. Sounds, channel groups, geometry, and DSP objects must be released before `FmodSystem.Close()`. `Close` keeps the pre-init settings; `Release` frees everything. **Unverified** (`Brutal.Fmod/FmodCoreApi/Generated/Libraries/Fmod.FmodSystem.gen.cs`, `TryClose` and `TryRelease` summaries).
- `FmodSystem.Init` takes `maxChannels`, `InitFlags`, and an `nint extraDriverData`. Pass `0` for the last argument when there is no driver-specific data. **Verified** signature (`Brutal.Fmod/FmodCoreApi/Generated/Libraries/Fmod.FmodSystem.gen.cs`, `TryInit`).
- `CreateSoundExInfo` must carry a correct `CbSize`. `CreateSoundExInfo.Default` sets it. **Verified** (`Brutal.Fmod/FmodCoreApi/Manual/Structs/CreateSoundExInfo.cs`, constructor; sample asserted the size). The claim that a zeroed struct fails the native call is **Unverified** because the native call did not run.
- `DspParameterDesc` is a union: `FloatDesc`, `IntDesc`, `BoolDesc`, and `DataDesc` all start at offset 48, and `DspParameter3dAttributesMulti.Weight` starts at 388. Do not read the inactive union member. **Verified** (`Brutal.Fmod/FmodCoreApi/Manual/Structs/DspParameterDesc.cs`; `DspParameter3dAttributesMulti.cs`; sample offsets).
- `UserProperty` is a union at offset 16. Set exactly one of `IntValue`, `BoolValue`, `FloatValue`, or `StringValue`, and set `Type` to match. **Verified** (`Brutal.Fmod/FmodStudioApi/Manual/Structs/UserProperty.cs`; sample offsets).
- A `*Ptr` wrapper holds only a function pointer. Nothing in the binding roots the delegate, so keep the delegate in a field for as long as the native object can call it. **Verified storage** (`Brutal.Fmod/FmodCoreApi/Generated/Callbacks.gen.cs`, `DebugCallbackPtr`); the collection consequence is **Inferred**.
- Managed exceptions in a callback are not caught. Keep callback bodies free of managed exceptions. **Verified** (no trampoline or catch in `Callbacks.gen.cs`).
- `FmodResultException` does not expose the `Result`. Capture the value before `Check()` when the code matters. **Verified** (`Brutal.Fmod/FmodCoreApi/Manual/ResultExtensions.cs`, `FmodResultException`).
- Reverb presets are mutable `static readonly` structs, so a copy is safe but the preset itself cannot be reassigned. **Verified** (`Brutal.Fmod/FmodCoreApi/Manual/Structs/ReverbProperties.cs`, the 24 static fields).

## Naming coverage

| Bucket | Count | Basis |
| --- | ---: | --- |
| Validated against a native name | 575 | Every generated FMOD Core and Studio `[LibraryImport]` carries an `EntryPoint`; all 575 normalize to the C# name. |
| Matched by a rule only | 2,883 | Generated symbols accepted by `check_names.py` without an independent native-name value. |
| Exempt, other | 0 | None. |
| **Denominator** | **3,458** | Generated source symbols. |

None of the 2,883 rule-only symbols has independent native-name validation. The 575 imports are validated by `EntryPoint`: Core strips `FMOD5_` and underscores, Studio strips `FMOD_Studio_` and underscores. **Verified** (`docs/tools/validate_pinvoke_names.py`; `docs/api/fmod.exceptions.md`, 0 exceptions; `docs/NAMING_TESTS.md`, Fmod rules).

## Minimal example

```csharp
var system = Fmod.SystemCreate((uint)Fmod.VERSION);

if (system.GetNumDrivers() == 0)
    system.SetOutput(OutputType.NoSound);

system.SetSoftwareFormat(48_000, SpeakerMode.Stereo, 0);
system.Init(32, InitFlags.Normal, 0);

var info = CreateSoundExInfo.Default;
info.Length = (uint)pcm.Length;
info.NumChannels = 1;
info.DefaultFrequency = 48_000;
info.Format = SoundFormat.Pcm16;

var mode = Mode.OpenMemory | Mode.OpenRaw | Mode.CreateSample | Mode.LoopOff | Mode._2d;
var sound = system.CreateSound(pcm, mode, in info);
var channel = system.PlaySound(sound, default, true);

channel.SetPaused(false);
system.Update();
channel.Stop();

sound.Release();
system.Release();
```

`pcm` is a mono16 little-endian byte array. The full sample builds a 440 Hz tone, asserts the error string, exception message, `CbSize` values, three explicit struct sizes, the DSP and union offsets, five reverb presets, and the native system and sound path when the runtime is present: [`samples/Docs/DocsFmod.cs`](../../samples/Docs/DocsFmod.cs). It built with `dotnet build samples/Docs/DocsFmod.cs` and ran with `dotnet run samples/Docs/DocsFmod.cs`, exit code 0, ending in the skip line because the native library is absent.

## Inferences

| Claim | Evidence | Confidence |
| --- | --- | --- |
| The Core runtime must be placed next to `Brutal.Fmod.dll` for a Studio call to succeed, because `FmodStudio` loads `fmod` with `DllImportSearchPath.AssemblyDirectory` as the only flag. | `Brutal.Fmod/FmodStudioApi/Manual/FmodStudio.cs`, the single `NativeLibrary.Load` call; no `DefaultDllImportSearchPaths` attribute in `Brutal.Fmod`. | medium |
| A delegate passed to a `*Ptr` wrapper can be collected, leaving the stored pointer dangling, unless the caller keeps a managed reference. | The wrapper stores only `Marshal.GetFunctionPointerForDelegate` output and keeps no delegate field. The sample exercises only the zero-pointer path. | high |
| Core `SystemCallback` notifications arrive on the thread that calls `FmodSystem.Update`, while stream and file callbacks arrive on FMOD's internal threads. | The generated documentation links the FMOD 2.03 callback pages but states no thread, and the binding adds no queue or dispatch. | medium |
| The native `SystemCreate`, `Init`, and sound path in the sample works when `fmod.dll` is present. | The sample compiled, but the native branch was skipped on this machine. No `Try*` result was observed. | low |
