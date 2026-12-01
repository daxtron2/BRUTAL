/*
 * DocsFmod
 *
 * Checks the hand-written Brutal.Fmod surface that needs no native binary, then loads the
 * FMOD Core runtime when it is present, creates and initializes a system, builds a short
 * mono16 tone in memory, creates a sound from it, plays it paused, and releases every
 * object in order. Prints SKIPPED and exits 0 when the native library is absent, and uses
 * OutputType.NoSound when no output driver exists.
 */

#:property AllowUnsafeBlocks=true
#:package Ahwoo.Brutal.Fmod@2026.10.4
#:package Ahwoo.Brutal.Core@2026.10.4

using System.Buffers.Binary;
using System.Runtime.InteropServices;
using Brutal.FmodApi;
using Brutal.FmodApi.Studio;

const int SampleRate = 48_000;
const int ToneFrames = 4_800;
const int BytesPerFrame = 2;

static void Check(string label, bool condition)
{
    Console.WriteLine($"{label}: {condition}");
    if (!condition)
        throw new InvalidOperationException($"Check failed: {label}");
}

// --- Hand-written surface, no native library needed -------------------------

Check("Fmod.VERSION is 0x00020308", Fmod.VERSION == 0x00020308);
Check("Result.Ok is zero", (int)Result.Ok == 0);
Check(
    "GetErrorString for ErrInvalidParam",
    Result.ErrInvalidParam.GetErrorString() == "An invalid parameter was passed to this function."
);

try
{
    Result.ErrInvalidParam.Check();
    throw new InvalidOperationException("Check did not throw.");
}
catch (FmodResultException ex)
{
    Console.WriteLine($"Result.Check message: {ex.Message}");
    Check("Check throws FmodResultException", ex.Message.StartsWith("ErrInvalidParam: ", StringComparison.Ordinal));
}

Result.Ok.Check();
Console.WriteLine("Result.Ok.Check returned");

var advanced = new AdvancedSettings();
Check("AdvancedSettings.CbSize", advanced.CbSize == Marshal.SizeOf<AdvancedSettings>());

var exInfo = CreateSoundExInfo.Default;
Check("CreateSoundExInfo.Default.CbSize", exInfo.CbSize == Marshal.SizeOf<CreateSoundExInfo>());
Check("CreateSoundExInfo.Default starts zeroed", exInfo.Length == 0 && exInfo.Format == SoundFormat.None);

unsafe
{
    Check("DspParameterDesc size", sizeof(DspParameterDesc) == 96);
    Check("DspParameterFft size", sizeof(DspParameterFft) == 264);
    Check("DspParameter3dAttributesMulti size", sizeof(DspParameter3dAttributesMulti) == 468);

    default(FileAsyncDoneFuncPtr).Invoke(null, Result.Ok);
}
Console.WriteLine("FileAsyncDoneFuncPtr.Invoke with a zero pointer returned");

Check("DspParameterDesc.Label offset", Marshal.OffsetOf<DspParameterDesc>("Label") == (nint)20);
Check("DspParameterFft.NumChannels offset", Marshal.OffsetOf<DspParameterFft>("NumChannels") == (nint)4);
Check("DspParameterFft.Spectrum offset", Marshal.OffsetOf<DspParameterFft>("Spectrum") == (nint)8);
Check(
    "DspParameter3dAttributesMulti.Weight offset",
    Marshal.OffsetOf<DspParameter3dAttributesMulti>("Weight") == (nint)388
);
Check(
    "DspParameter3dAttributesMulti.Absolute offset",
    Marshal.OffsetOf<DspParameter3dAttributesMulti>("Absolute") == (nint)420
);

Check("UserProperty.Name offset", Marshal.OffsetOf<UserProperty>("Name") == (nint)0);
Check("UserProperty.Type offset", Marshal.OffsetOf<UserProperty>("Type") == (nint)8);
Check(
    "UserProperty union members share offset 16",
    Marshal.OffsetOf<UserProperty>("IntValue") == (nint)16
        && Marshal.OffsetOf<UserProperty>("BoolValue") == (nint)16
        && Marshal.OffsetOf<UserProperty>("FloatValue") == (nint)16
        && Marshal.OffsetOf<UserProperty>("StringValue") == (nint)16
);

Check("ReverbProperties.Off.DecayTime", ReverbProperties.Off.DecayTime == 1000f);
Check("ReverbProperties.Off.WetLevel", ReverbProperties.Off.WetLevel == -80.0f);
Check("ReverbProperties.Generic.HighCut", ReverbProperties.Generic.HighCut == 14500f);
Check("ReverbProperties.Underwater.WetLevel", ReverbProperties.Underwater.WetLevel == 7.0f);
Check("ReverbProperties.City.Diffusion", ReverbProperties.City.Diffusion == 50f);

// --- Native library detection ----------------------------------------------

if (
    !NativeLibrary.TryLoad(
        "fmod",
        typeof(Fmod).Assembly,
        DllImportSearchPath.AssemblyDirectory,
        out var nativeHandle
    )
)
{
    Console.WriteLine(
        "SKIPPED: native fmod library not found next to Brutal.Fmod.dll; install the FMOD 2.03.08 Core runtime"
    );
    return;
}

try
{
    var system = Fmod.SystemCreate((uint)Fmod.VERSION);
    Check("SystemCreate returned a live handle", !system.IsNull());
    Console.WriteLine($"system pointer: 0x{system.Pointer.Value:X}");

    var driverResult = system.TryGetNumDrivers(out var drivers);
    Check("TryGetNumDrivers result", driverResult == Result.Ok);
    Console.WriteLine($"output drivers: {drivers}");

    if (drivers == 0)
    {
        system.SetOutput(OutputType.NoSound);
        Console.WriteLine("SKIPPED: playback (no audio output device); continuing with OutputType.NoSound");
    }

    system.SetSoftwareFormat(SampleRate, SpeakerMode.Stereo, 0);
    system.Init(32, InitFlags.Normal, 0);
    Console.WriteLine("system initialized");

    system.GetVersion(out var version, out var build);
    Console.WriteLine($"runtime version: 0x{version:X8} build: {build}");
    Check("runtime product version is 2", (version >> 16) == 0x0002);

    var pcm = BuildTone(ToneFrames);
    var soundInfo = CreateSoundExInfo.Default;
    soundInfo.Length = (uint)pcm.Length;
    soundInfo.NumChannels = 1;
    soundInfo.DefaultFrequency = SampleRate;
    soundInfo.Format = SoundFormat.Pcm16;

    var mode = Mode.OpenMemory | Mode.OpenRaw | Mode.CreateSample | Mode.LoopOff | Mode._2d;
    var createResult = system.TryCreateSound(pcm, mode, in soundInfo, out var sound);
    Check("TryCreateSound result", createResult == Result.Ok);
    Check("sound handle is live", !sound.IsNull());

    sound.GetFormat(out var soundType, out var soundFormat, out var channels, out var bits);
    Console.WriteLine($"sound format: type={soundType} format={soundFormat} channels={channels} bits={bits}");
    Check("sound format is raw pcm16", soundFormat == SoundFormat.Pcm16 && channels == 1 && bits == 16);
    Check("sound length in PCM bytes", sound.GetLength(TimeUnit.PcmBytes) == (uint)pcm.Length);
    Check("sound has no subsounds", sound.GetNumSubSounds() == 0);

    var playResult = system.TryPlaySound(sound, default, true, out var channel);
    Check("TryPlaySound result", playResult == Result.Ok);
    Check("channel handle is live", !channel.IsNull());

    channel.SetPaused(false);
    system.Update();
    Check("channel is playing", channel.IsPlaying());
    channel.Stop();

    sound.Release();
    Console.WriteLine("sound released");

    system.Close();
    system.Release();
    Console.WriteLine("system closed and released");
}
finally
{
    NativeLibrary.Free(nativeHandle);
}

Console.WriteLine("all fmod checks passed");

static byte[] BuildTone(int frames)
{
    var pcm = new byte[frames * BytesPerFrame];
    for (var i = 0; i < frames; i++)
    {
        var value = (short)(short.MaxValue * 0.25 * Math.Sin(2 * Math.PI * 440 * i / SampleRate));
        BinaryPrimitives.WriteInt16LittleEndian(pcm.AsSpan(i * BytesPerFrame), value);
    }
    return pcm;
}
