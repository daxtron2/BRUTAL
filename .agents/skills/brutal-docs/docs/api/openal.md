# Brutal.OpenAl API

**Namespace:** `Brutal.OpenAlApi`, `Brutal.OpenAlApi.Params`
**Library:** `Brutal.OpenAl`
**Package version:** `2026.10.3` (sample only)

**Verification scope:** both (source and `Ahwoo.Brutal.OpenAl@2026.10.3`)
**Package differences:** Pinned `Ahwoo.Brutal.OpenAl@2026.10.3`: the package contains three public nested types that the checkout index does not list, `AlcDevice.Handle`, `AlcContext.Handle`, and `AlcCaptureDevice.Handle`. The `[InteropHandle]` generator emits them at build time, and this checkout has no project files to build. No checkout type is missing from the package. **Verified** (`python docs/tools/compare_types.py --package-id Ahwoo.Brutal.OpenAl --version 2026.10.3 --assembly Brutal.OpenAl --library Brutal.OpenAl`: 133 checkout types, 136 package types).

## Hand-written types

### Namespace `Brutal.OpenAlApi`

#### `Al`
```csharp
public static unsafe partial class Al
```
- **Behavior:** Context-wide AL state and the object factories. The class is partial so the generated constant, P/Invoke, property, and command files extend it.
- **Members:** `GetError()` returns the latch without throwing. `ThrowIfError()` consumes the latch and throws `AlException`. The latch is per context and per thread and keeps the first error. `DistanceModel`, `DopplerFactor`, and `SpeedOfSound` are settable properties. `GetString(AlGetString)` copies the native UTF-8 string to managed memory, and `GetExtensions()` splits `AlGetString.Extensions` on spaces. `IsExtensionPresent(string)` and `GetProcAddress(string)` take a name and encode it as UTF-8, and `GetProcAddress` throws `AlExtensionException` for a missing symbol.
- **Object factories:** `GenBuffer()`, `GenBuffers(int)`, `GenBuffers(Span<AlBuffer>)`, `GenSource()`, `GenSources(int)`, `GenSources(Span<AlSource>)`, `DeleteBuffers(ReadOnlySpan<AlBuffer>)`, and `DeleteSources(ReadOnlySpan<AlSource>)`. The span overloads cast the handle span to `uint` names and pass it to the native call; empty spans return without a call.
- **Bulk commands:** `PlaySources`, `PauseSources`, `StopSources`, and `RewindSources` take `ReadOnlySpan<AlSource>` and call the `alSource*v` entry points. `PlaySourcesAt(ReadOnlySpan<AlSource>, long)` calls `alSourcePlayAtTimevSOFT`.
- **Deferred updates:** `DeferUpdates()`, `ProcessUpdates()`, and `DeferUpdatesScope()` return a `DeferredUpdatesScope` whose `Dispose` calls `ProcessUpdates`. These call the `AL_SOFT_defer_updates` entry points.
- **Device-clock helpers:** `ResamplerNames` reads `AL_NUM_RESAMPLERS_SOFT` and each `AL_RESAMPLER_NAME_SOFT`, `DefaultResampler` reads `AL_DEFAULT_RESAMPLER_SOFT`, and `GainLimit` reads `AL_GAIN_LIMIT_SOFT`.
- **Events and callbacks:** `EventControl(ReadOnlySpan<AlEventType>, bool)` and `SetEventCallback(AlEventCallback?)` use `AL_SOFT_events`. `ThrowCallbackExceptions()` rethrows exceptions captured from managed callbacks and clears the per-process latch.
- **Verified** (`Brutal.OpenAl/Manual/Al.Wrapper.cs`, `Al`; `Brutal.OpenAl/Manual/Extensions.cs`, `Al.IsExtensionPresent`, `Al.GetProcAddress`; `Brutal.OpenAl/Manual/Callbacks.cs`, `Al.SetEventCallback`; `Brutal.OpenAl/Generated/Al/Al.ObjectNames.gen.cs`, `GenBuffers`, `GenSources`; `Brutal.OpenAl/Generated/Al/Al.Verbs.gen.cs`, `PlaySources`; `samples/Docs/DocsOpenAl.cs`, observed run).

#### `Al.Listener`
```csharp
public static partial class Listener
```
- **Behavior:** Listener state for the current context. `Gain` and `MetersPerUnit` are `float` properties. `Position` and `Velocity` are `float3` properties. `Orientation` is a `(float3 At, float3 Up)` property implemented in hand-written code with a six-float `stackalloc` buffer.
- **Threading or ordering:** The listener has no handle, so the properties read and write the state of the context that is current on the calling thread.
- **Verified** (`Brutal.OpenAl/Generated/Al/Al.Listener.Properties.gen.cs`, `Listener`; `Brutal.OpenAl/Manual/Al.Listener.cs`, `Listener.Orientation`).

#### `AlDebug`
```csharp
public delegate void AlDebugCallback(
    AlDebugSource source,
    AlDebugType type,
    uint id,
    AlDebugSeverity severity,
    ReadOnlySpan<byte> message
);

public readonly record struct AlDebugMessageInfo(
    AlDebugSource Source,
    AlDebugType Type,
    uint Id,
    AlDebugSeverity Severity,
    int Offset,
    int Length
);

public readonly ref struct DebugGroupScope
{
    public void Dispose() => AlDebug.PopGroup();
}

public static unsafe partial class AlDebug
```
- **Behavior:** `Enable` and `Disable` toggle `AL_DEBUG_OUTPUT_EXT`. `SetCallback` stores the delegate keyed by the current context address before installing an unmanaged trampoline; `null` removes both. `MessageInsert`, `MessageControl`, `PushGroup`, `PopGroup`, and `GroupScope` map to the `*_EXT` debug entry points. `GetMessageLog(Span<AlDebugMessageInfo>)` reads up to 64 messages per call and returns the count. `ObjectLabel` and `GetObjectLabel` have typed overloads for each AL object plus `(AlObjectLabelIdentifier, uint)` overloads.
- **Returns:** `GetMessageLog` fills `messages` and returns the number written. `AlDebugMessageInfo.Message` slices the internal arena using `Offset` and `Length`.
- **Threading or ordering:** The callback dictionary is keyed by the context address, and context teardown evicts its entry. `GetObjectLabel` and `GetMessageLog` return views over one shared arena, so a returned span is valid until the next pull.
- **Verified** (`Brutal.OpenAl/Manual/AlDebug.cs`, `AlDebug`; `Brutal.OpenAl/Manual/AlDebug.Internal.cs`, `DebugTrampoline`, `ArenaView`; `Brutal.OpenAl/Generated/Al/AlDebug.ObjectLabels.gen.cs`, `ObjectLabel`).

#### `Context`
```csharp
public sealed partial class Context : IDisposable, INullable
{
    public ref struct CreateInfo()
    {
        public ReadOnlySpan<(AlcContextAttribute Attribute, int Value)> Attributes = [];
    }

    public Device Device { get; }
    public AlcContext Handle { get; private set; }
    public static Context? Current { get; }
    public bool IsCurrent { get; }
    public static Context? CurrentThread { get; }
}
```
- **Parameters:** `Context.CreateInfo.Attributes` is a flat attribute list. An empty list becomes a null pointer in the native call.
- **Returns:** `Current` returns the wrapper for `alcGetCurrentContext` only when a live wrapper is registered in the weak-reference table. It returns `null` for a native context that this library did not wrap or whose wrapper has been collected.
- **Behavior:** The constructor calls `alcCreateContext` and throws `AlcException` on a null handle. `MakeCurrent`, `TryMakeCurrent`, `MakeThreadCurrent`, and `TryMakeThreadCurrent` accept `null` to detach. The throwing variants throw `AlcException` carrying the device error. `Process` and `Suspend` call `alcProcessContext` and `alcSuspendContext`. `Dispose` evicts the registry entry, evicts callback roots keyed by the context address, and calls `alcDestroyContext`.
- **Threading or ordering:** `MakeCurrent` sets the thread's current context. `MakeThreadCurrent` uses `ALC_EXT_thread_local_context` and throws `AlExtensionException` if the loaded library lacks `alcSetThreadContext`.
- **Exceptions:** `MakeCurrent(Context)` throws `AlcException(AlError.InvalidContext)` for a disposed wrapper, and `AlcException` for a native failure. `Dispose` does not throw.
- **Verified** (`Brutal.OpenAl/Manual/Context.cs`, `Context`; `Brutal.OpenAl/Manual/Context.Internal.cs`, `LiveContexts`).

#### `Device`
```csharp
public sealed class Device : IDisposable, INullable
{
    public AlcDevice Handle { get; private set; }
    public Efx Efx { get; }
    public string? Specifier { get; }
    public string? AllDevicesSpecifier { get; }
    public IReadOnlyList<string> Extensions { get; }
    public int MajorVersion { get; }
    public int MinorVersion { get; }
    public (AlcContextAttribute Attribute, int Value)[] Attributes { get; }
    public bool Connected { get; }
    public long ClockTime { get; }
    public long Latency { get; }
    public AlcClockLatency ClockLatency { get; }
    public AlcHrtfStatus HrtfStatus { get; }
    public IReadOnlyList<string> HrtfSpecifiers { get; }
    public AlcOutputMode OutputMode { get; }
    public AlcError GetError();
    public void ThrowIfError();
}
```
- **Behavior:** Wraps one `ALCdevice*`. Strings and versions are cached, and `Reopen` invalidates the specifier caches while `Reset` and `Reopen` invalidate the HRTF and auxiliary-send caches. `Attributes` runs the two-call `ALC_ATTRIBUTES_SIZE`/`ALC_ALL_ATTRIBUTES` protocol and trims the zero terminator.
- **Error latch:** `GetError()` and `ThrowIfError()` read and drain this device's ALC latch, which keeps the last error. `Alc.GetError()` reads the separate global `alcGetError(NULL)` latch instead. **Verified** (`samples/Docs/DocsOpenAl.cs`, observed run; `Brutal.OpenAl/Manual/Device.cs`, `GetError`).
- **Lifecycle:** `Close()` calls `alcCloseDevice` and sets `Handle` to `AlcDevice.Null`. `Dispose()` closes without throwing. `CreateContext` returns a `Context` bound to this device. `Pause` and `Resume` use `ALC_SOFT_pause_device`. `Reset(ReadOnlySpan<(AlcContextAttribute, int)>)` and `Reopen(string?, ReadOnlySpan<(AlcContextAttribute, int)>)` throw `AlcException` on failure.
- **Threading or ordering:** `Latency` requires a context on the device. Reading it while the device has no context divides by zero inside openal-soft and raises `DivideByZeroException`; the sample reads it only after `CreateContext`. **Verified** (`samples/Docs/DocsOpenAl.cs`, observed run).
- **Exceptions:** Members throw `ObjectDisposedException` after `Close` or `Dispose`. `Close` throws `AlcException` when the native close fails. `Close` throws `InvalidOperationException` on the plumbing device owned by `LoopbackDevice`.
- **Verified** (`Brutal.OpenAl/Manual/Device.cs`, `Device`; `Brutal.OpenAl/Manual/Alc.Wrapper.cs`, `Alc.OpenDevice`).

#### `CaptureDevice`
```csharp
public sealed partial class CaptureDevice : IDisposable, INullable
{
    public AlcCaptureDevice Handle { get; private set; }
    public string? Specifier { get; }
    public int AvailableSamples { get; }
}
```
- **Behavior:** `Start`, `Stop`, and `Samples(Span<byte>, int)` call the `alcCapture*` entry points. `Samples` validates that the buffer holds `samples * bytesPerFrame` bytes before the native call, because `alcCaptureSamples` writes as many frames as it is asked for.
- **Returns:** `AvailableSamples` reads `ALC_CAPTURE_SAMPLES`.
- **Exceptions:** `Samples` throws `ArgumentOutOfRangeException` for a negative count and `ArgumentException` for a short buffer. `Close` throws `AlcException` on failure; `Dispose` does not throw.
- **Verified** (`Brutal.OpenAl/Manual/CaptureDevice.cs`, `CaptureDevice`; `Brutal.OpenAl/Manual/CaptureDevice.Internal.cs`, `FrameSize`, `CheckBufferLength`).

#### `LoopbackDevice`
```csharp
public sealed class LoopbackDevice : IDisposable, INullable
{
    public AlcDevice Handle { get; }
    public static LoopbackDevice Open(string? deviceName = null);
}
```
- **Behavior:** `Open` calls `alcLoopbackOpenDeviceSOFT` and wraps the result in a `Device` marked as owned by the loopback. `CreateContext` creates the context through that device and then queries `ALC_FORMAT_CHANNELS_SOFT`, `ALC_FORMAT_TYPE_SOFT`, and `ALC_AMBISONIC_ORDER_SOFT` to derive the render frame size.
- **Returns:** `IsRenderFormatSupported(int, AlcChannelLayout, AlcSampleType)` returns the native support flag. `Render` writes into a byte, `short`, or `float` span.
- **Exceptions:** `Render` throws `InvalidOperationException` when no context has established a render format, and `ArgumentException` when the span is too short for the requested frame count. `Close` throws `AlcException` on failure, and `Dispose` does not throw.
- **Verified** (`Brutal.OpenAl/Manual/LoopbackDevice.cs`, `LoopbackDevice`, `QueryBytesPerFrame`, `Render`).

#### `Efx`
```csharp
public sealed partial class Efx
{
    public int EfxMajorVersion { get; }
    public int EfxMinorVersion { get; }
    public int MaxAuxiliarySends { get; }
}
```
- **Behavior:** Device-scoped EFX state and factories. The three properties cache `ALC_EFX_MAJOR_VERSION`, `ALC_EFX_MINOR_VERSION`, and `ALC_MAX_AUXILIARY_SENDS`. `Reset` and `Reopen` clear only the send-count cache.
- **Factories:** `CreateReverb`, `CreateEaxReverb`, `CreateChorus`, `CreateDistortion`, `CreateEcho`, `CreateFlanger`, `CreateFrequencyShifter`, `CreateVocalMorpher`, `CreatePitchShifter`, `CreateRingModulator`, `CreateAutowah`, `CreateCompressor`, `CreateEqualizer`, `CreateLowpass`, `CreateHighpass`, `CreateBandpass`, `CreateDedicatedDialogue`, `CreateDedicatedLowFrequencyEffect`, and `CreateAuxiliaryEffectSlot`. Each returns the typed wrapper for the EFX object type.
- **Object lifetime:** `GenEffects`, `GenFilters`, `GenAuxiliaryEffectSlots` and their `Delete*` counterparts expose the untyped handles.
- **Exceptions:** Creation throws `InvalidOperationException` when no context is current or when the current context belongs to another device. Creation drains a stale AL error, sets the type, and deletes the half-built object if the type assignment fails; the typed create methods throw `AlException` in that case.
- **Verified** (`Brutal.OpenAl/Manual/Efx.cs`, `Efx`; `Brutal.OpenAl/Manual/Efx.Internal.cs`, `CreateEffectChecked`, `CreateFilterChecked`, `CreateSlotChecked`; `Brutal.OpenAl/Generated/Al/Efx/Efx.Creates.gen.cs`, `CreateReverb`; `Brutal.OpenAl/Generated/Al/Efx/Efx.ObjectNames.gen.cs`, `GenEffects`).

#### `AlBuffer`
```csharp
public unsafe readonly partial struct AlBuffer : INullable
{
    public readonly uint Name;
    public static AlBuffer Null { get; }
    public AlBuffer(uint name);
    public bool IsNull();
    public void Delete();
    public bool IsValid();
    public void SetData(AlFormat format, ReadOnlySpan<byte> data, int sampleRate);
    public void SetCallback(AlFormat format, int frequency, AlBufferCallback callback);
    public void ClearCallback();
}
```
- **Behavior:** An OpenAL name, not a resource handle. The constructor wraps a name without validation. `SetData` pins the span and calls `alBufferData`; after the upload it drops the previous callback registration when the native cookie is gone. `SetCallback` installs an `AL_SOFT_buffer_samples` callback keyed by a process-wide cookie and checks the read-back cookie because failure is reported only through the AL latch. `ClearCallback` re-specifies empty data to detach. `Delete` calls `alDeleteBuffers`; a buffer still referenced by a source is rejected with `AL_INVALID_OPERATION` and stays live (observed run).
- **Properties:** `Frequency`, `Bits`, `Channels`, `Size`, `LoopPoints` (`int2`), `UnpackBlockAlignment`, `PackBlockAlignment`, `AmbisonicLayout`, `AmbisonicScaling`, `UnpackAmbisonicOrder`, `ByteLength`, `SampleLength`, and `SecLength`.
- **Exceptions:** `SetCallback` throws `ArgumentNullException` for a null callback.
- **Verified** (`Brutal.OpenAl/Manual/AlBuffer.cs`, `SetData`; `Brutal.OpenAl/Manual/Callbacks.cs`, `AlBuffer.SetCallback`, `ClearCallback`; `Brutal.OpenAl/Generated/Al/AlBuffer.Properties.gen.cs`, `AlBuffer`; `samples/Docs/DocsOpenAl.cs`, observed run).

#### `AlSource`
```csharp
public unsafe readonly partial struct AlSource : INullable
{
    public readonly uint Name;
    public static AlSource Null { get; }
    public AlSource(uint name);
    public bool IsNull();
    public void Delete();
    public bool IsValid();
    public void Play();
    public void Pause();
    public void Stop();
    public void Rewind();
    public void QueueBuffers(ReadOnlySpan<AlBuffer> buffers);
    public void UnqueueBuffers(Span<AlBuffer> buffers);
    public void SetAuxiliarySend(AlAuxiliaryEffectSlot slot, int send, AlFilter filter = default);
    public void PlayAt(long deviceClockTime);
}
```
- **Behavior:** An OpenAL name. The verbs forward to `alSourcePlay`, `alSourcePause`, `alSourceStop`, and `alSourceRewind`. `QueueBuffers` and `UnqueueBuffers` cast the handle span to names and return early for an empty span. `SetAuxiliarySend` writes `AL_AUXILIARY_SEND_FILTER` with the slot name, send index, and filter name. `PlayAt` uses `AL_SOFT_source_latency` and `ALC_SOFT_device_clock`.
- **Properties:** 41 generated properties covering gain, pitch, distance and cone parameters, position/velocity/direction, offsets, buffer and state, queue counts, EFX send and filter parameters, and the `AL_SOFT_*` spatialization properties.
- **Offsets:** `SecOffsetLatency`, `SampleOffsetLatency`, `SecOffsetClock`, and `SampleOffsetClock` return record values from the `*SOFT` pair getters. `SampleOffsetLatency.WholeSamples` and `SampleOffsetClock.WholeSamples` shift the high 32 bits of the 64-bit sample offset.
- **Verified** (`Brutal.OpenAl/Manual/AlSource.cs`, `AlSource`; `Brutal.OpenAl/Manual/AlSource.Ext.cs`, `AlSource.SecOffsetLatency`; `Brutal.OpenAl/Generated/Al/AlSource.Verbs.gen.cs`, `AlSource`; `Brutal.OpenAl/Generated/Al/AlSource.Properties.gen.cs`, `AlSource`).

#### `AlEffect`
```csharp
public unsafe readonly partial struct AlEffect : INullable
{
    public readonly uint Name;
    public static AlEffect Null { get; }
    public AlEffect(uint name);
    public bool IsNull();
    public void Delete();
    public bool IsValid();
    public AlEffectType Type { get; }
}
```
- **Behavior:** An EFX effect name. `Delete` calls `alDeleteEffects`. The generated remark requires the effect to be detached from every slot, but openal-soft 1.25.2 accepted the delete with the effect still loaded: no AL error was latched, the name died, and the slot kept naming it until `Load(AlEffect.Null)` cleared it. Passing `AlEffect.Null` to `AlAuxiliaryEffectSlot.Load` detaches the slot's effect.
- **Verified** (`Brutal.OpenAl/Generated/Al/AlEffect.ObjectName.gen.cs`, `AlEffect`; `Brutal.OpenAl/Generated/Al/AlEffect.Properties.gen.cs`, `AlEffect.Type`; `samples/Docs/DocsOpenAl.cs`, observed run).

#### `AlFilter`
```csharp
public unsafe readonly partial struct AlFilter : INullable
{
    public readonly uint Name;
    public static AlFilter Null { get; }
    public AlFilter(uint name);
    public bool IsNull();
    public void Delete();
    public bool IsValid();
    public AlFilterType Type { get; }
}
```
- **Behavior:** An EFX filter name. `Delete` calls `alDeleteFilters`. The generated remark requires the filter to be detached from every source and send; openal-soft 1.25.2 accepted the delete with the filter still attached to a source send (no AL error, name dead).
- **Verified** (`Brutal.OpenAl/Generated/Al/AlFilter.ObjectName.gen.cs`, `AlFilter`; `Brutal.OpenAl/Generated/Al/AlFilter.Properties.gen.cs`, `AlFilter.Type`; `samples/Docs/DocsOpenAl.cs`, observed run).

#### `AlAuxiliaryEffectSlot`
```csharp
public unsafe readonly partial struct AlAuxiliaryEffectSlot : INullable
{
    public readonly uint Name;
    public static AlAuxiliaryEffectSlot Null { get; }
    public AlAuxiliaryEffectSlot(uint name);
    public bool IsNull();
    public void Delete();
    public bool IsValid();
    public void Load(AlEffect effect);
    public AlEffect Effect { get; }
    public float Gain { get; set; }
    public bool SendAuto { get; set; }
    public AlAuxiliaryEffectSlot Target { get; set; }
}
```
- **Behavior:** An EFX auxiliary effect slot. `Load` calls `alAuxiliaryEffectSloti(AL_EFFECTSLOT_EFFECT)`. The `Effect` property is read-only, `Gain` ranges from 0 to 1, and `SendAuto` maps `AL_EFFECTSLOT_AUXILIARY_SEND_AUTO`. `Target` maps `AL_EFFECTSLOT_TARGET_SOFT`. Delete requires the effect to be detached first.
- **Verified** (`Brutal.OpenAl/Manual/AlAuxiliaryEffectSlot.cs`, `Load`; `Brutal.OpenAl/Generated/Al/AlAuxiliaryEffectSlot.Properties.gen.cs`, `AlAuxiliaryEffectSlot`; `Brutal.OpenAl/Generated/Al/AlAuxiliaryEffectSlot.ObjectName.gen.cs`, `Delete`).

#### `AlcDevice`, `AlcContext`, `AlcCaptureDevice`
```csharp
[InteropHandle]
public readonly unsafe partial struct AlcDevice : INullable
{
    public static AlcDevice Null { get; }
}

[InteropHandle]
public readonly unsafe partial struct AlcContext : INullable
{
    public static AlcContext Null { get; }
}

[InteropHandle]
public readonly unsafe partial struct AlcCaptureDevice : INullable
{
    public static AlcCaptureDevice Null { get; }
}
```
- **Behavior:** Native pointer handles generated by the `[InteropHandle]` generator from `Brutal.Interop`. Each has a `Null` value and a public nested `Handle` type in the package. The device and context wrappers convert to these handles implicitly.
- **Verified** (`Brutal.OpenAl/Generated/Alc/Handles.gen.cs`, `AlcDevice`, `AlcContext`, `AlcCaptureDevice`; `Brutal.OpenAl/Manual/Device.cs`, implicit `AlcDevice` conversion).

#### `AlException`, `AlcException`, `AlExtensionException`
```csharp
public sealed class AlException : Exception
{
    public AlException(AlError error, string message);
    public AlError Error { get; }
}

public sealed class AlcException : Exception
{
    public AlcException(AlcError error, string message);
    public AlcError Error { get; }
}

public sealed class AlExtensionException : Exception
{
    public AlExtensionException(string fn);
    public AlExtensionException(string fn, string extension);
}
```
- **Behavior:** `AlException` and `AlcException` carry the native error code and a descriptive message. `AlExtensionException` reports a missing extension entry point by name, and optionally by extension name.
- **Verified** (`Brutal.OpenAl/Manual/Errors.cs`, `AlException`, `AlcException`; `Brutal.OpenAl/Manual/Extensions.cs`, `AlExtensionException`).

#### `AlcClockLatency`, `AlDebugMessageInfo`, `AlSecOffsetLatency`, `AlSampleOffsetLatency`, `AlSecOffsetClock`, `AlSampleOffsetClock`
```csharp
public readonly record struct AlcClockLatency(long ClockTime, long Latency);
public readonly record struct AlDebugMessageInfo(AlDebugSource Source, AlDebugType Type, uint Id, AlDebugSeverity Severity, int Offset, int Length);
public readonly record struct AlSecOffsetLatency(double SecOffset, double Latency);
public readonly record struct AlSampleOffsetLatency(long SampleOffset, long Latency);
public readonly record struct AlSecOffsetClock(double SecOffset, double ClockTime);
public readonly record struct AlSampleOffsetClock(long SampleOffset, long ClockTime);
```
- **Behavior:** Value carriers for paired native queries. The two sample-offset records expose `WholeSamples`, which truncates the 64-bit fixed-point sample offset to the high 32 bits (the whole-sample part).
- **Verified** (`Brutal.OpenAl/Manual/Device.cs`, `AlcClockLatency`; `Brutal.OpenAl/Manual/AlDebug.cs`, `AlDebugMessageInfo`; `Brutal.OpenAl/Manual/AlSource.Ext.cs`, `AlSampleOffsetLatency.WholeSamples`).

#### `AlBufferCallback`, `AlEventCallback`, `AlcEventCallback`
```csharp
public delegate int AlBufferCallback(Span<byte> destination);
public delegate void AlEventCallback(AlEventType eventType, uint @object, uint parameter, ReadOnlySpan<byte> message);
public delegate void AlcEventCallback(AlcEventType eventType, AlcDeviceType deviceType, AlcDevice device, ReadOnlySpan<byte> message);
```
- **Behavior:** Managed callback shapes installed through `AlBuffer.SetCallback`, `Al.SetEventCallback`, and `Alc.SetEventCallback`. `AlBufferCallback` fills `destination` and returns the number of bytes written; returning 0 silences the stream. Exceptions thrown by a handler are captured in the process latch and do not cross the native frame.
- **Verified** (`Brutal.OpenAl/Manual/Callbacks.cs`, delegates; `Brutal.OpenAl/Manual/Callbacks.Internal.cs`, `BufferTrampoline`, `AlEventTrampoline`).

#### EFX typed wrappers
```csharp
public unsafe readonly partial struct ReverbEffect
{
    public readonly AlEffect Effect;
    public ReverbEffect(AlEffect effect);
    public static implicit operator AlEffect(ReverbEffect effect);
    public static explicit operator ReverbEffect(AlEffect effect);
    public void Delete();
}
```
- **Behavior:** Each wrapper stores one `AlEffect` (or `AlFilter`) and exposes the typed parameter properties for that EFX object type. The implicit conversion returns the handle. The explicit conversion reads `AlEffect.Type` (or `AlFilter.Type`) and throws `InvalidCastException` when the type does not match. `Delete` deletes the underlying object.
- **Shared members:** `Effect` or `Filter`, the constructor, both conversions, `Delete`, and one property per EFX parameter with its `AL_*` name in the generated remarks.
- **Reverb extras:** `ReverbEffect.Set(in ReverbProperties)` and `EaxReverbEffect.Set(in ReverbProperties)` write a whole parameter set.

| Type | Base handle | Native type |
| --- | --- | --- |
| `ReverbEffect` | `AlEffect` | `AL_EFFECT_REVERB` |
| `EaxReverbEffect` | `AlEffect` | `AL_EFFECT_EAXREVERB` |
| `ChorusEffect` | `AlEffect` | `AL_EFFECT_CHORUS` |
| `DistortionEffect` | `AlEffect` | `AL_EFFECT_DISTORTION` |
| `EchoEffect` | `AlEffect` | `AL_EFFECT_ECHO` |
| `FlangerEffect` | `AlEffect` | `AL_EFFECT_FLANGER` |
| `FrequencyShifterEffect` | `AlEffect` | `AL_EFFECT_FREQUENCY_SHIFTER` |
| `VocalMorpherEffect` | `AlEffect` | `AL_EFFECT_VOCAL_MORPHER` |
| `PitchShifterEffect` | `AlEffect` | `AL_EFFECT_PITCH_SHIFTER` |
| `RingModulatorEffect` | `AlEffect` | `AL_EFFECT_RING_MODULATOR` |
| `AutowahEffect` | `AlEffect` | `AL_EFFECT_AUTOWAH` |
| `CompressorEffect` | `AlEffect` | `AL_EFFECT_COMPRESSOR` |
| `EqualizerEffect` | `AlEffect` | `AL_EFFECT_EQUALIZER` |
| `DedicatedDialogueEffect` | `AlEffect` | `AL_EFFECT_DEDICATED_DIALOGUE` |
| `DedicatedLowFrequencyEffect` | `AlEffect` | `AL_EFFECT_DEDICATED_LOW_FREQUENCY_EFFECT` |
| `LowpassFilter` | `AlFilter` | `AL_FILTER_LOWPASS` |
| `HighpassFilter` | `AlFilter` | `AL_FILTER_HIGHPASS` |
| `BandpassFilter` | `AlFilter` | `AL_FILTER_BANDPASS` |

- **Verified** (`Brutal.OpenAl/Generated/Al/Efx/ReverbEffect.gen.cs`, `ReverbEffect`; `Brutal.OpenAl/Generated/Al/Efx/LowpassFilter.gen.cs`, `LowpassFilter`; `Brutal.OpenAl/Generated/Al/Efx/Efx.Creates.gen.cs`, `CreateReverb`).

#### `ReverbProperties`, `ReverbPreset`
```csharp
public struct ReverbProperties
{
    public float Density;
    public float Diffusion;
    public float Gain;
    public float GainHf;
    public float GainLf;
    public float DecayTime;
    public float DecayHfRatio;
    public float DecayLfRatio;
    public float ReflectionsGain;
    public float ReflectionsDelay;
    public float3 ReflectionsPan;
    public float LateReverbGain;
    public float LateReverbDelay;
    public float3 LateReverbPan;
    public float EchoTime;
    public float EchoDepth;
    public float ModulationTime;
    public float ModulationDepth;
    public float AirAbsorptionGainHf;
    public float HfReference;
    public float LfReference;
    public float RoomRolloffFactor;
    public bool DecayHfLimit;
}

public static class ReverbPreset
{
    public static ReverbProperties Generic { get; }
    // 112 further preset properties, from Paddedcell through Smallwaterroom.
}
```
- **Behavior:** `ReverbProperties` mirrors `EFXEAXREVERBPROPERTIES`. `ReverbPreset` exposes 113 stock `EFX_REVERB_PRESET_*` values, each returning a new `ReverbProperties` with the preset fields set.
- **Verified** (`Brutal.OpenAl/Generated/Al/Efx/ReverbProperties.gen.cs`, `ReverbProperties`; `Brutal.OpenAl/Generated/Al/Efx/ReverbPreset.gen.cs`, `ReverbPreset.Generic`, 113 `public static ReverbProperties` properties).

#### Enums
Every enum in `Brutal.OpenAlApi` is generated. The member lists and values are in the enum appendix.

```csharp
public enum AlError
public enum AlcError
public enum AlSourceState
public enum AlSourceType
public enum AlDirectChannelsMode
public enum AlSpatializeMode
public enum AlStereoMode
public enum AlDistanceModel
public enum AlFormat
public enum AlGetString
public enum AlAmbisonicLayout
public enum AlAmbisonicScaling
public enum AlcAmbisonicLayout
public enum AlcAmbisonicScaling
public enum AlcChannelLayout
public enum AlcSampleType
public enum AlcContextAttribute
public enum AlcDeviceType
public enum AlcEventType
public enum AlcGetString
public enum AlcHrtfStatus
public enum AlcInteger
public enum AlcOutputMode
public enum AlEventType
public enum AlDebugSource
public enum AlDebugType
public enum AlDebugSeverity
public enum AlObjectLabelIdentifier
public enum AlEffectType
public enum AlFilterType
public enum AlChorusWaveform
public enum AlFlangerWaveform
public enum AlRingModulatorWaveform
public enum AlVocalMorpherWaveform
public enum AlVocalMorpherPhoneme
public enum AlFrequencyShifterDirection
```
- **Behavior:** Typed views of the native `AL_*` and `ALC_*` constants. `AlError` and `AlcError` name the error codes read by `Al.GetError` and `Alc.GetError`. `AlFormat` covers the core, surround, B-format, IMA4, MSADPCM, and UHJ formats. `AlSourceState` is the source state returned by `AlSource.State`.
- **Verified** (`Brutal.OpenAl/Generated/Al/Enums/`, `Brutal.OpenAl/Generated/Alc/Enums/`).

### Namespace `Brutal.OpenAlApi.Params`

The namespace holds keyed parameter enums and five extension classes. Import it only for generic or data-driven code; the typed properties on the handles are the normal surface.

#### `SourceParams`, `ListenerParams`, `BufferParams`, `EffectParams`, `FilterParams`
```csharp
public static class SourceParams
{
    extension(AlSource source)
    {
        public void Set(AlSourcef param, float value);
        public float Get(AlSourcef param);
        public void Set(AlSourcei param, int value);
        public int Get(AlSourcei param);
        public void Set(AlSource3f param, float3 value);
        public float3 Get(AlSource3f param);
        public void Set(AlSourced param, double value);
        public double Get(AlSourced param);
        public void Set(AlSourcei64 param, long value);
        public long Get(AlSourcei64 param);
    }
}
```
- **Behavior:** `SourceParams` adds `Get`/`Set` overloads keyed by the five source parameter enums. `ListenerParams` adds statics keyed by `AlListenerf` and `AlListener3f`. `BufferParams` adds get-only `Get(AlBufferi)`. `EffectParams` and `FilterParams` add `Get`/`Set` keyed by each EFX parameter enum.
- **Verified** (`Brutal.OpenAl/Generated/Al/Params.gen.cs`, `SourceParams`, `ListenerParams`, `BufferParams`; `Brutal.OpenAl/Generated/Al/Efx/EfxParams.gen.cs`, `EffectParams`, `FilterParams`).

#### `DeviceParams`
```csharp
public static class DeviceParams
{
    extension(AlcDevice device)
    {
        public ReadOnlySpan<byte> GetString(AlcGetString param);
        public int Get(AlcInteger param);
    }

    extension(AlcCaptureDevice capture)
    {
        public ReadOnlySpan<byte> GetString(AlcGetString param);
        public int Get(AlcInteger param);
    }
}
```
- **Behavior:** Keyed device queries. The span overloads view the library-owned string and are valid only until the next ALC string query. The extension methods target the `AlcDevice` handle, so a `Device` object must be converted to `AlcDevice` first; C# does not apply the implicit conversion when binding an extension method.
- **Verified** (`Brutal.OpenAl/Manual/Params.cs`, `DeviceParams`; `Brutal.OpenAl/Manual/Alc.Wrapper.Internal.cs`, `GetStringUtf8`; `samples/Docs/DocsOpenAl.cs`, `AlcDevice deviceHandle = device`).

#### Keyed parameter enums
```csharp
public enum AlAutowahf
public enum AlBandpassf
public enum AlBufferi
public enum AlChorusf
public enum AlChorusi
public enum AlCompressori
public enum AlDedicatedDialoguef
public enum AlDedicatedLowFrequencyEffectf
public enum AlDistortionf
public enum AlEaxReverb3f
public enum AlEaxReverbf
public enum AlEaxReverbi
public enum AlEchof
public enum AlEqualizerf
public enum AlFlangerf
public enum AlFlangeri
public enum AlFrequencyShifterf
public enum AlFrequencyShifteri
public enum AlHighpassf
public enum AlListener3f
public enum AlListenerf
public enum AlLowpassf
public enum AlPitchShifteri
public enum AlReverbf
public enum AlReverbi
public enum AlRingModulatorf
public enum AlRingModulatori
public enum AlSource3f
public enum AlSourced
public enum AlSourcef
public enum AlSourcei
public enum AlSourcei64
public enum AlVocalMorpherf
public enum AlVocalMorpheri
```
- **Behavior:** One enum per native parameter family. The suffix names the getter or setter width (`f`, `i`, `3f`, `d`, `i64`). Members are the matching `AL_*` constants, with values in the enum appendix.
- **Verified** (`Brutal.OpenAl/Generated/Al/Enums/`, the 34 files named above).

## Generated bindings

Generator: `Brutal.OpenAl.Generate`, named in every generated file header (`// Generated by Brutal.OpenAl.Generate; do not edit by hand.`).

Native source: OpenAL Soft. The generated `ExtPointers` comment names `alext.h` as the source of the extension entry points, and the `NativeLoader` comment names the openal-soft shared-library files. **Verified** (`Brutal.OpenAl/Generated/Al/Al.Ext.gen.cs`, `ExtPointers`; `Brutal.OpenAl/Manual/NativeLoader.cs`, `Resolve`).

`Al.PInvoke` and `Alc.PInvoke` declare 107 and 21 `[LibraryImport(Dll)]` methods. `Al.PInvoke` also holds 36 extension methods and `Alc.PInvoke` 14, each dispatched through a cached `delegate* unmanaged[Cdecl]` resolved with `alcGetProcAddress` against the null device. A missing symbol leaves the pointer null, and the wrapper throws `AlExtensionException` before the call. **Verified** (`Brutal.OpenAl/Generated/Al/Al.PInvoke.gen.cs`, `Al.PInvoke`; `Brutal.OpenAl/Generated/Alc/Alc.PInvoke.gen.cs`, `Alc.PInvoke`; `Brutal.OpenAl/Generated/Al/Al.Ext.gen.cs`, `ExtPointers`; `Brutal.OpenAl/Generated/Alc/Alc.Ext.gen.cs`, `ExtPointers`).

The hand-written surface is the lifetime wrappers (`Device`, `Context`, `CaptureDevice`, `LoopbackDevice`), the handle types and their verbs, the EFX factories and typed wrappers, the error model, the callback bridges, and the object-name plural commands. The generated surface supplies the constants (682 in `Al.Constants`, 87 in `Alc.Constants`), the enums, the parameter properties, the plumbed raw entry points, and the `alcGetProcAddress` extension dispatch. **Verified** (`Brutal.OpenAl/Manual/`, `Brutal.OpenAl/Generated/`).

## Skipped public types

None. Every public type appears above. The package-only nested `Handle` types are recorded in `Package differences`.

## Full type index

[`openal.index.md`](openal.index.md) — generated by `python docs/tools/gen_type_index.py Brutal.OpenAl --output docs/api/openal.index.md --enums-output docs/api/openal.enums.md`.

Full enum member list with values: [`openal.enums.md`](openal.enums.md).

## Inferences

| Claim | Evidence | Confidence |
| --- | --- | --- |
| The generated P/Invoke set covers the entry points the generator was configured to bind, not every symbol the loaded openal-soft binary exports. | 107 `al*` and 21 `alc*` core imports against the extension symbols resolved at runtime; the loader resolves names dynamically, so extra exports can exist. | medium |
