# OpenAL audio

**Subsystem:** `openal`
**Libraries:** `Brutal.OpenAl` (`Brutal.OpenAlApi`)
**Sample:** [`samples/Docs/DocsOpenAl.cs`](../../samples/Docs/DocsOpenAl.cs) pinned to `Ahwoo.Brutal.OpenAl@2026.10.3`

**Verification scope:** both (source and `Ahwoo.Brutal.OpenAl@2026.10.3`)
**Package differences:** Pinned `Ahwoo.Brutal.OpenAl@2026.10.3`: the package adds three public nested `Handle` structs under `AlcDevice`, `AlcContext`, and `AlcCaptureDevice`, emitted by the `[InteropHandle]` generator at build time. The checkout has no project files to build them. No checkout type is missing from the package.

## Purpose

`Brutal.OpenAl` binds OpenAL Soft and wraps its object model in typed C# values. The generated layer supplies the `al*` and `alc*` entry points, every `AL_*`/`ALC_*` constant, the enum types, and keyed parameter properties. The hand-written layer supplies device and context lifetimes, buffer and source handles with commands, EFX effect and slot wrappers, the two error latches, debug output, capture, loopback rendering, and managed callback bridges. **Verified** (`Brutal.OpenAl/Generated/`, `Brutal.OpenAl/Manual/`).

The native library is loaded by a `[ModuleInitializer]` resolver that maps the logical name `openal` to `OpenAL32.dll` on Windows, `libopenal.so.1` on Linux, and `libopenal.1.dylib` on macOS. Resolution uses the assembly directory, and the pinned package carries `OpenAL32.dll` under `runtimes/win-x64/native`. **Verified** (`Brutal.OpenAl/Manual/NativeLoader.cs`, `Register`, `Resolve`; `Ahwoo.Brutal.OpenAl.Native@2026.10.3`, `runtimes/win-x64/native/OpenAL32.dll`).

Two handle layers exist. `Device`, `Context`, `CaptureDevice`, and `LoopbackDevice` are classes that own a native handle and implement `IDisposable`. `AlBuffer`, `AlSource`, `AlEffect`, `AlFilter`, and `AlAuxiliaryEffectSlot` are readonly structs that hold only an OpenAL name. **Verified** (`Brutal.OpenAl/Manual/Device.cs`, `Device`; `Brutal.OpenAl/Generated/Al/AlBuffer.ObjectName.gen.cs`, `AlBuffer`).

The sample built and ran against the pinned packages on Windows with openal-soft 1.25.2. It printed `device specifier: OpenAL Soft`, `AL_VERSION: 1.1 ALSOFT 1.25.2`, `AL_RENDERER: OpenAL Soft`, 18 ALC extensions, 49 AL extensions, `EFX version: 1.0, max sends: 4`, and `all openal checks passed`, exit code 0. Behavior confirmed by that run is verified against the packages, not against this checkout. **Verified** (`dotnet build samples/Docs/DocsOpenAl.cs`, `dotnet run samples/Docs/DocsOpenAl.cs`, exit 0).

## Key types

| Type | Namespace | Role | Evidence |
| --- | --- | --- | --- |
| `Al` | `Brutal.OpenAlApi` | Static context-wide API. Object factories, bulk source commands, global state, error latch, extensions, events. | **Verified** (`Brutal.OpenAl/Manual/Al.Wrapper.cs`, `Al`) |
| `Al.Listener` | `Brutal.OpenAlApi` | Listener gain, position, velocity, orientation, and meters-per-unit. | **Verified** (`Brutal.OpenAl/Generated/Al/Al.Listener.Properties.gen.cs`, `Listener`) |
| `Alc` | `Brutal.OpenAlApi` | Static device API. `OpenDevice`, device enumeration, extension queries, global error. | **Verified** (`Brutal.OpenAl/Manual/Alc.Wrapper.cs`, `Alc`) |
| `Device` | `Brutal.OpenAlApi` | Owns `ALCdevice*`. Device strings, versions, attributes, HRTF, clock, reset/reopen, close. | **Verified** (`Brutal.OpenAl/Manual/Device.cs`, `Device`) |
| `Context` | `Brutal.OpenAlApi` | Owns `ALCcontext*`. Current/thread-current state, processing, disposal. | **Verified** (`Brutal.OpenAl/Manual/Context.cs`, `Context`) |
| `Efx` | `Brutal.OpenAlApi` | Device-scoped EFX versions, send count, typed effect/filter/slot factories. | **Verified** (`Brutal.OpenAl/Manual/Efx.cs`, `Efx`) |
| `AlBuffer` | `Brutal.OpenAlApi` | Buffer name, sample upload, metadata queries, optional sample callback. | **Verified** (`Brutal.OpenAl/Generated/Al/AlBuffer.ObjectName.gen.cs`, `AlBuffer`) |
| `AlSource` | `Brutal.OpenAlApi` | Source name, playback verbs, 41 property accessors, queue and send helpers. | **Verified** (`Brutal.OpenAl/Generated/Al/AlSource.Properties.gen.cs`, `AlSource`) |
| `AlEffect`, `AlFilter`, `AlAuxiliaryEffectSlot` | `Brutal.OpenAlApi` | EFX object names. A slot loads one effect and exposes gain, auto-send, and target-slot settings. | **Verified** (`Brutal.OpenAl/Generated/Al/AlEffect.ObjectName.gen.cs`, `AlEffect`; `Brutal.OpenAl/Manual/AlAuxiliaryEffectSlot.cs`, `Load`) |
| `ReverbEffect` | `Brutal.OpenAlApi` | Typed EFX wrapper. One of 18 generated wrappers with parameter properties and checked conversions. | **Verified** (`Brutal.OpenAl/Generated/Al/Efx/ReverbEffect.gen.cs`, `ReverbEffect`; `Brutal.OpenAl/Generated/Al/Efx/Efx.Creates.gen.cs`, `CreateReverb`) |
| `CaptureDevice` | `Brutal.OpenAlApi` | Owns a capture device. Start, stop, sample read with a frame-size bound. | **Verified** (`Brutal.OpenAl/Manual/CaptureDevice.cs`, `CaptureDevice`) |
| `LoopbackDevice` | `Brutal.OpenAlApi` | Offscreen device. Reports render-format support and renders frames to caller memory. | **Verified** (`Brutal.OpenAl/Manual/LoopbackDevice.cs`, `LoopbackDevice`) |
| `AlDebug` | `Brutal.OpenAlApi` | Debug output callback, message log, groups, and object labels. | **Verified** (`Brutal.OpenAl/Manual/AlDebug.cs`, `AlDebug`) |
| `AlException`, `AlcException`, `AlExtensionException` | `Brutal.OpenAlApi` | Typed failures carrying `AlError`, `AlcError`, or a missing entry-point name. | **Verified** (`Brutal.OpenAl/Manual/Errors.cs`, `AlException`; `Brutal.OpenAl/Manual/Extensions.cs`, `AlExtensionException`) |

The 70 enum types carry the native constant values. Their members are in the [enum appendix](../api/openal.enums.md). **Verified** (`docs/api/openal.enums.md`).

## Lifecycle

1. Open a playback device with `Alc.OpenDevice(string? name = null)`. A null name passes a null pointer, which selects the default device. A null return throws `AlcException` carrying `Alc.GetError()`, because there is no device handle to query. **Verified** (`Brutal.OpenAl/Manual/Alc.Wrapper.cs`, `Alc.OpenDevice`).
2. Read device state. `Specifier`, `MajorVersion`, `MinorVersion`, and `Extensions` cache their query results. `Extensions` splits the space-separated `ALC_EXTENSIONS` string. `HrtfStatus`, `OutputMode`, `Connected`, and `Attributes` query live state. **Verified** (`Brutal.OpenAl/Manual/Device.cs`, `Device.Specifier`, `Device.Extensions`).
3. Create a context with `device.CreateContext()` or `device.CreateContext(new Context.CreateInfo { Attributes = ... })`. Attributes are `(AlcContextAttribute, int)` pairs such as `Frequency`, `FormatChannels`, `FormatType`, `Hrtf`, and `MaxAuxiliarySends`. Failure throws `AlcException` with the device's error. **Verified** (`Brutal.OpenAl/Manual/Context.cs`, `Context.CreateInfo`, constructor; `samples/Docs/DocsOpenAl.cs`).
4. Make it current with `Context.MakeCurrent(context)` or the instance form. `Context.Current` returns the wrapper only when a live wrapper is registered for the native current context. `MakeCurrent(null)` detaches. **Verified** (`Brutal.OpenAl/Manual/Context.cs`, `Context.MakeCurrent`, `Context.Current`).
5. Set context state. `Al.DistanceModel`, `Al.DopplerFactor`, `Al.SpeedOfSound`, and the `Al.Listener` properties apply to the current context. `Al.GetString(AlGetString.Vendor|Version|Renderer|Extensions)` reads implementation strings. **Verified** (`Brutal.OpenAl/Manual/Al.Wrapper.cs`, `Al.DistanceModel`; `Brutal.OpenAl/Manual/Al.Listener.cs`, `Listener.Orientation`).
6. Create a buffer and upload samples with `Al.GenBuffer()` followed by `AlBuffer.SetData(AlFormat, ReadOnlySpan<byte>, sampleRate)`. The format determines channels and bit depth. Buffer metadata is query-only: `Frequency`, `Bits`, `Channels`, `Size`, `ByteLength`, `SampleLength`, and `SecLength`. **Verified** (`Brutal.OpenAl/Manual/AlBuffer.cs`, `SetData`; `Brutal.OpenAl/Generated/Al/Al.ObjectNames.gen.cs`, `GenBuffer`).
7. Create a source and attach the buffer with `AlSource.Buffer`, or queue buffers for streaming with `QueueBuffers`. Set gain, pitch, position, cone, and looping through the generated properties. `Play`, `Pause`, `Stop`, and `Rewind` change state, and `AlSource.State` reports `Initial`, `Playing`, `Paused`, or `Stopped`. **Verified** (`Brutal.OpenAl/Generated/Al/AlSource.Verbs.gen.cs`, `Play`; `Brutal.OpenAl/Generated/Al/AlSource.Properties.gen.cs`, `State`; `samples/Docs/DocsOpenAl.cs`).
8. For effects, obtain `device.Efx`, create a typed effect with `CreateReverb()` and a slot with `CreateAuxiliaryEffectSlot()`, call `slot.Load(effect)`, then attach the slot with `source.SetAuxiliarySend(slot, 0)`. The current context must be on the same device as the `Efx` instance. `Efx.MaxAuxiliarySends` reports the device's send count, which the run reported as `4`. **Verified** (`Brutal.OpenAl/Manual/Efx.Internal.cs`, `ThrowIfNotCurrentOnDevice`; `Brutal.OpenAl/Manual/AlSource.cs`, `SetAuxiliarySend`; `samples/Docs/DocsOpenAl.cs`, observed run).
9. Release in reverse order. Detach the buffer (`source.Buffer = AlBuffer.Null`), delete the source and buffer, detach the current context, dispose the context, then close the device. `Context.Dispose` calls `alcDestroyContext`. `Device.Close` calls `alcCloseDevice` and orphans the wrappers of that device's contexts. **Verified** (`Brutal.OpenAl/Manual/Context.cs`, `Dispose`; `Brutal.OpenAl/Manual/Device.cs`, `Close`, `CloseCore`).

## Interactions

| Direction | Detail | Source |
| --- | --- | --- |
| Uses `Brutal.Interop` | `AlcDevice`, `AlcContext`, and `AlcCaptureDevice` carry `[InteropHandle]` and implement `INullable`. The generator emits the pointer field and a nested `Handle` type. | **Verified** (`Brutal.OpenAl/Generated/Alc/Handles.gen.cs`, `AlcDevice`) |
| Uses `Brutal.Strings` | Returned native strings are copied with `Utf8.GetString`; zero-copy device queries use `Utf8.GetNullTerminatedSpan`. | **Verified** (`Brutal.OpenAl/Manual/StringUtils.cs`, `Utf8ToString`; `Brutal.OpenAl/Manual/Alc.Wrapper.Internal.cs`, `GetStringUtf8`) |
| Uses `Brutal.Numerics` | Listener and source positions and velocities are `float3`; buffer loop points are `int2`; stereo angles are `float2`; EFX pan values are `float3`. | **Verified** (`Brutal.OpenAl/Generated/Al/Al.Listener.Properties.gen.cs`, `Listener.Position`; `Brutal.OpenAl/Generated/Al/AlBuffer.Properties.gen.cs`, `LoopPoints`) |
| Uses `Brutal.Core` | `Platform.CurrentFamily` selects the native file name; generated ABI booleans use `Bool8`. | **Verified** (`Brutal.OpenAl/Manual/NativeLoader.cs`, `Resolve`; `Brutal.OpenAl/Generated/Al/Al.PInvoke.gen.cs`, `IsEnabled`) |

The `interop`, `strings`, `numerics`, and `core` concept pages exist.

## Constraints and gotchas

- AL errors are read from one latch with `Al.GetError()`; the read consumes the value. Wrappers do not check errors after each call, except lifetime operations that signal failure by return value (open, create, close, make-current), which check and throw once. **Verified** (`Brutal.OpenAl/Manual/Errors.cs`, file comment; `Brutal.OpenAl/Manual/Alc.Wrapper.cs`, `OpenDevice`).
- The AL latch is per context and per thread and keeps the first error; the ALC latch is per device and keeps the last error, with `alcGetError(NULL)` serving failures that have no open device. In the run, an unread `InvalidName` followed by `InvalidValue` read back as `InvalidName` (`0xA001`) and the next read was `NoError`; a second context and a second thread each read `NoError` while the first thread's context kept its pending error; the device latch read back `InvalidValue` (`0xA004`) after `InvalidValue` then `InvalidEnum`, and `InvalidEnum` in the reverse order, while the global latch stayed `NoError`. **Verified** (`samples/Docs/DocsOpenAl.cs`, observed run; `Brutal.OpenAl/Manual/Errors.cs`, file comment).
- With no current context, `Al.GetError()` returns `AlError.InvalidOperation` (`0xA004` in the observed run), not `NoError`. The sample asserts this after `Context.MakeCurrent(null)`. **Verified** (`samples/Docs/DocsOpenAl.cs`, observed run; `Brutal.OpenAl/Manual/Errors.cs`, file comment).
- Read `Device.Latency` only after a context exists on the device. Before a context, openal-soft divides by the device sample rate, which is zero, and the call raised `DivideByZeroException` in the run. `Device.ClockTime` returned `0` in the same state. **Verified** (`samples/Docs/DocsOpenAl.cs`, observed run; `Brutal.OpenAl/Manual/Device.cs`, `Latency`).
- Buffer and source handles are plain names. Copies refer to the same native object, so delete each name once. The generated remarks state that operating on a null or deleted name latches `AlError.InvalidName`; the run confirmed `AlSource.Null.Stop()` and a `Frequency` query on a deleted buffer name, both `InvalidName` (`0xA001`). **Verified** (`samples/Docs/DocsOpenAl.cs`, observed run; `Brutal.OpenAl/Generated/Al/AlSource.ObjectName.gen.cs`, remarks; `Brutal.OpenAl/Generated/Al/AlBuffer.ObjectName.gen.cs`, remarks).
- Deleting a buffer that a source still references is rejected by the native library: the delete latched `AlError.InvalidOperation` (`0xA004`) and `IsValid()` stayed true. Deleting an effect that a slot still holds, or a filter attached to a source send, was accepted by openal-soft 1.25.2: no AL error was latched, the name died, and the slot kept naming the dead effect until `Load(AlEffect.Null)` cleared it. The generated delete comments state the detach-first rule; the library enforces it for buffers but not for effects or filters. **Verified** (`samples/Docs/DocsOpenAl.cs`, observed run; `Brutal.OpenAl/Generated/Al/AlBuffer.ObjectName.gen.cs`, `Delete` comment).
- `AlBuffer.SetData` evicts the previous sample callback only after a successful upload. `ClearCallback` detaches by re-specifying empty data because a null callback is rejected. **Verified** (`Brutal.OpenAl/Manual/AlBuffer.cs`, `SetData`; `Brutal.OpenAl/Manual/Callbacks.cs`, `AlBuffer.ClearCallback`).
- `AlBuffer.SetCallback` does not throw on native failure. It reads the cookie back with `alGetBufferPtrSOFT` and drops the registration when the native side did not take it. **Verified** (`Brutal.OpenAl/Manual/Callbacks.cs`, `AlBuffer.SetCallback`).
- Exceptions thrown inside an audio, event, or debug callback are captured in a process-wide latch, not allowed to cross the native frame. Drain them with `Al.ThrowCallbackExceptions()`. The latch keeps 16 exceptions and counts the rest. **Verified** (`Brutal.OpenAl/Manual/Callbacks.Internal.cs`, `CallbackExceptionAggregator`; `Brutal.OpenAl/Manual/AlDebug.Internal.cs`, `DebugTrampoline`).
- `AlDebug.GetMessageLog` and `GetObjectLabel` return views over one shared arena, valid only until the next pull. The arena size comes from `AL_MAX_DEBUG_MESSAGE_LENGTH_EXT` and `AL_MAX_LABEL_LENGTH_EXT`. **Verified** (`Brutal.OpenAl/Manual/AlDebug.Internal.cs`, `EnsureArena`, `ArenaView`).
- EFX creation requires a current context on the same device as the `Efx` instance. Otherwise it throws `InvalidOperationException` before touching native state. A failed type assignment deletes the half-built object and rethrows `AlException`. **Verified** (`Brutal.OpenAl/Manual/Efx.Internal.cs`, `CreateEffectChecked`, `Rollback`).
- `Efx.MaxAuxiliarySends` is invalidated by `Device.Reset` and `Device.Reopen`, because both renegotiate the attribute list. The EFX version caches are not invalidated by either. **Verified** (`Brutal.OpenAl/Manual/Efx.cs`, `InvalidateDeviceCaches`; `Brutal.OpenAl/Manual/Device.cs`, `Reset`, `Reopen`).
- The generated slot and effect delete comments call for detaching first: an effect should be unloaded from every slot, and a slot should have its effect unloaded, before either is deleted. The sample follows that order (detach the source send, load `AlEffect.Null`, then delete the slot and the effect), but the native library only enforces it for buffers; see the attachment bullet above for the effect and filter behavior observed in the run. **Verified** (`Brutal.OpenAl/Generated/Al/AlAuxiliaryEffectSlot.ObjectName.gen.cs`, `Delete`; `samples/Docs/DocsOpenAl.cs`).
- `Device.Dispose` never throws. `Device.Close` throws `AlcException` when `alcCloseDevice` fails. After either path, `Handle` becomes `AlcDevice.Null`. **Verified** (`Brutal.OpenAl/Manual/Device.cs`, `Dispose`, `Close`, `CloseCore`).
- Closing a device destroys its buffers without running per-buffer deletes, so the buffer callback roots recorded under that device are swept by `AlBuffer.EvictDeviceRoots`. **Verified** (`Brutal.OpenAl/Manual/Device.cs`, `CloseCore`; `Brutal.OpenAl/Manual/Callbacks.Internal.cs`, `EvictDeviceRoots`).
- A `Device` owned by `LoopbackDevice` rejects `Close()` with `InvalidOperationException` and makes `Dispose()` a no-op. Close the `LoopbackDevice` instead. **Verified** (`Brutal.OpenAl/Manual/Device.cs`, `Close`, `Dispose`; `Brutal.OpenAl/Manual/LoopbackDevice.cs`, `Close`).
- `CaptureDevice.Samples` needs the frame size to bound the destination. `Alc.CaptureOpenDevice` accepts only the four standard `AlFormat` values and throws `ArgumentOutOfRangeException` otherwise; use the overload that takes `bytesPerFrame` for extension formats. **Verified** (`Brutal.OpenAl/Manual/Alc.Wrapper.cs`, `CaptureOpenDevice`; `Brutal.OpenAl/Manual/CaptureDevice.Internal.cs`, `FrameSize`).
- `LoopbackDevice.Render` throws `InvalidOperationException` until a context establishes a render format, and `ArgumentException` when the span cannot hold the requested frames. The sample established 48 kHz stereo float and observed peak `0.1489`, RMS `0.1053` for 4800 rendered frames. **Verified** (`Brutal.OpenAl/Manual/LoopbackDevice.cs`, `Render`; `samples/Docs/DocsOpenAl.cs`, observed run).
- `AlSource.BuffersQueued` reported `1` for a static source with one attached buffer in the run, although the generated comment describes the count as buffers queued through `alSourceQueueBuffers`. Use `AlSource.Type` to distinguish static from streaming sources. **Verified** (`samples/Docs/DocsOpenAl.cs`, observed run; `Brutal.OpenAl/Generated/Al/AlSource.Properties.gen.cs`, `BuffersQueued` comment).
- `AlExtensionException` is thrown lazily. Extension entry points are resolved once, when the `ExtPointers` class is first touched by an extension wrapper; a missing symbol leaves a null function pointer, and the wrapper throws before the call. **Verified** (`Brutal.OpenAl/Generated/Al/Al.Ext.gen.cs`, `ExtPointers`; `Brutal.OpenAl/Generated/Alc/Alc.Ext.gen.cs`, `SetThreadContext`).
- `DeviceParams` extension methods target `AlcDevice`, not `Device`. Assign the `Device` to `AlcDevice` first; C# does not apply a user-defined conversion when it binds an extension method. **Verified** (`samples/Docs/DocsOpenAl.cs`, `AlcDevice deviceHandle = device`; compiler error before the cast).

## Minimal example

```csharp
using Brutal.OpenAlApi;

var device = Alc.OpenDevice();
var context = device.CreateContext();
Context.MakeCurrent(context);

var pcm = BuildTone(12_000, 0.25); // 48 kHz, mono16, 0.25 s
var buffer = Al.GenBuffer();
buffer.SetData(AlFormat.Mono16, pcm, 48_000);

var source = Al.GenSource();
source.Buffer = buffer;
source.Play();

Check("source state after Play", source.State == AlSourceState.Playing);
Check("no error after Play", Al.GetError() == AlError.NoError);

source.Stop();
source.Buffer = AlBuffer.Null;
source.Delete();
buffer.Delete();
Context.MakeCurrent(null);
context.Dispose();
device.Close();
```

The full sample asserts the device strings and version, all four buffer metadata fields, the source type and state transitions, the `AlError.InvalidValue` (`0xA003`) latch from a negative gain, both `GetError` and `ThrowIfError` consumption, the latch ordering (first AL error wins per context and per thread, last ALC error wins per device, `InvalidName` from null and deleted names), the native delete rules (attached buffer rejected, attached effect and filter accepted), EFX creation and slot loading, and a deterministic loopback render: [`samples/Docs/DocsOpenAl.cs`](../../samples/Docs/DocsOpenAl.cs). It built and ran with `dotnet build samples/Docs/DocsOpenAl.cs` and `dotnet run samples/Docs/DocsOpenAl.cs`, exit code 0, against `Ahwoo.Brutal.OpenAl@2026.10.3`, `Ahwoo.Brutal.Core@2026.10.4`, and `Ahwoo.Brutal.Numerics@2026.10.2`.

## Related pages

- [core](core.md)
- [interop](interop.md)
- [numerics](numerics.md)
- [strings](strings.md)
- [openal API](../api/openal.md)
- [openal type index](../api/openal.index.md)
- [openal enum members](../api/openal.enums.md)

## Inferences

None
