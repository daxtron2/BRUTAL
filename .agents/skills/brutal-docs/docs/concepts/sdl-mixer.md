# SDL_mixer audio mixing

**Subsystem:** `sdl-mixer`
**Libraries:** `Brutal.Sdl.Mixer` (`Brutal.SdlApi.Mixer`)
**Sample:** [`samples/Docs/DocsSdlMixer.cs`](../../samples/Docs/DocsSdlMixer.cs) pinned to `Ahwoo.Brutal.Sdl.Mixer@2026.10.3`

**Verification scope:** both (source and `Ahwoo.Brutal.Sdl.Mixer@2026.10.3`)
**Package differences:** Pinned `Ahwoo.Brutal.Sdl.Mixer@2026.10.3`: raw package 23 public types; comparison reports 18 checkout types and five package-only nested `[InteropHandle]`-generated `Handle` structs, one per handle type. No checkout type is absent from the package, there are no kind mismatches, and the package declares no enums.

## Purpose

`Brutal.Sdl.Mixer` binds SDL_mixer 3, the audio playback and mixing layer built on SDL3. The package adds what `Brutal.Sdl` does not provide: decoded audio buffers, one mixer per output, tracks that feed the mixer, groups that post-process track sets, and an on-demand decoder. **Verified** (`Brutal.Sdl.Mixer/Generated/Libraries/SdlMixer.Ergonomic.gen.cs`, `CreateMixer`, `CreateTrack`, `CreateGroup`, `CreateAudioDecoder`; `Brutal.Sdl/Manual/` contains no mixer file).

The package targets `net10.0` and depends on `Ahwoo.BRUTAL.Sdl@2026.10.3`, `Ahwoo.BRUTAL.Sdl.Mixer.Native@2026.10.3`, `Ahwoo.BRUTAL.Core@2026.10.4`, `Ahwoo.BRUTAL.Interop@2026.10.2`, and `Ahwoo.BRUTAL.Logging@2026.10.3`. **Verified** (`ahwoo.brutal.sdl.mixer.nuspec`, dependency group).

The whole surface lives in one namespace, `Brutal.SdlApi.Mixer`, on one static partial class `SdlMixer`, seven public structs, and eight delegates. **Verified** (`Brutal.Sdl.Mixer/GlobalUsings.cs`; `docs/api/sdl-mixer.index.md`, 18 types in `Brutal.SdlApi.Mixer`).

Two layers exist. Generated code under `Brutal.Sdl.Mixer/Generated/` holds 33 constants, two interop structs, four unmanaged delegates, five handle structs, 94 `PInvoke` imports with 94 public wrappers, 88 ergonomic static methods, and 77 handle instance methods. Hand-written code under `Brutal.Sdl.Mixer/Manual/` holds the native load, the callback bridge, `Quit`, and the exception aggregator. **Verified** (`Brutal.Sdl.Mixer/Generated/` and `Brutal.Sdl.Mixer/Manual/` file sets and declaration counts listed in [`sdl-mixer API`](../api/sdl-mixer.md)).

A mixer either opens an SDL audio device and mixes on SDL's audio thread, or is created without a device and produces output only when `Generate` is called. The sample creates both kinds, and `Generate` refuses the device mixer. **Verified against the package** for both creation paths and for the offline output (the sample's `CreateMixer returns a non-null handle`, `CreateMixerDevice returns a non-null handle`, `Generate on a device mixer returns -1`, and `Generate returns mixed bytes while a track plays` checks). The audio-thread half is **Unverified** (the `MIX_CreateMixer` and `MIX_Generate` doc comments; no check observes a device mixer mixing on SDL's audio thread).

The sample builds and runs against `Ahwoo.Brutal.Sdl.Mixer@2026.10.3`. Before `MIX_Init` it checked that the decoder count reports `-1` and that no decoder name is available, then initialized the library and found nine audio decoders. It created a device-less F32 stereo 48 kHz mixer, made sine-wave audio and loaded a generated WAV, played a tagged track, tagged it twice and cleared both tags with a null untag, paused, resumed and stopped it, locked the mixer, fired a post-mix and a track-stopped callback, captured a callback exception, opened a mixer on SDL's dummy audio driver, confirmed `Generate` returns `-1` for that device mixer, and quit. Every check passed. **Verified against the package** (`dotnet run samples/Docs/DocsSdlMixer.cs`, exit 0, `ALL CHECKS PASSED`, Windows 10.0.26200). The run verifies package behavior, not checkout behavior, because the checkout has no project files. **Verified** (no `.sln` or `.csproj` in the repository root).

## Key types

Every type in this table is in `Brutal.SdlApi.Mixer`.

| Type | Role | Evidence |
| --- | --- | --- |
| `SdlMixer` | Static root. Holds the import name `Dll`, the `SdlMixer` log category, the callback exception aggregator, every ergonomic wrapper, the callback registration methods, `Quit`, and `ThrowPendingCallbackExceptions`. | **Verified** (`Brutal.Sdl.Mixer/SdlMixer.cs`, `Dll`, `TraceLog`, `ExceptionAggregator`, `ThrowPendingCallbackExceptions`; `Manual/Libraries/SdlMixer.Init.cs`, `Quit`; `Manual/Libraries/SdlMixer.Callbacks.cs`; `Generated/Libraries/SdlMixer.Ergonomic.gen.cs`) |
| `SdlMixer.PInvoke` | Partial class with the native library resolver and one private `[LibraryImport]` plus one public wrapper per `MIX_` entry point. | **Verified** (`Brutal.Sdl.Mixer/Generated/SdlMixer.PInvoke.gen.cs`, 94 entries; `Brutal.Sdl.Mixer/SdlMixer.cs`, the resolver) |
| `SdlMixer.Constants` | 33 constants: `DurationInfinite = -2`, `DurationUnknown = -1`, and 31 `SDL_mixer.*` property-name strings for audio load, play, metadata, mixer, and decoder properties. | **Verified** (`Brutal.Sdl.Mixer/Generated/SdlMixer.Constants.gen.cs`) |
| `MixMixer` | Mixer handle. Creates tracks and groups, loads audio, plays and stops by tag, sets gain and frequency ratio, locks, and generates output offline. | **Verified** (`Brutal.Sdl.Mixer/Generated/SdlMixer.HandleMethods.gen.cs`, `MixMixer`) |
| `MixTrack` | One mixer input. Carries audio or a stream, a group, loops, gain, frequency ratio, playback position, 3D position, and tags. | **Verified** (`Brutal.Sdl.Mixer/Generated/SdlMixer.HandleMethods.gen.cs`, `MixTrack`) |
| `MixGroup` | Post-processing group for a set of tracks. | **Verified** (`Brutal.Sdl.Mixer/Generated/SdlMixer.HandleMethods.gen.cs`, `MixGroup`) |
| `MixAudio` | Decoded or generated audio data that any mixer can play. Carries duration, format, and properties. | **Verified** (`Brutal.Sdl.Mixer/Generated/SdlMixer.HandleMethods.gen.cs`, `MixAudio`) |
| `MixAudioDecoder` | On-demand decoder that emits PCM in a requested format. | **Verified** (`Brutal.Sdl.Mixer/Generated/SdlMixer.HandleMethods.gen.cs`, `MixAudioDecoder`) |
| `MixStereoGains`, `MixPoint3D` | Sequential structs of two and three `float` fields. | **Verified** (`Brutal.Sdl.Mixer/Generated/SdlMixer.Structs.gen.cs`) |
| `MixTrackStoppedCallback`, `MixTrackMixCallback`, `MixGroupMixCallback`, `MixPostMixCallback` | Generated `[UnmanagedFunctionPointer(CallingConvention.Cdecl)]` native callback signatures. | **Verified** (`Brutal.Sdl.Mixer/Generated/SdlMixer.Delegates.gen.cs`) |
| `MixTrackStoppedHandler`, `MixTrackMixHandler`, `MixGroupMixHandler`, `MixPostMixHandler` | Hand-written managed delegates the callback bridge stores in `GCHandle`s. The mix handlers receive `in SdlAudioSpec` and `Span<float>`. | **Verified** (`Brutal.Sdl.Mixer/Manual/Libraries/SdlMixer.Callbacks.cs`, the four `public delegate` declarations) |
| `MixAudio.Handle`, `MixAudioDecoder.Handle`, `MixGroup.Handle`, `MixMixer.Handle`, `MixTrack.Handle` | Nested value types present only in the package assembly. They are absent from the checkout. | **Verified** (`docs/tools/compare_types.py`, five package-only nested types) |

## Lifecycle

1. Touch any `SdlMixer` member. The `PInvoke` static constructor calls `Sdl.PInvoke.GetVersion()` first, so the core resolver loads SDL3 before the mixer resolver is installed, then calls `NativeLibrary.SetDllImportResolver` for the `Brutal.Sdl.Mixer` assembly. **Verified** (`Brutal.Sdl.Mixer/SdlMixer.cs`, `PInvoke` static constructor).
2. The resolver answers only the import name `SDL3_mixer`. It caches the first loaded handle under a lock and tries Windows `SDL3_mixer.dll` then `SDL3_mixer`, macOS `libSDL3_mixer.dylib` then `SDL3_mixer`, and other platforms `libSDL3_mixer.so.0`, `libSDL3_mixer.so`, then `SDL3_mixer`. Every failed candidate contributes its OS error text to a final `DllNotFoundException`. **Verified** (`Brutal.Sdl.Mixer/SdlMixer.cs`, `Resolve`, `Candidates`, `_nativeHandle`, `ResolveLock`).
3. Call `SdlMixer.Init()`. It forwards to `MIX_Init` and throws `SdlException` with the `SDL_GetError` text when the native call returns zero. There is no idempotence guard. **Verified** (`Generated/Libraries/SdlMixer.Ergonomic.gen.cs`, `Init`; `SdlMixer.cs`, `TraceLog`; the sample calls it once).
4. Optionally enumerate decoders with `GetNumAudioDecoders()` and `GetAudioDecoder(index)`. The table exists only while the library is initialized: before `MIX_Init` the count reports `-1` and no name is available. The names are owned by SDL_mixer. The sample saw 9 decoders, `WAV` at index 0, and a null name at index 9. **Verified against the package** (`dotnet run`; the sample's `audio decoders are not enumerable before Init`, `no decoder name is available before Init`, and `decoder index past the end is null` checks; `Generated/SdlMixer.PInvoke.gen.cs`, `_GetAudioDecoder` uses `CustomStringMarshaller` and returns `string?`).
5. Create a mixer with `CreateMixerDevice(devid, spec)` to open an audio device, or `CreateMixer(spec)` for a device-less mixer. Both throw `SdlException` instead of returning a null handle, and both accept a null `spec`. **Verified** (`Generated/Libraries/SdlMixer.Ergonomic.gen.cs`, `CreateMixerDevice`, `CreateMixer`).
6. Acquire audio with `LoadAudio(path, predecode)`, `LoadAudioIO`, `LoadAudioNoCopy`, `LoadAudioWithProperties`, `LoadRawAudio`, `LoadRawAudioIO`, `LoadRawAudioNoCopy`, or `CreateSineWaveAudio`. Every one throws `SdlException` on a null result. **Verified** (`Generated/Libraries/SdlMixer.Ergonomic.gen.cs`, those members).
7. Create a track with `CreateTrack(mixer)` or a group with `CreateGroup(mixer)`. Attach audio with `SetTrackAudio`, or a stream with `SetTrackAudioStream` or `SetTrackIOStream`. Set loops, gain, frequency ratio, 3D position, group, and tags. **Verified** (`Generated/Libraries/SdlMixer.Ergonomic.gen.cs`, `CreateTrack`, `CreateGroup`, `SetTrackAudio`, `SetTrackLoops`, `SetTrackGain`, `SetTrack3DPosition`, `SetTrackGroup`, `TagTrack`).
8. Start playback with `PlayTrack(track, options)`, `PlayTag(mixer, tag, options)`, or `PlayAudio(mixer, audio)`. A device mixer mixes on its own, and `Generate` refuses it. A device-less mixer produces audio only from `Generate(mixer, buffer, byteCount)`, which returns the bytes of real audio and appends silence to fill the buffer. **Verified** (`Generated/Libraries/SdlMixer.Ergonomic.gen.cs`, `PlayTrack`, `PlayTag`, `PlayAudio`, `Generate`; the sample saw `Generate` return 0 with nothing playing and a positive byte count while a track played, and return `-1` for a device mixer).
9. Register callbacks with `SetTrackStoppedCallback`, `SetTrackRawCallback`, `SetTrackCookedCallback`, `SetGroupPostMixCallback`, or `SetPostMixCallback`. Each call allocates a `GCHandle` for the delegate, passes the trampoline and the handle pointer as userdata, and rolls the handle back if the native setter fails. **Verified** (`Manual/Libraries/SdlMixer.Callbacks.cs`, `PrepareCallback`, `CommitCallback`, `RollbackCallback`, and the five setters).
10. Call `ThrowPendingCallbackExceptions()` from the frame loop when no mixer, track, or group call is made. It throws the single captured `SdlCallbackException`, or an `AggregateException` when more than one exception is pending or entries were dropped. **Verified** (`Brutal.Sdl.Mixer/SdlMixer.cs`, `ThrowPendingCallbackExceptions`; `Manual/ExceptionAggregator.cs`, `CheckExceptions`; the sample catches `SdlCallbackException` after a throwing post-mix callback).
11. Destroy handles in reverse creation order with `Destroy` or `Dispose`. Destroying a mixer also destroys its tracks and groups. `MIX_Audio` objects outlive their mixer. **Unverified** (the `MIX_DestroyMixer` doc comment; the sample destroys the track and both audio handles before the mixer, so it does not test either claim).
12. Call `SdlMixer.Quit()`. It calls `MIX_Quit`, then frees every callback `GCHandle`, then discards pending callback exceptions. **Verified** (`Manual/Libraries/SdlMixer.Init.cs`, `Quit`; `Manual/Libraries/SdlMixer.Callbacks.cs`, `ClearCallbacks`; `Manual/ExceptionAggregator.cs`, `Clear`).

The sample follows steps 1, 3, 4, 5, 6, 7, 8, 9, 10, 11, and 12, and confirms `Version()` still answers after `Quit`. **Verified against the package** (`samples/Docs/DocsSdlMixer.cs`; `dotnet run` output).

## Interactions

| Direction | Detail | Source |
| --- | --- | --- |
| Uses [sdl](sdl.md) | Imports `Brutal.SdlApi` for `SdlAudioSpec`, `SdlAudioStream`, `SdlException`, `Sdl.PInvoke.Free`, and `CustomStringMarshaller`. Every handle-returning call that takes or returns a stream or spec uses those core types. | **Verified** (`Brutal.Sdl.Mixer/GlobalUsings.cs`, `global using Brutal.SdlApi;`; `Generated/SdlMixer.Ergonomic.gen.cs`, `SetTrackAudioStream`, `GetTrackAudioStream`, `GetTrackTags`; `Generated/SdlMixer.PInvoke.gen.cs`, `CustomStringMarshaller`) |
| Uses [interop](interop.md) | The five handles are `readonly` structs with `[InteropHandle]`, an init-only `Pointer` of the generated `Handle` type, `IsNull()`, and `IDisposable.Dispose`. `Pointer.Value` is the raw `nint`. | **Verified** (`Generated/SdlMixer.Handles.gen.cs`; `Brutal.Interop/IInteropHandle.cs`, `Pointer`; `Manual/Libraries/SdlMixer.Callbacks.cs`, `track.Pointer.Value`) |
| Uses [logging](logging.md) | `TraceLog` is `LogCategory.Make("SdlMixer")`, every generated wrapper calls `TraceLog.Trace()` before the native call, and `ExceptionAggregator.Push` logs each captured callback exception at error level. | **Verified** (`Brutal.Sdl.Mixer/SdlMixer.cs`, `TraceLog`; `Generated/SdlMixer.PInvoke.gen.cs`, `_Version` wrapper; `Manual/ExceptionAggregator.cs`, `Push`) |
| Counterpart of [fmod](fmod.md) | Both play decoded audio. FMOD binds a separate audio engine with its own system, sound, channel, and DSP objects. SDL_mixer mixes through SDL's audio subsystem and shares SDL's handles and error text. | **Verified** (`Brutal.Sdl.Mixer/Generated/`, `MIX_` entry points; `Brutal.Fmod/FmodCoreApi/Generated/Libraries/Fmod.FmodSystem.gen.cs`, `Fmod.Sound.gen.cs`, `Fmod.Channel.gen.cs`, `Fmod.Dsp.gen.cs`) |
| Follows [sdl](sdl.md) native load | The mixer resolver loads `SDL3_mixer` only after a core call has forced `SDL3` to load. | **Verified** (`Brutal.Sdl.Mixer/SdlMixer.cs`, `Sdl.PInvoke.GetVersion()` in the static constructor). The reason, that SDL_mixer links against SDL3, is **Unverified** (the comment above `_nativeHandle`). |

## Related pages

- [sdl](sdl.md)
- [interop](interop.md)
- [logging](logging.md)
- [fmod](fmod.md)
- [sdl-mixer API](../api/sdl-mixer.md)
- [sdl-mixer type index](../api/sdl-mixer.index.md)
- [sdl-mixer enum members](../api/sdl-mixer.enums.md)

## Constraints and gotchas

- `GetAudioDuration` returns sample frames, not milliseconds. A 100 ms sine at 48 kHz reported 4,800, and the sample asserts that value. Use `FramesToMS` to convert. **Verified against the package** (`dotnet run`; `Generated/Libraries/SdlMixer.Ergonomic.gen.cs`, `GetAudioDuration` doc comment).
- `Constants.DurationUnknown` is `-1` and `Constants.DurationInfinite` is `-2`. An infinite sine wave reported `DurationInfinite`. **Verified** (`Generated/SdlMixer.Constants.gen.cs`; the sample's `infinite sine reports DurationInfinite` check).
- `CreateSineWaveAudio` produces mono `F32le` audio at the mixer sample rate, even when the mixer has two channels. The sample reads back format `F32le`, 1 channel, 48 kHz from a stereo mixer. **Verified against the package** (`dotnet run`).
- `GetTrackAudio` does not report sine-wave audio. After `SetTrackAudio` with a `CreateSineWaveAudio` handle the call returned a null handle while the track played, and it returned the loaded handle after `SetTrackAudio` with a WAV `MixAudio`. **Verified against the package** (the sample's two `GetTrackAudio` checks).
- `GetAudioStream` and `GetTrackAudioStream` return null for a track fed by `SetTrackAudio`, and a fresh track reports null from both accessors. **Verified against the package** (the sample's `a fresh track has no audio`, `a fresh track has no audio stream`, and `an audio input is not an audio stream` checks).
- `Generate` returns the bytes of real audio, `0` when every playing track has finished, and `-1` on failure. It always fills the whole buffer. **Verified** (`Generated/Libraries/SdlMixer.Ergonomic.gen.cs`, `Generate`; the sample's `returns 0` and `mixed bytes` checks).
- `Generate` cannot be used with a mixer from `CreateMixerDevice`: it returns `-1` and reports an `SDL_GetError` naming `MIX_Generate`. The sample opens a mixer on SDL's dummy audio driver, which needs no sound card, and asserts both the `-1` and the error text. **Verified against the package** (`dotnet run`; the sample's `Generate on a device mixer returns -1` and `Generate on a device mixer reports the device rejection` checks; `Generated/Libraries/SdlMixer.Ergonomic.gen.cs`, `Generate` doc comment).
- A device-less mixer needs no audio device, and the sample runs on a machine-independent path with `CreateMixer` plus `Generate`. The device-mixer check sets `Sdl.Constants.HintAudioDriver` to `dummy` at override priority first, so it needs no sound card either. **Verified against the package** (`dotnet run`, exit 0; the sample's `the dummy audio driver hint is accepted` and `Generate on a device mixer returns -1` checks).
- `MixMixer.Dispose` calls `PInvoke.DestroyMixer` directly, while `MixMixer.Destroy` calls `SdlMixer.DestroyMixer`, which drains pending callback exceptions first. Both free the same native object. Calling both, or calling either on a copy, frees it twice. **Verified** (`Generated/SdlMixer.Handles.gen.cs`, `MixMixer.Dispose`; `Generated/SdlMixer.HandleMethods.gen.cs`, `MixMixer.Destroy`; `Generated/Libraries/SdlMixer.Ergonomic.gen.cs`, `DestroyMixer`).
- `Destroy` on a track, group, audio, or decoder leaves the caller's struct copy unchanged, so `IsNull()` still reports false afterwards, as the sample asserts. Free each handle exactly once. **Verified against the package** (the sample's `Destroy leaves the caller's copy non-null` check; `Generated/SdlMixer.HandleMethods.gen.cs`, `Destroy` bodies).
- `Dispose` on a default handle is a no-op because every `Dispose` returns early on `IsNull()`. **Verified** (`Generated/SdlMixer.Handles.gen.cs`; the sample's `Dispose on default handles is a no-op` check).
- Most ergonomic methods call `ExceptionAggregator.CheckExceptions()` before the native call, so a captured callback exception surfaces on the next mixer, track, or group call. Twenty-one methods do not: `Version`, `Init`, `GetNumAudioDecoders`, `GetAudioDecoder`, `CreateMixerDevice`, `CreateMixer`, `LoadAudioWithProperties`, `GetAudioProperties`, `GetAudioDuration`, `GetAudioFormat`, `DestroyAudio`, `AudioMSToFrames`, `AudioFramesToMS`, `MSToFrames`, `FramesToMS`, `CreateAudioDecoder`, `CreateAudioDecoderIO`, `DestroyAudioDecoder`, `GetAudioDecoderProperties`, `GetAudioDecoderFormat`, and `DecodeAudio`. **Verified** (`Generated/Libraries/SdlMixer.Ergonomic.gen.cs`, 67 `CheckExceptions` calls across 88 methods).
- A callback exception never unwinds across native code. The trampoline catches it, wraps it in `SdlCallbackException`, logs it, and stores up to 16 entries. The next drain throws the single exception, or an `AggregateException` naming the count and any dropped entries. **Verified** (`Manual/ExceptionAggregator.cs`, `MaxRetained`, `Push`, `CheckExceptions`; the sample's captured exception message is `An exception occurred in an SDL_mixer post-mix callback.`).
- A callback that fires with a dead or foreign `GCHandle` is skipped and pushed to the aggregator with a fixed message instead of crashing the audio thread. **Verified** (`Manual/Libraries/SdlMixer.Callbacks.cs`, `DeadHandleMessage`, each trampoline).
- Each object holds at most one callback per kind, and the kinds are tracked separately, so a track can carry stopped, raw, and cooked callbacks at once. Registering again replaces the delegate and frees the old handle only after the native setter succeeds. **Verified** (`Manual/Libraries/SdlMixer.Callbacks.cs`, `CallbackKind`, `CommitCallback`, `RollbackCallback`).
- Every `Set*Callback` method drains pending exceptions before registering. Passing `null` unregisters and frees the handle. **Verified** (`Manual/Libraries/SdlMixer.Callbacks.cs`, the five setters; the sample's `clearing the post-mix callback` check).
- The callback registry is keyed by native object pointer and callback kind, and is guarded by a lock because SDL_mixer permits registration from any thread. **Verified** (`Manual/Libraries/SdlMixer.Callbacks.cs`, `Callbacks`, `CallbackLock`). The native thread-safety claim itself is **Unverified** (`Manual/Libraries/SdlMixer.Callbacks.cs`, the registry comment).
- A mix callback receives a `Span<float>` over the whole float buffer. For a stereo mixer over 4,800 frames the post-mix callback saw a 9,600-element span at 48 kHz. **Verified against the package** (the sample's span checks).
- `GetTrackTags` and `GetTaggedTracks` copy an `SDL_malloc` buffer and free it with `Sdl.PInvoke.Free` in a `finally`. `GetTaggedTracks` elements are borrowed handles, so do not dispose them. **Verified** (`Generated/Libraries/SdlMixer.Ergonomic.gen.cs`, `GetTrackTags`, `GetTaggedTracks`, and their generated remarks).
- `GetTrackTags` returns an empty array for a track with no tags, and `GetTaggedTracks` returns an empty array for an unknown tag. Both are asserted by the sample. **Verified against the package** (`dotnet run`).
- `UntagTrack` removes every tag when the tag is `null`, even though the managed parameter is declared `string tag`: the custom marshaller turns a null `string` into a null pointer, so `null!` reaches the native call. The sample tags one track twice, untags with `null!`, and finds no tags on the track and no tracks under either tag. **Verified against the package** (`dotnet run`; the sample's `UntagTrack with a null tag clears every tag` and `a null untag removes the track from every tag list` checks; `Generated/Libraries/SdlMixer.Ergonomic.gen.cs`, `UntagTrack` doc comment; `Generated/SdlMixer.PInvoke.gen.cs`, `_UntagTrack` marshaller).
- `LoadAudio` takes a non-nullable `string path` that `CustomStringMarshaller` sends as UTF-8. **Verified** (`Generated/SdlMixer.PInvoke.gen.cs`, `_LoadAudio`). A missing file makes the audio factories throw `SdlException` carrying the native error text. **Verified against the package** (the sample's `CreateAudioDecoder` failure prints `MIX_CreateAudioDecoder failed: Couldn't open ...`).
- `LoadAudioNoCopy` and `LoadRawAudioNoCopy` can take ownership of the caller buffer when `free_when_done` is true, and the buffer is then released with `SDL_free`. **Unverified** (`Generated/Libraries/SdlMixer.Ergonomic.gen.cs`, `LoadAudioNoCopy` doc comment).
- `PlayTrack` and `PlayTag` take a `uint options` properties ID and accept zero. The play property names are `SdlMixer.Constants.PropPlay*`. **Verified** (`Generated/Libraries/SdlMixer.Ergonomic.gen.cs`, `PlayTrack`; `Generated/SdlMixer.Constants.gen.cs`, the 14 `PropPlay*` constants; the sample passes `0`).
- `SetTrackLoops(track, 0)` disables looping and `-1` loops forever. The sample round-trips `0`. **Verified** (`Generated/Libraries/SdlMixer.Ergonomic.gen.cs`, `SetTrackLoops` doc comment; the sample's `SetTrackLoops/GetTrackLoops round trip` check).
- `MixAudio`, `MixTrack`, `MixGroup`, `MixMixer`, and `MixAudioDecoder` are `readonly` structs. Comparing them compares the generated `Handle`, and the raw pointer is `Pointer.Value`. **Verified** (`Generated/SdlMixer.Handles.gen.cs`; `Brutal.Interop/IInteropHandle.cs`, `Pointer`; the sample's pointer comparisons).
- The package carries no enums. Audio format and spec types come from core `Brutal.SdlApi`: `SdlAudioFormat`, `SdlAudioSpec`, and `SdlAudioStream`. **Verified** (`docs/api/sdl-mixer.enums.md`, `None`; `GlobalUsings.cs`; `Generated/SdlMixer.Ergonomic.gen.cs`, `SdlAudioSpec*` parameters).
- The managed package is enough for a run. `Ahwoo.Brutal.Sdl.Mixer@2026.10.3` pulls `Ahwoo.Brutal.Sdl.Mixer.Native` transitively, which carries `runtimes/win-x64/native/SDL3_mixer.dll`. `SDL3.dll` arrives from `Ahwoo.Brutal.Sdl.Native` through the core `Brutal.Sdl` dependency. The sample's output directory received both DLLs and the run loaded them. **Verified** (native package layout, sample build output, `dotnet run`, nuspec dependency entry).
- If the native library is missing, the first `SdlMixer` call throws `DllNotFoundException` and the sample prints `SKIPPED: ...` and exits 0. **Verified** (running the built sample with every `SDL3_mixer.dll` removed printed the skip line and exited 0).
- Decoders are enumerable only while the mixer is initialized. Before `MIX_Init`, `GetNumAudioDecoders` returns `-1` and `GetAudioDecoder(0)` returns `null`; after `MIX_Quit` the count returns to `-1`. The sample asserts all three. **Verified against the package** (`dotnet run`; the sample's `audio decoders are not enumerable before Init`, `no decoder name is available before Init`, `at least one audio decoder`, and `audio decoders are not enumerable after Quit` checks; `Generated/Libraries/SdlMixer.Ergonomic.gen.cs`, `GetNumAudioDecoders` doc comment).

## Minimal example

```csharp
static unsafe MixMixer CreateMixer(SdlAudioSpec spec) => SdlMixer.CreateMixer(&spec);

static unsafe int Generate(MixMixer mixer, byte[] buffer)
{
    fixed (byte* pcm = buffer)
        return mixer.Generate(pcm, buffer.Length);
}

// --- in the program body ---

SdlMixer.Init();

var spec = new SdlAudioSpec { format = SdlAudioFormat.F32le, channels = 2, freq = 48_000 };
var mixer = CreateMixer(spec);

var audio = SdlMixer.CreateSineWaveAudio(mixer, 440, 0.5f, 100);
var track = mixer.CreateTrack();
track.SetAudio(audio);
track.Tag("sfx");
track.Play(0);

var buffer = new byte[4_800 * 8];
Generate(mixer, buffer);

track.Destroy();
audio.Dispose();
mixer.Destroy();
SdlMixer.Quit();
```

The full sample also probes the decoders before `Init` and after `Quit`, loads a generated WAV file, checks the tag registry (including a null untag that clears every tag), gain and frequency properties, pause, resume and stop, mixer lock and unlock, registers post-mix and track-stopped callbacks, captures a throwing callback, opens a mixer on SDL's dummy audio driver and confirms `Generate` refuses it, and asserts the handle and decoder behavior described above: [`samples/Docs/DocsSdlMixer.cs`](../../samples/Docs/DocsSdlMixer.cs). **Verified against the package** (`dotnet build` and `dotnet run`, exit 0).

## Inferences

| Claim | Evidence | Confidence |
| --- | --- | --- |
| The resolver candidates and the callback path behave the same on macOS and Linux as on the observed Windows run. The only OS-dependent managed code is `Candidates()`. | `Brutal.Sdl.Mixer/SdlMixer.cs`, `Candidates`. All other wrappers call the same `MIX_` entry points. Only Windows was run. | medium |
| The five package-only nested `Handle` structs come from the `[InteropHandle]` source generator shipped in `Ahwoo.Brutal.Interop`, not from `Brutal.Sdl.Generate`. | The checkout handles carry `[InteropHandle]` and no `Handle` declaration. The generator assembly `Brutal.Interop.SourceGenerators.dll` is in the interop package's `analyzers/dotnet/cs/`. | high |
| `GetAudioDuration` reporting 4,800 for a 100 ms sine will report frame counts for any mixer rate, because the accessor forwards the native value unchanged. | `GetAudioDuration` is a direct expression-bodied forward. The sample's conversion checks agree at 48 kHz, and other rates were not run. | medium |
