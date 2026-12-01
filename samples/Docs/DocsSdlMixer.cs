/*
 * DocsSdlMixer
 *
 * Initializes SDL_mixer, probes the audio decoders before MIX_Init and after MIX_Quit, creates
 * a mixer that is not attached to an audio device, and drives it with MIX_Generate so no sound
 * card is needed. The run makes sine-wave audio and loads a generated WAV file, then plays it on
 * a tagged track and checks the tag registry (including a null untag that clears every tag), gain
 * and frequency properties, pause/resume/stop state, mixer lock and unlock, and the hand-written
 * callback bridge: post-mix and track-stopped callbacks plus exception capture on the audio
 * thread. It then opens a mixer on SDL's dummy audio device and confirms MIX_Generate refuses
 * it. Every object is destroyed in reverse creation order, then MIX_Quit runs.
 *
 * Prints SKIPPED and exits 0 when the SDL3_mixer native library is absent. Otherwise prints
 * PASS/FAIL per check and exits 1 when any check fails.
 */

#:property AllowUnsafeBlocks=true
#:package Ahwoo.Brutal.Sdl.Mixer@2026.10.3

using System.Buffers.Binary;
using Brutal.SdlApi;
using Brutal.SdlApi.Mixer;

static void Check(string name, bool condition)
{
    Console.WriteLine($"{(condition ? "PASS" : "FAIL")} {name}");
    if (!condition)
        Environment.ExitCode = 1;
}

static unsafe MixMixer CreateMixer(SdlAudioSpec spec) => SdlMixer.CreateMixer(&spec);

// 0xFFFFFFFF is SDL_AUDIO_DEVICE_DEFAULT_PLAYBACK.
static unsafe MixMixer CreateDeviceMixer(SdlAudioSpec spec) => SdlMixer.CreateMixerDevice(0xFFFF_FFFFu, &spec);

static unsafe void ReadFormat(MixMixer mixer, out SdlAudioSpec spec)
{
    var result = default(SdlAudioSpec);
    mixer.GetFormat(&result);
    spec = result;
}

static unsafe void ReadAudioFormat(MixAudio audio, out SdlAudioSpec spec)
{
    var result = default(SdlAudioSpec);
    audio.GetFormat(&result);
    spec = result;
}

static unsafe int Generate(MixMixer mixer, byte[] buffer)
{
    fixed (byte* pcm = buffer)
        return mixer.Generate(pcm, buffer.Length);
}

// 100 ms of a 440 Hz mono S16 wave at 48 kHz, written as a canonical WAV file.
static string WriteWav()
{
    const int SampleRate = 48_000;
    const int Frames = 4_800;
    var bytes = new byte[44 + Frames * 2];
    var span = bytes.AsSpan();
    "RIFF"u8.CopyTo(span);
    BinaryPrimitives.WriteInt32LittleEndian(span[4..], 36 + Frames * 2);
    "WAVEfmt "u8.CopyTo(span[8..]);
    BinaryPrimitives.WriteInt32LittleEndian(span[16..], 16);
    BinaryPrimitives.WriteInt16LittleEndian(span[20..], 1);
    BinaryPrimitives.WriteInt16LittleEndian(span[22..], 1);
    BinaryPrimitives.WriteInt32LittleEndian(span[24..], SampleRate);
    BinaryPrimitives.WriteInt32LittleEndian(span[28..], SampleRate * 2);
    BinaryPrimitives.WriteInt16LittleEndian(span[32..], 2);
    BinaryPrimitives.WriteInt16LittleEndian(span[34..], 16);
    "data"u8.CopyTo(span[36..]);
    BinaryPrimitives.WriteInt32LittleEndian(span[40..], Frames * 2);
    for (var i = 0; i < Frames; i++)
    {
        var sample = (short)(12_000 * Math.Sin(2 * Math.PI * 440 * i / SampleRate));
        BinaryPrimitives.WriteInt16LittleEndian(span[(44 + i * 2)..], sample);
    }

    var path = Path.Combine(Path.GetTempPath(), $"docs-sdl-mixer-{Environment.ProcessId}.wav");
    File.WriteAllBytes(path, bytes);
    return path;
}

int postMixCalls = 0;
int lastCallbackChannels = 0;
int lastCallbackSamples = 0;
int lastCallbackFreq = 0;
int trackStoppedCalls = 0;
MixTrack? stoppedTrack = null;
int throwOnce = 1;

// --- Native load -----------------------------------------------------------

int version;
try
{
    version = SdlMixer.Version();
}
catch (DllNotFoundException ex)
{
    Console.WriteLine($"SKIPPED: the SDL3_mixer native library is not loadable: {ex.Message}");
    return;
}

Console.WriteLine($"linked SDL_mixer version: 0x{version:X}");
Check("Version is positive", version > 0);

// --- Decoders before MIX_Init ---------------------------------------------

// The decoder table is built by MIX_Init. Until then the count reports -1 and no decoder
// name is available.
var preInitDecoders = SdlMixer.GetNumAudioDecoders();
var preInitDecoderError = Sdl.PInvoke.GetError();
Console.WriteLine($"audio decoders before Init: {preInitDecoders} ({preInitDecoderError})");
Check("audio decoders are not enumerable before Init", preInitDecoders == -1);
Check(
    "decoder enumeration before Init reports the missing MIX_Init",
    preInitDecoderError?.Contains("MIX_Init") == true
);
Check("no decoder name is available before Init", SdlMixer.GetAudioDecoder(0) is null);

// --- Init and decoder enumeration -----------------------------------------

SdlMixer.Init();
Check("Init returns without throwing", true);

var decoderCount = SdlMixer.GetNumAudioDecoders();
Console.WriteLine($"audio decoders: {decoderCount}");
Check("at least one audio decoder", decoderCount > 0);

var firstDecoder = SdlMixer.GetAudioDecoder(0);
Console.WriteLine($"decoder 0: {firstDecoder ?? "<null>"}");
Check("decoder 0 has a name", !string.IsNullOrEmpty(firstDecoder));
Check("decoder index past the end is null", SdlMixer.GetAudioDecoder(decoderCount) is null);

// --- Mixer with no audio device -------------------------------------------

var spec = new SdlAudioSpec { format = SdlAudioFormat.F32le, channels = 2, freq = 48_000 };
var mixer = CreateMixer(spec);
Check("CreateMixer returns a non-null handle", !mixer.IsNull());
Check("mixer pointer is non-null", mixer.Pointer.Value != 0);
Check("GetMixerProperties returns a property set", mixer.GetProperties() != 0);

ReadFormat(mixer, out var mixerSpec);
Check("GetMixerFormat format", mixerSpec.format == SdlAudioFormat.F32le);
Check("GetMixerFormat channels", mixerSpec.channels == 2);
Check("GetMixerFormat freq", mixerSpec.freq == 48_000);

mixer.SetGain(0.5f);
Check("SetMixerGain/GetMixerGain round trip", MathF.Abs(mixer.GetGain() - 0.5f) < 0.001f);
mixer.SetFrequencyRatio(2.0f);
Check(
    "SetMixerFrequencyRatio/GetMixerFrequencyRatio round trip",
    MathF.Abs(mixer.GetFrequencyRatio() - 2.0f) < 0.001f
);
mixer.SetFrequencyRatio(1.0f);

// --- Audio -----------------------------------------------------------------

var audio = SdlMixer.CreateSineWaveAudio(mixer, 440, 0.5f, 100);
Check("CreateSineWaveAudio returns a non-null handle", !audio.IsNull());
Check("sine audio GetDuration is 4,800 frames", audio.GetDuration() == 4_800);
Check("audio FramesToMS(4800)", audio.FramesToMS(4_800) == 100);
Check("audio MSToFrames(100)", audio.MSToFrames(100) == 4_800);
Check("GetAudioProperties returns a property set", audio.GetProperties() != 0);

ReadAudioFormat(audio, out var audioSpec);
Check("sine audio format is F32le", audioSpec.format == SdlAudioFormat.F32le);
Check("sine audio is mono", audioSpec.channels == 1);
Check("sine audio sample rate is 48 kHz", audioSpec.freq == 48_000);

var infinite = SdlMixer.CreateSineWaveAudio(mixer, 440, 0.5f, SdlMixer.Constants.DurationInfinite);
Check("infinite sine reports DurationInfinite", infinite.GetDuration() == SdlMixer.Constants.DurationInfinite);
infinite.Dispose();

var wavPath = WriteWav();
var wav = mixer.LoadAudio(wavPath, true);
Check("LoadAudio returns a non-null handle", !wav.IsNull());
Check("WAV duration is 4,800 frames", wav.GetDuration() == 4_800);
Check("WAV properties", wav.GetProperties() != 0);

// --- Tracks, tags, properties ---------------------------------------------

var track = mixer.CreateTrack();
Check("CreateTrack returns a non-null handle", !track.IsNull());
Check("GetTrackMixer returns the creating mixer", track.GetMixer().Pointer.Value == mixer.Pointer.Value);
Check("GetTrackProperties returns a property set", track.GetProperties() != 0);
Check("a fresh track has no audio", track.GetAudio().IsNull());
Check("a fresh track has no audio stream", track.GetAudioStream().IsNull());

track.SetAudio(audio);
Check("a sine-wave track input is not reported by GetTrackAudio", track.GetAudio().IsNull());

track.SetAudio(wav);
Check("GetTrackAudio reports a loaded audio", track.GetAudio().Pointer.Value == wav.Pointer.Value);
Check("an audio input is not an audio stream", track.GetAudioStream().IsNull());
track.SetLoops(0);
Check("SetTrackLoops/GetTrackLoops round trip", track.GetLoops() == 0);
track.SetGain(0.25f);
Check("SetTrackGain/GetTrackGain round trip", MathF.Abs(track.GetGain() - 0.25f) < 0.001f);

track.Tag("sfx");
Check("TagTrack/GetTrackTags round trip", track.GetTags() is ["sfx"]);
var tagged = mixer.GetTaggedTracks("sfx");
Check("GetTaggedTracks finds one track", tagged.Length == 1);
Check("GetTaggedTracks returns the tagged track", tagged[0].Pointer.Value == track.Pointer.Value);
Check("GetTaggedTracks on an unknown tag returns nothing", mixer.GetTaggedTracks("missing").Length == 0);
track.Untag("sfx");
Check("UntagTrack clears the tag", track.GetTags().Length == 0);

// A null tag is the documented way to drop every tag at once.
track.Tag("sfx");
track.Tag("music");
Check("a track carries two tags", track.GetTags().Length == 2);
Check(
    "the tagged-track registry knows both tags",
    mixer.GetTaggedTracks("sfx").Length == 1 && mixer.GetTaggedTracks("music").Length == 1
);
track.Untag(null!);
Check("UntagTrack with a null tag clears every tag", track.GetTags().Length == 0);
Check(
    "a null untag removes the track from every tag list",
    mixer.GetTaggedTracks("sfx").Length == 0 && mixer.GetTaggedTracks("music").Length == 0
);

// --- Generate and transport state -----------------------------------------

var buffer = new byte[4_800 * 8]; // 4,800 frames of F32 stereo
Check("Generate with nothing playing fills silence and returns 0", Generate(mixer, buffer) == 0);

track.Play(0);
Check("PlayTrack makes the track play", track.Playing());
Check("a playing track is not paused", !track.Paused());

var mixed = Generate(mixer, buffer);
Check("Generate returns mixed bytes while a track plays", mixed > 0);

Check("playback position advanced", track.GetPlaybackPosition() > 0);
Check("GetTrackFadeFrames is not negative", track.GetFadeFrames() >= 0);
Check("GetTrackRemaining is not negative", track.GetRemaining() >= 0);
Check("TrackMSToFrames(100)", track.MSToFrames(100) == 4_800);
Check("TrackFramesToMS(4800)", track.FramesToMS(4_800) == 100);

track.Pause();
Check("PauseTrack sets the paused state", track.Paused());
Check("a paused track is not playing", !track.Playing());
track.Resume();
Check("ResumeTrack clears the paused state", !track.Paused());
track.Stop(0);
Check("StopTrack clears the playing state", !track.Playing());

Check("static MSToFrames", SdlMixer.MSToFrames(48_000, 100) == 4_800);
Check("static FramesToMS", SdlMixer.FramesToMS(1_000, 1_000) == 1_000);

// --- Mixer lock ------------------------------------------------------------

mixer.Lock();
mixer.Unlock();
Check("LockMixer/UnlockMixer accept a non-null mixer", true);

var defaultMixer = default(MixMixer);
defaultMixer.Lock();
defaultMixer.Unlock();
Check("locking and unlocking a default mixer is a no-op", defaultMixer.IsNull());

// --- Callback bridge -------------------------------------------------------

SdlMixer.SetPostMixCallback(
    mixer,
    (MixMixer _, in SdlAudioSpec callbackSpec, Span<float> pcm) =>
    {
        postMixCalls++;
        lastCallbackChannels = callbackSpec.channels;
        lastCallbackSamples = pcm.Length;
        lastCallbackFreq = callbackSpec.freq;
    }
);
track.Play(0);
Generate(mixer, buffer);
Console.WriteLine($"post-mix callbacks: {postMixCalls}");
Check("post-mix callback fires during Generate", postMixCalls > 0);
Check("post-mix callback sees the mixer channel count", lastCallbackChannels == 2);
Check("post-mix callback sees the mixer sample rate", lastCallbackFreq == 48_000);
Check("post-mix span covers every float in the buffer", lastCallbackSamples == 4_800 * 2);

SdlMixer.SetPostMixCallback(
    mixer,
    (MixMixer _, in SdlAudioSpec _, Span<float> _) =>
    {
        if (Interlocked.Exchange(ref throwOnce, 0) == 1)
            throw new InvalidOperationException("docs sample callback failure");
    }
);
Generate(mixer, buffer);

var captured = false;
try
{
    SdlMixer.ThrowPendingCallbackExceptions();
}
catch (SdlCallbackException ex)
{
    captured = true;
    Console.WriteLine($"captured callback exception: {ex.Message}");
}
Check("a throwing audio-thread callback is captured and rethrown later", captured);

SdlMixer.SetPostMixCallback(mixer, null);
Check("clearing the post-mix callback leaves the mixer usable", mixer.GetGain() > 0f);

SdlMixer.SetTrackStoppedCallback(
    track,
    stopped =>
    {
        trackStoppedCalls++;
        stoppedTrack = stopped;
    }
);
var shortAudio = SdlMixer.CreateSineWaveAudio(mixer, 220, 0.25f, 10);
track.SetAudio(shortAudio);
track.SetLoops(0);
track.Play(0);
Generate(mixer, buffer);
Console.WriteLine($"track-stopped callbacks: {trackStoppedCalls}");
Check("track-stopped callback fires when the audio ends", trackStoppedCalls > 0);
Check(
    "track-stopped callback receives the track",
    stoppedTrack.HasValue && stoppedTrack.Value.Pointer.Value == track.Pointer.Value
);
Check("a finished, non-looping track stops", !track.Playing());
SdlMixer.SetTrackStoppedCallback(track, null);

// --- Device mixer rejects offline generation -------------------------------

// SDL's dummy audio driver backs the device, so the check needs no sound card. The hint has to
// land before the first device open: MIX_CreateMixerDevice initializes SDL's audio subsystem,
// and that is when SDL picks the driver. Override priority keeps a stray SDL_AUDIODRIVER from
// changing the result.
Check(
    "the dummy audio driver hint is accepted",
    Sdl.PInvoke.SetHintWithPriority(Sdl.Constants.HintAudioDriver, "dummy", SdlHintPriority.Override) != 0
);
var deviceMixer = CreateDeviceMixer(spec);
Check("CreateMixerDevice returns a non-null handle", !deviceMixer.IsNull());

var deviceGenerateResult = Generate(deviceMixer, buffer);
var deviceGenerateError = Sdl.PInvoke.GetError();
Console.WriteLine($"Generate on a device mixer: {deviceGenerateResult} ({deviceGenerateError})");
Check("Generate on a device mixer returns -1", deviceGenerateResult == -1);
Check(
    "Generate on a device mixer reports the device rejection",
    deviceGenerateError?.Contains("MIX_Generate") == true
);
deviceMixer.Destroy();

// --- Failure surfaces ------------------------------------------------------

var failedDecoder = false;
try
{
    SdlMixer.CreateAudioDecoder("definitely-not-a-real-file.wav", 0);
}
catch (SdlException ex)
{
    failedDecoder = true;
    Console.WriteLine($"decoder open failure: {ex.Message}");
}
Check("CreateAudioDecoder throws SdlException for a missing file", failedDecoder);

default(MixTrack).Dispose();
default(MixAudio).Dispose();
Check("Dispose on default handles is a no-op", true);

// --- Teardown --------------------------------------------------------------

shortAudio.Dispose();
track.Destroy();
Check("Destroy leaves the caller's copy non-null", !track.IsNull());
wav.Dispose();
audio.Dispose();
mixer.Destroy();
File.Delete(wavPath);
SdlMixer.Quit();
Check("Version still answers after Quit", SdlMixer.Version() > 0);
Check("audio decoders are not enumerable after Quit", SdlMixer.GetNumAudioDecoders() == -1);

Console.WriteLine(Environment.ExitCode == 0 ? "ALL CHECKS PASSED" : "CHECKS FAILED");
