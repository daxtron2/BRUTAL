/*
 * DocsOpenAl
 *
 * Opens the default playback device, creates a context and makes it current, reads the
 * device and context strings, uploads a 440 Hz mono16 tone to a buffer, plays it from a
 * static source, and checks the source state, the buffer metadata, and the AL error
 * latch. Checks the latch model: the AL latch is per context and per thread and keeps
 * the first error, the ALC device latch keeps the last error, and null or deleted object
 * names latch AL_INVALID_NAME. Checks that the native delete rejects a buffer that is
 * still attached to a source. Creates EFX objects when ALC_EXT_EFX is present, renders
 * the same tone through a loopback device when ALC_SOFT_loopback is present, and
 * releases every object. Prints each observation and asserts it.
 */

#:property AllowUnsafeBlocks=true
#:package Ahwoo.Brutal.OpenAl@2026.10.3
#:package Ahwoo.Brutal.Core@2026.10.4
#:package Ahwoo.Brutal.Numerics@2026.10.2

using System.Buffers.Binary;
using System.Text;
using Brutal.Numerics;
using Brutal.OpenAlApi;
using Brutal.OpenAlApi.Params;

const int SampleRate = 48_000;
const int ToneHz = 440;
const int ToneFrames = SampleRate / 4; // 0.25 s
const int BytesPerFrame = 2; // mono16

static void Check(string label, bool condition)
{
    Console.WriteLine($"{label}: {condition}");
    if (!condition)
        throw new InvalidOperationException($"Check failed: {label}");
}

static byte[] BuildTone(int frames, double amplitude)
{
    var pcm = new byte[frames * BytesPerFrame];
    for (var i = 0; i < frames; i++)
    {
        var value = (short)(short.MaxValue * amplitude * Math.Sin(2 * Math.PI * ToneHz * i / SampleRate));
        BinaryPrimitives.WriteInt16LittleEndian(pcm.AsSpan(i * BytesPerFrame), value);
    }
    return pcm;
}

var device = Alc.OpenDevice();
Check("default device opened", !device.IsNull());

Console.WriteLine($"device specifier: {device.Specifier}");
Console.WriteLine($"device version: {device.MajorVersion}.{device.MinorVersion}");
Console.WriteLine($"device extensions ({device.Extensions.Count}): {string.Join(' ', device.Extensions)}");
Console.WriteLine($"device hrtf status: {device.HrtfStatus}");
Console.WriteLine($"device output mode: {device.OutputMode}");
Console.WriteLine($"device connected: {device.Connected}");

// DeviceParams extends the AlcDevice handle, and Device converts to it implicitly.
AlcDevice deviceHandle = device;
var deviceNameBytes = deviceHandle.GetString(AlcGetString.DeviceSpecifier);
Console.WriteLine($"DeviceParams.GetString: {Encoding.UTF8.GetString(deviceNameBytes)}");
Check("DeviceParams version matches property", deviceHandle.Get(AlcInteger.MajorVersion) == device.MajorVersion);

var defaultSpecifier = Alc.GetDefaultDeviceSpecifier();
Console.WriteLine($"default device specifier: {defaultSpecifier}");
Check("default device specifier is non-empty", !string.IsNullOrEmpty(defaultSpecifier));

var captureSpecifiers = Alc.GetCaptureDeviceSpecifiers();
Console.WriteLine($"capture devices ({captureSpecifiers.Length}): {string.Join(" | ", captureSpecifiers)}");

var context = device.CreateContext();
Context.MakeCurrent(context);
Check("context is current", Context.Current == context);
Check("context IsCurrent", context.IsCurrent);

// ALC_SOFT_device_clock reports through the device. Reading Latency while the device has
// no context (and so no sample rate) divides by zero inside openal-soft, so read it here.
Console.WriteLine($"device clock time: {device.ClockTime} ns, latency: {device.Latency} ns");
Check("device clock time is non-negative", device.ClockTime >= 0);
Check("device latency is non-negative", device.Latency >= 0);

Console.WriteLine($"AL_VENDOR: {Al.GetString(AlGetString.Vendor)}");
Console.WriteLine($"AL_VERSION: {Al.GetString(AlGetString.Version)}");
Console.WriteLine($"AL_RENDERER: {Al.GetString(AlGetString.Renderer)}");
Console.WriteLine($"AL extensions: {Al.GetExtensions().Length}");
Console.WriteLine($"distance model: {Al.DistanceModel}");
Console.WriteLine($"doppler factor: {Al.DopplerFactor}");
Console.WriteLine($"speed of sound: {Al.SpeedOfSound}");
Console.WriteLine($"resamplers ({Al.ResamplerNames.Length}): {string.Join(", ", Al.ResamplerNames)}");
Console.WriteLine($"default resampler: {Al.DefaultResampler}");
Console.WriteLine($"gain limit: {Al.GainLimit}");

Al.Listener.Position = new float3(0, 0, 0);
Al.Listener.Orientation = (new float3(0, 0, -1), new float3(0, 1, 0));
Check("listener position round-trips", Al.Listener.Position == new float3(0, 0, 0));
Check("listener orientation round-trips", Al.Listener.Orientation.At == new float3(0, 0, -1));

Check("no error after context setup", Al.GetError() == AlError.NoError);

var pcm = BuildTone(ToneFrames, 0.25);
var buffer = Al.GenBuffer();
Check("buffer name is live", buffer.IsValid());
buffer.SetData(AlFormat.Mono16, pcm, SampleRate);
Check("buffer frequency", buffer.Frequency == SampleRate);
Check("buffer bits", buffer.Bits == 16);
Check("buffer channels", buffer.Channels == 1);
Check("buffer size", buffer.Size == pcm.Length);
Console.WriteLine($"buffer: freq={buffer.Frequency} bits={buffer.Bits} channels={buffer.Channels} size={buffer.Size}");
Console.WriteLine($"buffer: byteLength={buffer.ByteLength} sampleLength={buffer.SampleLength} secLength={buffer.SecLength:F3}");

var source = Al.GenSource();
Check("source name is live", source.IsValid());
source.Buffer = buffer;
source.Gain = 0.5f;
source.Pitch = 1.0f;
source.Looping = false;
source.Position = new float3(0, 0, 0);
source.Velocity = new float3(0, 0, 0);
Check("source buffer is the uploaded buffer", source.Buffer.Name == buffer.Name);
Check("source type is static", source.Type == AlSourceType.Static);
Check("source state is initial", source.State == AlSourceState.Initial);
Check("source gain round-trips", MathF.Abs(source.Gain - 0.5f) < 1e-6f);

// A buffer that a source still references cannot be deleted. The native call latches
// AL_INVALID_OPERATION and the name stays live.
buffer.Delete();
var attachedDeleteError = Al.GetError();
Console.WriteLine($"delete attached buffer: {attachedDeleteError} (0x{(int)attachedDeleteError:X4})");
Check("attached buffer delete latches InvalidOperation", attachedDeleteError == AlError.InvalidOperation);
Check("attached buffer stays live", buffer.IsValid());

// A query on a deleted buffer name latches AL_INVALID_NAME; the query itself yields 0.
var scratch = Al.GenBuffer();
scratch.SetData(AlFormat.Mono16, pcm, SampleRate);
scratch.Delete();
Check("scratch buffer deleted", !scratch.IsValid());
var deletedFrequency = scratch.Frequency;
var deletedNameError = Al.GetError();
Console.WriteLine($"query deleted buffer: frequency={deletedFrequency}, error={deletedNameError} (0x{(int)deletedNameError:X4})");
Check("deleted buffer name latches InvalidName", deletedNameError == AlError.InvalidName);
Check("deleted buffer name latch is drained", Al.GetError() == AlError.NoError);

source.Play();
Check("source state after Play", source.State == AlSourceState.Playing);
Console.WriteLine($"source state: {source.State}, buffers queued: {source.BuffersQueued}");
Check("no error after Play", Al.GetError() == AlError.NoError);

Thread.Sleep(50);
Check("source still playing after 50 ms", source.State == AlSourceState.Playing);
source.Stop();
Check("source state after Stop", source.State == AlSourceState.Stopped);

// A negative gain is outside AL_GAIN's minimum of 0: the call latches AL_INVALID_VALUE,
// and GetError consumes it. ThrowIfError reads the same latch and throws.
source.Gain = -1f;
var latched = Al.GetError();
Console.WriteLine($"latched error after negative gain: {latched} (0x{(int)latched:X4})");
Check("negative gain latches InvalidValue", latched == AlError.InvalidValue);
Check("latch is consumed by GetError", Al.GetError() == AlError.NoError);

source.Gain = -1f;
try
{
    Al.ThrowIfError();
    throw new InvalidOperationException("ThrowIfError did not throw.");
}
catch (AlException ex)
{
    Console.WriteLine($"ThrowIfError: {ex.Error} - {ex.Message}");
    Check("ThrowIfError reports InvalidValue", ex.Error == AlError.InvalidValue);
}
Check("latch is consumed by ThrowIfError", Al.GetError() == AlError.NoError);

// The AL latch is per context and per thread and keeps the first error.
AlSource.Null.Stop(); // AL_INVALID_NAME
source.Gain = -1f; // AL_INVALID_VALUE
var firstLatch = Al.GetError();
Console.WriteLine($"two unread AL errors: first={firstLatch} (0x{(int)firstLatch:X4})");
Check("AL latch keeps the first error", firstLatch == AlError.InvalidName);
Check("AL latch drained after the first error", Al.GetError() == AlError.NoError);

// A second context on the same device has its own AL latch.
AlSource.Null.Stop(); // pending InvalidName on the first context
var otherContext = device.CreateContext();
Context.MakeCurrent(otherContext);
Check("second context starts with an empty AL latch", Al.GetError() == AlError.NoError);
Al.Listener.Gain = -1f; // the listener state belongs to the current (second) context
Check("second context latches its own error", Al.GetError() == AlError.InvalidValue);
Context.MakeCurrent(context);
Check("first context keeps its pending error", Al.GetError() == AlError.InvalidName);
Check("first context latch drained", Al.GetError() == AlError.NoError);
otherContext.Dispose();
Check("second context disposed", otherContext.IsNull());

// A second thread has its own AL latch even though this context is current process-wide.
AlSource.Null.Stop(); // pending InvalidName on this thread
var otherThreadError = AlError.NoError;
var latchThread = new Thread(() => otherThreadError = Al.GetError());
latchThread.Start();
latchThread.Join();
Console.WriteLine($"AL error read on a second thread: {otherThreadError} (0x{(int)otherThreadError:X4})");
Check("second thread sees an empty AL latch", otherThreadError == AlError.NoError);
Check("first thread keeps its pending error", Al.GetError() == AlError.InvalidName);
Check("first thread latch drained", Al.GetError() == AlError.NoError);

// The ALC latch is per device and keeps the last error. The generated entry point is used
// directly because no wrapper takes a caller-supplied size or an unknown enum.
unsafe
{
    var value = 0;
    Alc.PInvoke.GetIntegerv(deviceHandle, 0x1234, 1, &value); // ALC_INVALID_ENUM
    Alc.PInvoke.GetIntegerv(deviceHandle, (int)AlcInteger.MajorVersion, 0, &value); // ALC_INVALID_VALUE
    var lastAlcError = device.GetError();
    Console.WriteLine($"two unread ALC errors: last={lastAlcError} (0x{(int)lastAlcError:X4})");
    Check("ALC latch keeps the last error", lastAlcError == AlcError.InvalidValue);
    Check("ALC latch drained", device.GetError() == AlcError.NoError);

    Alc.PInvoke.GetIntegerv(deviceHandle, (int)AlcInteger.MajorVersion, 0, &value); // ALC_INVALID_VALUE
    Alc.PInvoke.GetIntegerv(deviceHandle, 0x1234, 1, &value); // ALC_INVALID_ENUM
    Check("ALC latch follows call order", device.GetError() == AlcError.InvalidEnum);
    Check("ALC latch drained again", device.GetError() == AlcError.NoError);
    Check("device errors leave the global ALC latch empty", Alc.GetError() == AlcError.NoError);
}

if (device.IsExtensionPresent("ALC_EXT_EFX"))
{
    var efx = device.Efx;
    Console.WriteLine($"EFX version: {efx.EfxMajorVersion}.{efx.EfxMinorVersion}, max sends: {efx.MaxAuxiliarySends}");
    Check("EFX version is at least 1.0", efx.EfxMajorVersion >= 1);

    var reverb = efx.CreateReverb();
    Check("reverb effect type", reverb.Effect.Type == AlEffectType.Reverb);
    reverb.Density = 0.5f;
    reverb.DecayTime = 1.0f;
    Check("reverb density round-trips", MathF.Abs(reverb.Density - 0.5f) < 1e-6f);

    var slot = efx.CreateAuxiliaryEffectSlot();
    Check("slot is live", slot.IsValid());
    slot.Load(reverb.Effect);
    Check("slot holds the effect", slot.Effect.Name == reverb.Effect.Name);
    slot.Gain = 0.5f;
    Check("slot gain round-trips", MathF.Abs(slot.Gain - 0.5f) < 1e-6f);
    source.SetAuxiliarySend(slot, 0);
    Al.ThrowIfError();
    Console.WriteLine("auxiliary send attached without an AL error");

    source.SetAuxiliarySend(AlAuxiliaryEffectSlot.Null, 0);
    slot.Load(AlEffect.Null);
    slot.Delete();
    reverb.Delete();
    Check("slot deleted", !slot.IsValid());
    Check("effect deleted", !reverb.Effect.IsValid());

    // openal-soft 1.25.2 does not reject deleting an effect that a slot still holds: the
    // delete latches no AL error, the effect name dies, and the slot keeps naming it until
    // it is reloaded. (A buffer attached to a source is rejected instead; see above.)
    var attachedReverb = efx.CreateReverb();
    var attachedSlot = efx.CreateAuxiliaryEffectSlot();
    attachedSlot.Load(attachedReverb.Effect);
    attachedReverb.Effect.Delete();
    var attachedEffectError = Al.GetError();
    Console.WriteLine($"delete attached effect: {attachedEffectError} (0x{(int)attachedEffectError:X4}), slot effect live: {attachedSlot.Effect.IsValid()}");
    Check("attached effect delete latches no error", attachedEffectError == AlError.NoError);
    Check("attached effect name dies", !attachedReverb.Effect.IsValid());
    Check("slot still names the deleted effect", !attachedSlot.Effect.IsValid());
    attachedSlot.Load(AlEffect.Null);
    Check("reloading the slot clears its effect", attachedSlot.Effect.IsNull());
    attachedSlot.Delete();
    Check("attached-test slot deleted", !attachedSlot.IsValid());

    // A filter attached to a source send behaves the same way: the delete is accepted.
    var attachedFilter = efx.CreateLowpass();
    var filterSlot = efx.CreateAuxiliaryEffectSlot();
    var filterReverb = efx.CreateReverb();
    filterSlot.Load(filterReverb.Effect);
    source.SetAuxiliarySend(filterSlot, 0, attachedFilter.Filter);
    Check("filter attached to a send", Al.GetError() == AlError.NoError);
    attachedFilter.Filter.Delete();
    var attachedFilterError = Al.GetError();
    Console.WriteLine($"delete attached filter: {attachedFilterError} (0x{(int)attachedFilterError:X4})");
    Check("attached filter delete latches no error", attachedFilterError == AlError.NoError);
    Check("attached filter name dies", !attachedFilter.Filter.IsValid());
    source.SetAuxiliarySend(AlAuxiliaryEffectSlot.Null, 0);
    filterReverb.Delete();
    filterSlot.Delete();
    Check("attached-filter slot deleted", !filterSlot.IsValid());
}
else
{
    Console.WriteLine("ALC_EXT_EFX not reported by the device; EFX checks skipped.");
}

if (Alc.IsExtensionPresent("ALC_SOFT_loopback"))
{
    var loopback = LoopbackDevice.Open();
    Check("loopback device opened", !loopback.IsNull());
    Check(
        "loopback supports 48 kHz stereo float",
        loopback.IsRenderFormatSupported(SampleRate, AlcChannelLayout.Stereo, AlcSampleType.Float)
    );

    ReadOnlySpan<(AlcContextAttribute Attribute, int Value)> attributes =
    [
        (AlcContextAttribute.Frequency, SampleRate),
        (AlcContextAttribute.FormatChannels, (int)AlcChannelLayout.Stereo),
        (AlcContextAttribute.FormatType, (int)AlcSampleType.Float),
    ];
    var loopbackContext = loopback.CreateContext(new Context.CreateInfo { Attributes = attributes });
    Context.MakeCurrent(loopbackContext);

    var loopbackBuffer = Al.GenBuffer();
    loopbackBuffer.SetData(AlFormat.Mono16, pcm, SampleRate);
    var loopbackSource = Al.GenSource();
    loopbackSource.Buffer = loopbackBuffer;
    loopbackSource.Play();
    Check("loopback source playing", loopbackSource.State == AlSourceState.Playing);

    const int RenderFrames = 4_800; // 0.1 s
    var rendered = new float[RenderFrames * 2];
    loopback.Render(rendered, RenderFrames);

    var peak = 0f;
    var energy = 0d;
    foreach (var sample in rendered)
    {
        peak = MathF.Max(peak, MathF.Abs(sample));
        energy += sample * sample;
    }
    var rms = Math.Sqrt(energy / rendered.Length);
    Console.WriteLine($"loopback rendered {RenderFrames} stereo frames: peak={peak:F4} rms={rms:F4}");
    Check("loopback render produced signal", peak > 0.01f);
    Check("loopback render stays within full scale", peak <= 1.0f);
    Check("no AL error after render", Al.GetError() == AlError.NoError);

    loopbackSource.Stop();
    loopbackSource.Buffer = AlBuffer.Null;
    loopbackSource.Delete();
    loopbackBuffer.Delete();
    loopbackContext.Dispose();
    loopback.Close();
    Check("loopback device closed", loopback.IsNull());
}
else
{
    Console.WriteLine("ALC_SOFT_loopback not reported; loopback render checks skipped.");
}

// Detach the current context before destroying it, then confirm the documented
// no-context error behavior of alGetError.
Context.MakeCurrent(null);
Check("no current context", Context.Current is null);
var noContextError = Al.GetError();
Console.WriteLine($"Al.GetError with no current context: {noContextError} (0x{(int)noContextError:X4})");
Check("no-context GetError is InvalidOperation", noContextError == AlError.InvalidOperation);

source.Buffer = AlBuffer.Null;
source.Delete();
buffer.Delete();
Check("source deleted", !source.IsValid());
Check("buffer deleted", !buffer.IsValid());

context.Dispose();
Check("context disposed", context.IsNull());

device.Close();
Check("device closed", device.IsNull());

Console.WriteLine("all openal checks passed");
