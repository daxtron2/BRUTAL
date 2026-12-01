# Brutal.Sdl.Mixer API

**Namespace:** `Brutal.SdlApi.Mixer`
**Library:** `Brutal.Sdl.Mixer`
**Package version:** `2026.10.3` (sample only)

**Verification scope:** both (source and `Ahwoo.Brutal.Sdl.Mixer@2026.10.3`)
**Package differences:** Pinned `Ahwoo.Brutal.Sdl.Mixer@2026.10.3`: raw package 23 public types; comparison reports 18 checkout types and five package-only nested `[InteropHandle]`-generated `Handle` structs. No checkout type is missing from the package and no type kind differs. The package declares no enums.

The checkout has no project files, so this page documents the `Brutal.Sdl.Mixer/` source. **Verified** (no `.sln` or `.csproj` in the repository root). `samples/Docs/DocsSdlMixer.cs` pins `Ahwoo.Brutal.Sdl.Mixer@2026.10.3`. Results quoted from running it are verified against that package, not against this checkout. The run passed every check and exited 0, and a copy with the native DLL removed printed `SKIPPED: ...` and exited 0. **Verified against the package** (`dotnet run samples/Docs/DocsSdlMixer.cs`).

## Hand-written types

### Namespace `Brutal.SdlApi.Mixer`

All hand-written types live in `Brutal.SdlApi.Mixer`. **Verified** (`Brutal.Sdl.Mixer/SdlMixer.cs`, `Manual/ExceptionAggregator.cs`, and `Manual/Libraries/*.cs` declare that namespace).

#### `SdlMixer`

```csharp
public static unsafe partial class SdlMixer
{
    internal const string Dll = "SDL3_mixer";
    internal static readonly LogCategory TraceLog = LogCategory.Make("SdlMixer");
    internal static readonly ExceptionAggregator ExceptionAggregator = new();

    public static void ThrowPendingCallbackExceptions();
}
```

- **Parameters:** None.
- **Returns:** None.
- **Behavior:** `SdlMixer` is the merge point for the hand-written state, the `PInvoke` and `Constants` nested classes, the ergonomic wrappers, and the callback bridge. `Dll` is the import name every `[LibraryImport]` uses. `TraceLog` is called as `Trace()` by every generated wrapper, so an enabled trace logs one line per native call. `ExceptionAggregator` is an instance of the internal class in `Manual/ExceptionAggregator.cs`.
- **Threading or ordering:** The three fields are initialized by the type initializer. The `PInvoke` static constructor is the only other initialization step.
- **Verified** (`Brutal.Sdl.Mixer/SdlMixer.cs`, `Dll`, `TraceLog`, `ExceptionAggregator`, `ThrowPendingCallbackExceptions`; `Brutal.Sdl.Mixer/Generated/SdlMixer.PInvoke.gen.cs`, `Version` wrapper)

`ThrowPendingCallbackExceptions` calls `ExceptionAggregator.CheckExceptions()` and returns. It throws when a callback exception is pending and otherwise does nothing. The sample calls it after a throwing post-mix callback, catches `SdlCallbackException`, and then keeps using the mixer. **Verified** (`Brutal.Sdl.Mixer/SdlMixer.cs`; the sample's `a throwing audio-thread callback is captured and rethrown later` check).

#### Internal `ExceptionAggregator`

```csharp
internal sealed class ExceptionAggregator
{
    public const int MaxRetained = 16;
    public void Push(string message, Exception? innerException = null);
    public void CheckExceptions();
    public void Clear();
}
```

- **Parameters:** `message` describes the failing callback. `innerException` is the exception thrown inside the callback.
- **Returns:** None. `Push` and `Clear` never throw. `CheckExceptions` throws when it has work.
- **Behavior:** `Push` wraps the input in `SdlCallbackException`, stores it while fewer than `MaxRetained` entries are pending, otherwise increments a dropped counter, and then logs the exception at error level through `SdlMixer.TraceLog`. The store happens before the log so a faulting logger cannot lose the exception, and a logger fault is swallowed. `CheckExceptions` returns when nothing is pending. With one entry and no drops it throws that entry. Otherwise it throws `AggregateException` with the message `<n> SDL_mixer callback exception(s) occurred.` plus ` A further <k> were dropped (only the first 16 are retained).` when entries were dropped. The pending set is cleared before the throw.
- **Threading or ordering:** Every member takes a private `Lock`, because `Push` runs on SDL_mixer's audio thread while drains run on the caller's thread.
- **Exceptions:** `CheckExceptions` throws `SdlCallbackException` or `AggregateException`.
- **Verified** (`Brutal.Sdl.Mixer/Manual/ExceptionAggregator.cs`, `MaxRetained`, `Push`, `CheckExceptions`, `Clear`; the sample's captured message `An exception occurred in an SDL_mixer post-mix callback.`)

`Clear` discards the pending set and the dropped count without throwing. `SdlMixer.Quit` calls it. **Verified** (`Manual/ExceptionAggregator.cs`, `Clear`; `Manual/Libraries/SdlMixer.Init.cs`, `Quit`).

#### `SdlMixer.Quit`

```csharp
public static void Quit();
```

- **Parameters:** None.
- **Returns:** None.
- **Behavior:** Calls `PInvoke.Quit()`, then `ClearCallbacks()`, then `ExceptionAggregator.Clear()`. The order keeps every callback `GCHandle` alive until `MIX_Quit` returns, because the audio thread may still be inside a trampoline. Pending callback exceptions are discarded rather than thrown.
- **Threading or ordering:** Call it after destroying the handles you own. There is no initialized-state guard, so a second call forwards `MIX_Quit` again.
- **Verified** (`Brutal.Sdl.Mixer/Manual/Libraries/SdlMixer.Init.cs`, `Quit`; `Manual/Libraries/SdlMixer.Callbacks.cs`, `ClearCallbacks`; the sample calls it once and then calls `Version()` successfully)

#### `SdlMixer.PInvoke`

```csharp
public static unsafe partial class PInvoke
{
    private static nint _nativeHandle;
    private static readonly Lock ResolveLock;
    static PInvoke();
    private static nint Resolve(string libraryName, Assembly assembly, DllImportSearchPath? searchPath);
    private static string[] Candidates();
}
```

- **Parameters:** `libraryName` is the import name from `[LibraryImport]`. `assembly` and `searchPath` come from the runtime.
- **Returns:** `Resolve` returns the cached native handle, or `IntPtr.Zero` for any name other than `SDL3_mixer`.
- **Behavior:** The static constructor forces the core native load with `Sdl.PInvoke.GetVersion()`, then installs `Resolve` with `NativeLibrary.SetDllImportResolver`. `Resolve` returns the cached handle under `ResolveLock`, otherwise loads each candidate with the assembly directory as the default search path, caches the first success, and throws `DllNotFoundException` listing every candidate's OS error text. `Candidates` returns `SDL3_mixer.dll`, `SDL3_mixer` on Windows, `libSDL3_mixer.dylib`, `SDL3_mixer` on macOS, and `libSDL3_mixer.so.0`, `libSDL3_mixer.so`, `SDL3_mixer` elsewhere.
- **Threading or ordering:** Resolution is serialized by a lock and each library is loaded at most once per process.
- **Exceptions:** `DllNotFoundException` when no candidate loads.
- **Verified** (`Brutal.Sdl.Mixer/SdlMixer.cs`, `PInvoke` static constructor, `_nativeHandle`, `ResolveLock`, `Resolve`, `Candidates`; the skip run reported both Windows candidates)

#### Callback delegate types

| Delegate | Signature | Role | Evidence |
| --- | --- | --- | --- |
| `MixTrackStoppedHandler` | `void (MixTrack track)` | Track-stopped handler. The sample observed it fire when a 10 ms sine ran out. | **Verified** (`Manual/Libraries/SdlMixer.Callbacks.cs`; the sample's track-stopped callback) |
| `MixTrackMixHandler` | `void (MixTrack track, in SdlAudioSpec spec, Span<float> pcm)` | Track mix handler. Both the raw and the cooked setter use it. | **Verified** (`Manual/Libraries/SdlMixer.Callbacks.cs`, both setters use `TrackMixTrampoline`) |
| `MixGroupMixHandler` | `void (MixGroup group, in SdlAudioSpec spec, Span<float> pcm)` | Group post-mix handler, called with the group and the PCM span. | **Verified** (`Manual/Libraries/SdlMixer.Callbacks.cs`) |
| `MixPostMixHandler` | `void (MixMixer mixer, in SdlAudioSpec spec, Span<float> pcm)` | Mixer post-mix handler, called with the mixer and the PCM span. | **Verified** (`Manual/Libraries/SdlMixer.Callbacks.cs`; the sample's post-mix callback) |

Each `Span<float>` spans the float buffer handed to the callback. The sample's stereo post-mix callback over 4,800 frames saw a 9,600-element span at 48 kHz. **Verified against the package** (the sample's span and sample-rate checks).

#### Callback registration

```csharp
public static void SetTrackStoppedCallback(MixTrack track, MixTrackStoppedHandler? callback);
public static void SetTrackRawCallback(MixTrack track, MixTrackMixHandler? callback);
public static void SetTrackCookedCallback(MixTrack track, MixTrackMixHandler? callback);
public static void SetGroupPostMixCallback(MixGroup group, MixGroupMixHandler? callback);
public static void SetPostMixCallback(MixMixer mixer, MixPostMixHandler? callback);
```

- **Parameters:** `track`, `group`, and `mixer` name the object to attach the callback to. `callback` is the handler, or `null` to unregister.
- **Returns:** None.
- **Behavior:** Each method drains pending callback exceptions, builds a registry key from the native pointer and one of five `CallbackKind` values, allocates a `GCHandle` for a non-null handler, and calls the matching `PInvoke.Set*Callback` with the fixed trampoline and the handle pointer as userdata. When the native setter returns zero, the new handle is freed and `SdlException.FromError` is thrown with the failing entry point name as the context. Otherwise the previous handle for that key is freed and the new one stored. Passing `null` registers a null function pointer and removes the key. Because stopped, raw, and cooked slots are separate keys, one track can hold all three at once.
- **Threading or ordering:** The whole prepare, native set, and commit sequence runs under one `CallbackLock`, so registration from two threads cannot leak a handle.
- **Exceptions:** `SdlException` when the native setter fails, and a pending callback exception from the leading drain.
- **Verified** (`Brutal.Sdl.Mixer/Manual/Libraries/SdlMixer.Callbacks.cs`, `CallbackKind`, `PrepareCallback`, `CommitCallback`, `RollbackCallback`, and the five setters; the sample registers, replaces, and clears a post-mix callback and a track-stopped callback)

The trampolines are `[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]` methods. Each resolves the `GCHandle` from userdata, checks the target type, and invokes the handler. A wrong or dead target pushes `An SDL_mixer <family> callback fired with a dead or foreign GCHandle (its target was not the expected handler); the callback was skipped.` A handler exception pushes `An exception occurred in an SDL_mixer <family> callback.` with the original exception attached. Nothing crosses the native boundary. **Verified** (`Manual/Libraries/SdlMixer.Callbacks.cs`, `DeadHandleMessage`, `TrackStoppedTrampoline`, `TrackMixTrampoline`, `GroupMixTrampoline`, `PostMixTrampoline`).

## Generated bindings

Generator: `Brutal.Sdl.Generate`, recorded in every generated header as `// Generated by Brutal.Sdl.Generate; do not edit by hand.` **Verified** (`Brutal.Sdl.Mixer/Generated/SdlMixer.PInvoke.gen.cs`, file header).

Native source: not named in the generated files. The package declares no version constants, and `MIX_Version` returned `0x2DCE94` at run time, whose encoding the source does not document. **Verified** (`Generated/SdlMixer.Constants.gen.cs`, no version fields; `dotnet run`, the printed version line).

Generated code covers the constants, the two interop structs, the four native callback delegates, the five handle structs, the `PInvoke` wrappers, the ergonomic static wrappers, and the handle instance helpers. Hand-written code covers the native load, the callback bridge, `Quit`, and the exception aggregator. No per-member prose is written for generated declarations. The index and enum appendix carry the complete lists.

| Generated group | Contents | Source |
| --- | --- | --- |
| Constants | `SdlMixer.Constants`, 33 `const` fields: `DurationInfinite = -2`, `DurationUnknown = -1`, and 31 property-name strings in four prefixes, `PropAudio*` (7), `PropMetadata*` (9), `PropMixer*` (1), and `PropPlay*` (14). | **Verified** (`Generated/SdlMixer.Constants.gen.cs`) |
| Structs | `MixStereoGains` (`float left`, `float right`) and `MixPoint3D` (`float x`, `y`, `z`), both `[StructLayout(LayoutKind.Sequential)]`. | **Verified** (`Generated/SdlMixer.Structs.gen.cs`) |
| Unmanaged delegates | `MixTrackStoppedCallback`, `MixTrackMixCallback`, `MixGroupMixCallback`, and `MixPostMixCallback`, each `[UnmanagedFunctionPointer(CallingConvention.Cdecl)]` with a `void* userdata` first parameter and raw pointers for spec, PCM, and the sample count. These are the native shapes the trampolines implement. | **Verified** (`Generated/SdlMixer.Delegates.gen.cs`; `Manual/Libraries/SdlMixer.Callbacks.cs`, trampoline signatures) |
| Handles | Five `[InteropHandle]` `readonly` structs: `MixAudio`, `MixAudioDecoder`, `MixGroup`, `MixMixer`, and `MixTrack`. Each implements `IDisposable`, forwards `Dispose` to one `PInvoke` destructor after an `IsNull()` guard, and exposes an init-only `Pointer` of the generated nested `Handle` type. | **Verified** (`Generated/SdlMixer.Handles.gen.cs`; `Brutal.Interop/IInteropHandle.cs`, `Pointer`) |
| Nested `Handle` types | `MixAudio.Handle`, `MixAudioDecoder.Handle`, `MixGroup.Handle`, `MixMixer.Handle`, and `MixTrack.Handle`, each with a `Value` property, `Deconstruct`, `Equals`, `GetHashCode`, and `ToString`. They exist only in the package assembly and are absent from the checkout. | **Verified** (`docs/tools/compare_types.py`, five package-only nested types; `docs/tools/list_public_members.cs`, the `Handle` members) |
| `PInvoke` | 94 private `[LibraryImport(Dll, EntryPoint = "MIX_...")]` declarations and 94 public wrappers. Every wrapper calls `SdlMixer.TraceLog.Trace()` before the native call. Eleven imports use `CustomStringMarshaller`: `MIX_GetAudioDecoder`, `MIX_LoadAudio`, `MIX_TagTrack`, `MIX_UntagTrack`, `MIX_GetTaggedTracks`, `MIX_PlayTag`, `MIX_StopTag`, `MIX_PauseTag`, `MIX_ResumeTag`, `MIX_SetTagGain`, and `MIX_CreateAudioDecoder`. | **Verified** (`Generated/SdlMixer.PInvoke.gen.cs`, 94 `EntryPoint` attributes and 94 public wrappers) |
| Ergonomic wrappers | 88 `public static` methods on `SdlMixer`, grouped in the table below. | **Verified** (`Generated/Libraries/SdlMixer.Ergonomic.gen.cs`) |
| Handle instance helpers | 77 `public` instance members across the five handles, each forwarding to the matching `SdlMixer` static. | **Verified** (`Generated/SdlMixer.HandleMethods.gen.cs`) |

| Ergonomic group | Members | Count |
| --- | --- | ---: |
| Lifecycle and decoders | `Version`, `Init`, `GetNumAudioDecoders`, `GetAudioDecoder` | 4 |
| Mixer | `CreateMixerDevice`, `CreateMixer`, `DestroyMixer`, `GetMixerProperties`, `GetMixerFormat`, `LockMixer`, `UnlockMixer` | 7 |
| Audio loading | `LoadAudio`, `LoadAudioIO`, `LoadAudioNoCopy`, `LoadAudioWithProperties`, `LoadRawAudio`, `LoadRawAudioIO`, `LoadRawAudioNoCopy`, `CreateSineWaveAudio` | 8 |
| Audio accessors | `GetAudioProperties`, `GetAudioDuration`, `GetAudioFormat`, `DestroyAudio` | 4 |
| Tracks and tags | `CreateTrack`, `DestroyTrack`, `GetTrackProperties`, `GetTrackMixer`, `SetTrackAudio`, `SetTrackAudioStream`, `SetTrackIOStream`, `SetTrackRawIOStream`, `TagTrack`, `UntagTrack`, `GetTrackTags`, `GetTaggedTracks`, `SetTrackPlaybackPosition`, `GetTrackPlaybackPosition`, `GetTrackFadeFrames`, `GetTrackLoops`, `SetTrackLoops`, `GetTrackAudio`, `GetTrackAudioStream`, `GetTrackRemaining`, `TrackMSToFrames`, `TrackFramesToMS` | 22 |
| Conversions | `AudioMSToFrames`, `AudioFramesToMS`, `MSToFrames`, `FramesToMS` | 4 |
| Playback | `PlayTrack`, `PlayTag`, `PlayAudio`, `StopTrack`, `StopAllTracks`, `StopTag`, `PauseTrack`, `PauseAllTracks`, `PauseTag`, `ResumeTrack`, `ResumeAllTracks`, `ResumeTag`, `TrackPlaying`, `TrackPaused` | 14 |
| Gain, frequency, and spatial | `SetMixerGain`, `GetMixerGain`, `SetTrackGain`, `GetTrackGain`, `SetTagGain`, `SetMixerFrequencyRatio`, `GetMixerFrequencyRatio`, `SetTrackFrequencyRatio`, `GetTrackFrequencyRatio`, `SetTrackOutputChannelMap`, `SetTrackStereo`, `SetTrack3DPosition`, `GetTrack3DPosition` | 13 |
| Groups | `CreateGroup`, `DestroyGroup`, `GetGroupProperties`, `GetGroupMixer`, `SetTrackGroup` | 5 |
| Offline output | `Generate` | 1 |
| Audio decoder | `CreateAudioDecoder`, `CreateAudioDecoderIO`, `DestroyAudioDecoder`, `GetAudioDecoderProperties`, `GetAudioDecoderFormat`, `DecodeAudio` | 6 |
| **Total** | | **88** |

| Handle | Instance helpers |
| --- | --- |
| `MixAudio` | `FramesToMS`, `MSToFrames`, `Destroy`, `GetDuration`, `GetFormat`, `GetProperties` |
| `MixAudioDecoder` | `DecodeAudio`, `Destroy`, `GetFormat`, `GetProperties` |
| `MixGroup` | `Destroy`, `GetMixer`, `GetProperties` |
| `MixMixer` | `CreateGroup`, `CreateSineWaveAudio`, `CreateTrack`, `Destroy`, `Generate`, `GetFormat`, `GetFrequencyRatio`, `GetGain`, `GetProperties`, `GetTaggedTracks`, `LoadAudio`, `LoadAudioIO`, `LoadAudioNoCopy`, `LoadRawAudio`, `LoadRawAudioIO`, `LoadRawAudioNoCopy`, `Lock`, `PauseAllTracks`, `PauseTag`, `PlayAudio`, `PlayTag`, `ResumeAllTracks`, `ResumeTag`, `SetFrequencyRatio`, `SetGain`, `SetTagGain`, `StopAllTracks`, `StopTag`, `Unlock` |
| `MixTrack` | `Destroy`, `GetTrack3DPosition`, `GetAudio`, `GetAudioStream`, `GetFadeFrames`, `GetFrequencyRatio`, `GetGain`, `GetLoops`, `GetMixer`, `GetPlaybackPosition`, `GetProperties`, `GetRemaining`, `GetTags`, `Pause`, `Play`, `Resume`, `SetTrack3DPosition`, `SetAudio`, `SetAudioStream`, `SetFrequencyRatio`, `SetGain`, `SetGroup`, `SetIOStream`, `SetLoops`, `SetOutputChannelMap`, `SetPlaybackPosition`, `SetRawIOStream`, `SetStereo`, `Stop`, `Tag`, `FramesToMS`, `MSToFrames`, `Paused`, `Playing`, `Untag` |

Handle `Destroy` guards `IsNull()` and calls the ergonomic static, so it drains pending exceptions. `Dispose` guards `IsNull()` and calls `PInvoke` directly, so it does not drain. Both free the same native object. **Verified** (`Generated/SdlMixer.HandleMethods.gen.cs`, `Destroy` bodies; `Generated/SdlMixer.Handles.gen.cs`, `Dispose` bodies).

Error reporting splits by return kind. Handle-returning factories throw `SdlException` instead of returning a null handle: `CreateMixerDevice`, `CreateMixer`, the eight audio loaders, `CreateTrack`, `CreateGroup`, `CreateAudioDecoder`, and `CreateAudioDecoderIO`. **Verified** (`Generated/Libraries/SdlMixer.Ergonomic.gen.cs`, those members; the sample's decoder failure check). Boolean-returning wrappers throw `SdlException` on a zero result, for example `SetTrackAudio`, `PlayTrack`, `SetTrackLoops`, `SetMixerGain`, and `TagTrack`. **Verified** (`Generated/Libraries/SdlMixer.Ergonomic.gen.cs`, `SetTrackAudio`, `PlayTrack`). Accessors return the native sentinel without throwing: `Generate` returns `-1` on failure, `GetAudioDuration` returns `-1` or `-2` for unknown or infinite audio, `GetMixerProperties`, `GetAudioProperties`, `GetTrackProperties`, and `GetGroupProperties` return `0` on failure, `GetAudioDecoder` returns `null` for an invalid index, and `TrackPlaying` and `TrackPaused` return `false` for errors and for a stopped track alike. **Verified** (`Generated/Libraries/SdlMixer.Ergonomic.gen.cs`, `Generate`, `GetAudioDuration`, `TrackPlaying`; `Generated/SdlMixer.Constants.gen.cs`, the duration constants; the sample's decoder index and duration checks and its `Generate on a device mixer returns -1` check).

Twenty-one of the 88 ergonomic methods do not drain callback exceptions before the native call: `Version`, `Init`, `GetNumAudioDecoders`, `GetAudioDecoder`, `CreateMixerDevice`, `CreateMixer`, `LoadAudioWithProperties`, `GetAudioProperties`, `GetAudioDuration`, `GetAudioFormat`, `DestroyAudio`, `AudioMSToFrames`, `AudioFramesToMS`, `MSToFrames`, `FramesToMS`, `CreateAudioDecoder`, `CreateAudioDecoderIO`, `DestroyAudioDecoder`, `GetAudioDecoderProperties`, `GetAudioDecoderFormat`, and `DecodeAudio`. The other 67 call `ExceptionAggregator.CheckExceptions()` first. **Verified** (`Generated/Libraries/SdlMixer.Ergonomic.gen.cs`, 67 `CheckExceptions` calls)

## Skipped public types

Rows give the reason a type has no entry of its own. The generated groups are described once, above.

| Type | Reason |
| --- | --- |
| `MixAudio`, `MixAudioDecoder`, `MixGroup`, `MixMixer`, `MixTrack` | Generated `[InteropHandle]` handles. Creation, disposal, and the null contract are covered by the [concept page](../concepts/sdl-mixer.md) and the handle instance helpers table. |
| `MixStereoGains`, `MixPoint3D` | Generated interop structs with three or fewer fields, so the structs row lists every field. |
| `MixTrackStoppedCallback`, `MixTrackMixCallback`, `MixGroupMixCallback`, `MixPostMixCallback` | Generated native callback signatures covered by the unmanaged delegates row. |
| `MixTrackStoppedHandler`, `MixTrackMixHandler`, `MixGroupMixHandler`, `MixPostMixHandler` | Hand-written managed delegates covered by the callback delegate table. |
| `SdlMixer`, `SdlMixer.PInvoke` | Partial classes whose hand-written members have entries in this section and whose generated members are covered by the generated bindings tables. |
| `SdlMixer.Constants` | Generated constant container covered by the constants row. |

## Full type index

[`sdl-mixer.index.md`](sdl-mixer.index.md) — generated by `python docs/tools/gen_type_index.py Brutal.Sdl.Mixer --output docs/api/sdl-mixer.index.md --enums-output docs/api/sdl-mixer.enums.md`.

Full enum member list with values: [`sdl-mixer.enums.md`](sdl-mixer.enums.md). The package declares no enums.

## Inferences

| Claim | Evidence | Confidence |
| --- | --- | --- |
| The nested `Handle` structs are produced by the `[InteropHandle]` source generator in `Ahwoo.Brutal.Interop`, not by `Brutal.Sdl.Generate`. | The generated mixer files never declare `Handle`. The handle structs carry `[InteropHandle]`. `Brutal.Interop.SourceGenerators.dll` ships in the interop package's `analyzers/dotnet/cs/`. | high |
