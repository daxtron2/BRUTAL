/*
 * DocsSdlImage
 *
 * Loads and saves images with the pinned SDL_image package. The run checks the
 * bundled native version, the hand-written error wrappers, BMP/PNG/JPG/TGA/
 * ICO/CUR round-trips, PNM/QOI/SVG fixtures, IOStream format detection on
 * seekable and non-seekable streams, XPM array decoding, animation encoder and
 * decoder timebases, decoder reset and status transitions, the clipboard image
 * path, an animated cursor, a renderer texture load, and a GPU texture load.
 *
 * Prints SKIPPED and exits 0 when the native library is missing. Otherwise it
 * prints PASS/FAIL per check and exits nonzero when any check fails.
 */

#:property AllowUnsafeBlocks=true
#:package Ahwoo.BRUTAL.Sdl.Image@2026.10.3

using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using Brutal.SdlApi;
using Brutal.SdlApi.Image;

static void Check(string name, bool condition)
{
    Console.WriteLine($"{(condition ? "PASS" : "FAIL")} {name}");
    if (!condition)
        Environment.ExitCode = 1;
}

static bool IsMissingNative(Exception exception)
{
    for (var current = exception; current is not null; current = current.InnerException)
    {
        if (current is DllNotFoundException)
            return true;
    }
    return false;
}

try
{
    _ = SdlImage.Version();
}
catch (Exception ex) when (IsMissingNative(ex))
{
    Console.WriteLine($"SKIPPED: the SDL3_image native library is not loadable: {ex.Message}");
    return;
}

unsafe
{
    var work = Path.Combine(Path.GetTempPath(), "brutal-docs-sdl-image");
    Directory.CreateDirectory(work);

    try
    {
        // --- Native version and generated constants -------------------------

        var version = SdlImage.Version();
        Console.WriteLine($"IMG_Version={version}");
        Check("Version reports an SDL_image 3.4 value", version >= 3_004_000 && version < 3_005_000);
        Check(
            "Constants expose the metadata title property",
            SdlImage.Constants.PropMetadataTitleString == "SDL_image.metadata.title"
        );
        Check(
            "Constants expose the loop-count property",
            SdlImage.Constants.PropMetadataLoopCountNumber == "SDL_image.metadata.loop_count"
        );
        Check(
            "decoder GIF num-colors constant carries the encoder property key",
            SdlImage.Constants.PropAnimationDecoderCreateGifNumColorsNumber
                == "SDL_image.animation_encoder.create.gif.num_colors"
        );
        Check(
            "ImgAnimationDecoderStatus values are Invalid=-1, Ok=0, Failed=1, Complete=2",
            (int)ImgAnimationDecoderStatus.Invalid == -1
                && (int)ImgAnimationDecoderStatus.Ok == 0
                && (int)ImgAnimationDecoderStatus.Failed == 1
                && (int)ImgAnimationDecoderStatus.Complete == 2
        );

        // --- Failure path ---------------------------------------------------

        var missing = Path.Combine(work, "missing.png");
        try
        {
            _ = SdlImage.Load(missing);
            Check("Load throws on a missing file", false);
        }
        catch (SdlException ex)
        {
            Check("Load throws SdlException with the IMG_Load context", ex.Message.StartsWith("IMG_Load failed"));
        }
        Check("PInvoke.Load returns null on a missing file", SdlImage.PInvoke.Load(missing) == null);

        // --- Surface source for the save paths ------------------------------

        var surface = Sdl.PInvoke.CreateSurface(4, 3, SdlPixelFormat.Rgba32);
        Check("CreateSurface returns a 4x3 surface", surface != null && surface->w == 4 && surface->h == 3);
        var fill = new SdlRect { x = 0, y = 0, w = 4, h = 3 };
        Check("FillSurfaceRect fills the surface", Sdl.PInvoke.FillSurfaceRect(surface, &fill, 0xFF0000FF) != 0);

        // --- BMP round trip -------------------------------------------------

        var bmpPath = Path.Combine(work, "roundtrip.bmp");
        SdlImage.SaveBMP(surface, bmpPath);
        Check("SaveBMP writes a file", File.Exists(bmpPath) && new FileInfo(bmpPath).Length > 0);
        var bmp = SdlImage.Load(bmpPath);
        Check("Load reads the saved BMP at 4x3", bmp != null && bmp->w == 4 && bmp->h == 3);
        byte r = 0,
            g = 0,
            b = 0,
            a = 0;
        Check(
            "Load preserves the red pixel",
            Sdl.PInvoke.ReadSurfacePixel(bmp, 0, 0, &r, &g, &b, &a) != 0
                && r == 255
                && g == 0
                && b == 0
                && a == 255
        );
        Sdl.PInvoke.DestroySurface(bmp);

        // --- Format detection and IOStream loading --------------------------

        var io = Sdl.PInvoke.IOFromFile(bmpPath, "rb");
        Check("IOFromFile opens the BMP", io != 0);
        Check("IsBMP detects the stream", SdlImage.IsBMP(io));
        Check("IsBMP leaves the stream at position 0", Sdl.PInvoke.TellIO(io) == 0);
        var fromIo = SdlImage.LoadBMPIO(io);
        Check("LoadBMPIO decodes the stream", fromIo != null && fromIo->w == 4 && fromIo->h == 3);
        Sdl.PInvoke.DestroySurface(fromIo);
        Sdl.PInvoke.CloseIO(io);

        var typedIo = Sdl.PInvoke.IOFromFile(bmpPath, "rb");
        var typed = SdlImage.LoadTypedIO(typedIo, true, "BMP");
        Check("LoadTypedIO decodes and closes the stream", typed != null && typed->w == 4);
        Sdl.PInvoke.DestroySurface(typed);

        // --- Non-seekable streams -------------------------------------------

        var bmpBytes = File.ReadAllBytes(bmpPath);
        NonSeekStream.Reset(bmpBytes);
        var streamInterface = new SdlIOStreamInterface
        {
            version = (uint)sizeof(SdlIOStreamInterface),
            size = &NonSeekStream.Size,
            seek = &NonSeekStream.Seek,
            read = &NonSeekStream.Read,
            write = &NonSeekStream.Write,
            flush = &NonSeekStream.Flush,
            close = &NonSeekStream.Close,
        };

        var probeStream = Sdl.PInvoke.OpenIO(&streamInterface, null);
        Check("OpenIO creates a readable stream", probeStream != 0);
        Check("IsBMP detects the BMP on a non-seekable stream", SdlImage.IsBMP(probeStream));
        Sdl.PInvoke.CloseIO(probeStream);

        NonSeekStream.Reset(bmpBytes);
        var loadStream = Sdl.PInvoke.OpenIO(&streamInterface, null);
        Sdl.PInvoke.ClearError();
        Check("LoadBMPIO fails on a non-seekable stream", SdlImage.PInvoke.LoadBMPIO(loadStream) == null);
        Sdl.PInvoke.CloseIO(loadStream);

        // --- PNG and JPG ----------------------------------------------------

        var pngPath = Path.Combine(work, "roundtrip.png");
        SdlImage.SavePNG(surface, pngPath);
        var png = SdlImage.Load(pngPath);
        Check("SavePNG and Load round-trip the PNG", png != null && png->w == 4 && png->h == 3);
        Sdl.PInvoke.DestroySurface(png);
        var pngIo = Sdl.PInvoke.IOFromFile(pngPath, "rb");
        Check("IsPNG detects the PNG stream", SdlImage.IsPNG(pngIo));
        Sdl.PInvoke.CloseIO(pngIo);

        var jpgPath = Path.Combine(work, "roundtrip.jpg");
        SdlImage.SaveJPG(surface, jpgPath, 90);
        var jpg = SdlImage.Load(jpgPath);
        Check("SaveJPG and Load round-trip the JPG", jpg != null && jpg->w == 4 && jpg->h == 3);
        Sdl.PInvoke.DestroySurface(jpg);

        // --- TGA, ICO, and CUR saves ----------------------------------------

        var tgaPath = Path.Combine(work, "roundtrip.tga");
        SdlImage.SaveTGA(surface, tgaPath);
        var tgaIo = Sdl.PInvoke.IOFromFile(tgaPath, "rb");
        var tga = SdlImage.LoadTGAIO(tgaIo);
        Check("SaveTGA and LoadTGAIO round-trip the TGA", tga != null && tga->w == 4 && tga->h == 3);
        if (tga != null)
            Sdl.PInvoke.DestroySurface(tga);
        Sdl.PInvoke.CloseIO(tgaIo);

        var icoPath = Path.Combine(work, "roundtrip.ico");
        SdlImage.SaveICO(surface, icoPath);
        var icoIo = Sdl.PInvoke.IOFromFile(icoPath, "rb");
        var ico = SdlImage.LoadICOIO(icoIo);
        Check("SaveICO and LoadICOIO round-trip the ICO", ico != null && ico->w == 4 && ico->h == 3);
        if (ico != null)
            Sdl.PInvoke.DestroySurface(ico);
        Sdl.PInvoke.CloseIO(icoIo);

        var curPath = Path.Combine(work, "roundtrip.cur");
        SdlImage.SaveCUR(surface, curPath);
        var curIo = Sdl.PInvoke.IOFromFile(curPath, "rb");
        var cur = SdlImage.LoadCURIO(curIo);
        Check("SaveCUR and LoadCURIO round-trip the CUR", cur != null && cur->w == 4 && cur->h == 3);
        if (cur != null)
            Sdl.PInvoke.DestroySurface(cur);
        Sdl.PInvoke.CloseIO(curIo);

        // --- PNM, QOI, and SVG fixtures -------------------------------------

        var pnmPath = Path.Combine(work, "fixture.pnm");
        File.WriteAllText(
            pnmPath,
            "P6\n2 2\n255\n" + string.Concat(Enumerable.Repeat("\xff\x00\x00", 4)),
            Encoding.Latin1
        );
        var pnmIo = Sdl.PInvoke.IOFromFile(pnmPath, "rb");
        Check("IsPNM detects the PPM fixture", SdlImage.IsPNM(pnmIo));
        var pnm = SdlImage.LoadPNMIO(pnmIo);
        Check("LoadPNMIO decodes a 2x2 PPM", pnm != null && pnm->w == 2 && pnm->h == 2);
        if (pnm != null)
            Sdl.PInvoke.DestroySurface(pnm);
        Sdl.PInvoke.CloseIO(pnmIo);

        // A 1x1 RGBA QOI: header, one RGB-style pixel op, and the end marker.
        byte[] qoiBytes =
        [
            (byte)'q', (byte)'o', (byte)'i', (byte)'f', 0, 0, 0, 1, 0, 0, 0, 1, 4, 0,
            0xFF, 255, 0, 0, 255,
            0, 0, 0, 0, 0, 0, 0, 1,
        ];
        var qoiPath = Path.Combine(work, "fixture.qoi");
        File.WriteAllBytes(qoiPath, qoiBytes);
        var qoiIo = Sdl.PInvoke.IOFromFile(qoiPath, "rb");
        Check("IsQOI detects the QOI fixture", SdlImage.IsQOI(qoiIo));
        var qoi = SdlImage.LoadQOIIO(qoiIo);
        Check("LoadQOIIO decodes a 1x1 QOI", qoi != null && qoi->w == 1 && qoi->h == 1);
        if (qoi != null)
            Sdl.PInvoke.DestroySurface(qoi);
        Sdl.PInvoke.CloseIO(qoiIo);

        var svgPath = Path.Combine(work, "fixture.svg");
        File.WriteAllText(
            svgPath,
            "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"4\" height=\"2\">"
                + "<rect width=\"4\" height=\"2\" fill=\"#ff0000\"/></svg>",
            Encoding.UTF8
        );
        var svgIo = Sdl.PInvoke.IOFromFile(svgPath, "rb");
        Check("IsSVG detects the SVG fixture", SdlImage.IsSVG(svgIo));
        Sdl.PInvoke.SeekIO(svgIo, 0, SdlIOWhence.Set);
        var svg = SdlImage.LoadSVGIO(svgIo);
        Check("LoadSVGIO decodes the 4x2 SVG", svg != null && svg->w == 4 && svg->h == 2);
        if (svg != null)
            Sdl.PInvoke.DestroySurface(svg);
        Sdl.PInvoke.CloseIO(svgIo);

        var sizedSvgIo = Sdl.PInvoke.IOFromFile(svgPath, "rb");
        var sizedSvg = SdlImage.LoadSizedSVGIO(sizedSvgIo, 8, 4);
        Check("LoadSizedSVGIO renders the SVG at 8x4", sizedSvg != null && sizedSvg->w == 8 && sizedSvg->h == 4);
        if (sizedSvg != null)
            Sdl.PInvoke.DestroySurface(sizedSvg);
        Sdl.PInvoke.CloseIO(sizedSvgIo);

        // --- XPM array (raw PInvoke surface only) ---------------------------

        string[] xpmLines = ["4 1 2 1", "a c #ff0000", "b c #0000ff", "abab"];
        var xpmPointers = new byte*[xpmLines.Length + 1];
        var pinned = new GCHandle[xpmLines.Length];
        try
        {
            for (var i = 0; i < xpmLines.Length; i++)
            {
                var bytes = Encoding.ASCII.GetBytes(xpmLines[i] + "\0");
                pinned[i] = GCHandle.Alloc(bytes, GCHandleType.Pinned);
                xpmPointers[i] = (byte*)pinned[i].AddrOfPinnedObject();
            }
            xpmPointers[xpmLines.Length] = null;
            fixed (byte** xpm = xpmPointers)
            {
                var xpmSurface = SdlImage.PInvoke.ReadXPMFromArray(xpm);
                Check("ReadXPMFromArray decodes a 4x1 image", xpmSurface != null && xpmSurface->w == 4 && xpmSurface->h == 1);
                if (xpmSurface != null)
                    Sdl.PInvoke.DestroySurface(xpmSurface);
            }
        }
        finally
        {
            foreach (var handle in pinned)
            {
                if (handle.IsAllocated)
                    handle.Free();
            }
        }

        // --- Animation encoder and decoder ----------------------------------

        var gifPath = Path.Combine(work, "animation.gif");
        var encoder = SdlImage.CreateAnimationEncoder(gifPath);
        Check("CreateAnimationEncoder returns a live handle", !encoder.IsNull());
        Check("AddAnimationEncoderFrame accepts the surface", encoder.AddFrame(surface, 100));
        Check("CloseAnimationEncoder finishes the file", encoder.Close());

        var animation = SdlImage.LoadAnimation(gifPath);
        Check(
            "LoadAnimation reports one 4x3 frame",
            animation != null && animation->w == 4 && animation->h == 3 && animation->count == 1
        );
        Check(
            "LoadAnimation reports the frame delay",
            animation->delays != null && animation->delays[0] == 100
        );
        SdlImage.FreeAnimation(animation);

        var decoder = SdlImage.CreateAnimationDecoder(gifPath);
        Check("CreateAnimationDecoder returns a live handle", !decoder.IsNull());
        Check("a new decoder reports Ok", decoder.GetStatus() == ImgAnimationDecoderStatus.Ok);
        SdlSurface* frame = null;
        ulong duration = 0;
        Check(
            "GetAnimationDecoderFrame returns the first frame",
            decoder.GetFrame(&frame, out duration) && duration == 100 && frame != null && frame->w == 4
        );
        if (frame != null)
            Sdl.PInvoke.DestroySurface(frame);
        Check(
            "a second GetAnimationDecoderFrame fails at the end",
            !decoder.GetFrame(&frame, out _)
        );
        Check("the decoder reports Complete after the last frame", decoder.GetStatus() == ImgAnimationDecoderStatus.Complete);
        Check("CloseAnimationDecoder succeeds", decoder.Close());

        // --- Timebase, reset, and status transitions ------------------------

        var twoFramePath = Path.Combine(work, "two-frame.gif");
        var encoderProps = Sdl.PInvoke.CreateProperties();
        try
        {
            Sdl.PInvoke.SetStringProperty(encoderProps, SdlImage.Constants.PropAnimationEncoderCreateTypeString, "GIF");
            Sdl.PInvoke.SetStringProperty(
                encoderProps,
                SdlImage.Constants.PropAnimationEncoderCreateFilenameString,
                twoFramePath
            );
            Sdl.PInvoke.SetNumberProperty(
                encoderProps,
                SdlImage.Constants.PropAnimationEncoderCreateTimebaseNumeratorNumber,
                1
            );
            Sdl.PInvoke.SetNumberProperty(
                encoderProps,
                SdlImage.Constants.PropAnimationEncoderCreateTimebaseDenominatorNumber,
                10
            );
            var timebaseEncoder = SdlImage.CreateAnimationEncoderWithProperties(encoderProps);
            Check("CreateAnimationEncoderWithProperties returns a live handle", !timebaseEncoder.IsNull());
            Check("the 1/10 timebase encoder accepts a 5-unit frame", timebaseEncoder.AddFrame(surface, 5));
            Check("the 1/10 timebase encoder accepts a 3-unit frame", timebaseEncoder.AddFrame(surface, 3));
            Check("CloseAnimationEncoder writes the two-frame GIF", timebaseEncoder.Close());
        }
        finally
        {
            Sdl.PInvoke.DestroyProperties(encoderProps);
        }

        var twoFrame = SdlImage.LoadAnimation(twoFramePath);
        Check(
            "encoder timebase 1/10 turns durations 5 and 3 into 500 and 300 ms",
            twoFrame != null
                && twoFrame->count == 2
                && twoFrame->delays[0] == 500
                && twoFrame->delays[1] == 300
        );
        if (twoFrame != null)
            SdlImage.FreeAnimation(twoFrame);

        // SDL_image 3.4.4 reads the encoder-named timebase keys when it creates a
        // decoder, so the decoder-named keys leave the delay unchanged.
        ImgAnimationDecoder TimebaseDecoder(bool decoderKeys)
        {
            var props = Sdl.PInvoke.CreateProperties();
            Sdl.PInvoke.SetStringProperty(props, SdlImage.Constants.PropAnimationDecoderCreateTypeString, "GIF");
            Sdl.PInvoke.SetStringProperty(
                props,
                SdlImage.Constants.PropAnimationDecoderCreateFilenameString,
                twoFramePath
            );
            Sdl.PInvoke.SetNumberProperty(
                props,
                decoderKeys
                    ? SdlImage.Constants.PropAnimationDecoderCreateTimebaseNumeratorNumber
                    : SdlImage.Constants.PropAnimationEncoderCreateTimebaseNumeratorNumber,
                1
            );
            Sdl.PInvoke.SetNumberProperty(
                props,
                decoderKeys
                    ? SdlImage.Constants.PropAnimationDecoderCreateTimebaseDenominatorNumber
                    : SdlImage.Constants.PropAnimationEncoderCreateTimebaseDenominatorNumber,
                10
            );
            var result = SdlImage.CreateAnimationDecoderWithProperties(props);
            Sdl.PInvoke.DestroyProperties(props);
            return result;
        }

        ulong ReadFirstFrameDuration(ImgAnimationDecoder target)
        {
            SdlSurface* decoded = null;
            ulong duration = 0;
            var read = target.GetFrame(&decoded, out duration);
            if (decoded != null)
                Sdl.PInvoke.DestroySurface(decoded);
            return read ? duration : 0;
        }

        var decoderNamed = TimebaseDecoder(true);
        Check(
            "1/10 decoder-named timebase keys keep the 500 ms delay",
            ReadFirstFrameDuration(decoderNamed) == 500
        );
        Check("CloseAnimationDecoder closes the decoder-named handle", decoderNamed.Close());
        var encoderNamed = TimebaseDecoder(false);
        Check(
            "1/10 encoder-named timebase keys return a 5-unit delay",
            ReadFirstFrameDuration(encoderNamed) == 5
        );
        Check("CloseAnimationDecoder closes the encoder-named handle", encoderNamed.Close());

        var twoFrameDecoder = SdlImage.CreateAnimationDecoder(twoFramePath);
        Check("GetAnimationDecoderProperties returns a live property set", twoFrameDecoder.GetProperties() != 0);
        Check("a new two-frame decoder reports Ok", twoFrameDecoder.GetStatus() == ImgAnimationDecoderStatus.Ok);
        Check("the first frame reports a 500 ms duration", ReadFirstFrameDuration(twoFrameDecoder) == 500);
        Check("the decoder reports Ok between two frames", twoFrameDecoder.GetStatus() == ImgAnimationDecoderStatus.Ok);
        Check("the second frame reports a 300 ms duration", ReadFirstFrameDuration(twoFrameDecoder) == 300);
        Check(
            "the decoder still reports Ok after the last frame",
            twoFrameDecoder.GetStatus() == ImgAnimationDecoderStatus.Ok
        );
        SdlSurface* endFrame = null;
        Sdl.PInvoke.ClearError();
        Check("a third GetAnimationDecoderFrame returns false", !twoFrameDecoder.GetFrame(&endFrame, out _));
        Check("the exhausted decoder reports Complete", twoFrameDecoder.GetStatus() == ImgAnimationDecoderStatus.Complete);
        Check("the end of the animation leaves the SDL error empty", string.IsNullOrEmpty(Sdl.PInvoke.GetError()));
        Check("ResetAnimationDecoder restarts the decoder", twoFrameDecoder.Reset());
        Check(
            "the reset decoder still reports Complete before the next frame",
            twoFrameDecoder.GetStatus() == ImgAnimationDecoderStatus.Complete
        );
        Check("the reset decoder decodes frame zero again", ReadFirstFrameDuration(twoFrameDecoder) == 500);
        Check("the reset decoder reports Ok after the first frame", twoFrameDecoder.GetStatus() == ImgAnimationDecoderStatus.Ok);
        Check("CloseAnimationDecoder closes the two-frame decoder", twoFrameDecoder.Close());

        Sdl.PInvoke.ClearError();
        Check(
            "GetAnimationDecoderProperties on a default handle is 0",
            SdlImage.GetAnimationDecoderProperties(default) == 0
        );
        Check("the invalid decoder sets an SDL error", !string.IsNullOrEmpty(Sdl.PInvoke.GetError()));

        // Corrupt the second frame's LZW minimum code size to force a decode error.
        var corruptGif = (byte[])File.ReadAllBytes(twoFramePath).Clone();
        var minimumCodeOffset = SecondFrameMinimumCodeSizeOffset(corruptGif);
        Check("the corrupt fixture locates the second frame LZW header", minimumCodeOffset > 0);
        if (minimumCodeOffset > 0)
        {
            corruptGif[minimumCodeOffset] = 0xFF;
            fixed (byte* gifPtr = corruptGif)
            {
                var corruptIo = Sdl.PInvoke.IOFromConstMem(gifPtr, (nuint)corruptGif.Length);
                var corruptDecoder = SdlImage.CreateAnimationDecoderIO(corruptIo, false, "GIF");
                Check("the corrupt GIF still creates a decoder", !corruptDecoder.IsNull());
                if (!corruptDecoder.IsNull())
                {
                    SdlSurface* corruptFrame = null;
                    Check("the corrupt GIF decodes its intact first frame", corruptDecoder.GetFrame(&corruptFrame, out _));
                    if (corruptFrame != null)
                        Sdl.PInvoke.DestroySurface(corruptFrame);
                    Sdl.PInvoke.ClearError();
                    Check("the corrupt second frame fails to decode", !corruptDecoder.GetFrame(&corruptFrame, out _));
                    Check("a decode error reports Failed", corruptDecoder.GetStatus() == ImgAnimationDecoderStatus.Failed);
                    Check("a decode error leaves SDL error text", !string.IsNullOrEmpty(Sdl.PInvoke.GetError()));
                    Check("CloseAnimationDecoder closes the corrupt decoder", corruptDecoder.Close());
                }
                Sdl.PInvoke.CloseIO(corruptIo);
            }
        }

        Check(
            "GetAnimationDecoderStatus on a default handle is Invalid",
            SdlImage.GetAnimationDecoderStatus(default) == ImgAnimationDecoderStatus.Invalid
        );
        Check("CloseAnimationEncoder on a default handle is false", !SdlImage.CloseAnimationEncoder(default));
        try
        {
            default(ImgAnimationDecoder).Dispose();
            default(ImgAnimationEncoder).Dispose();
            Check("Dispose on default handles is a no-op", true);
        }
        catch
        {
            Check("Dispose on default handles is a no-op", false);
        }

        // --- Renderer texture load ------------------------------------------

        var videoReady = false;
        try
        {
            Sdl.Init.Initialize(SdlInitFlags.Video);
            videoReady = true;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"SKIPPED: SDL video init failed: {ex.Message}");
        }

        if (videoReady)
        {
            try
            {
                using var window = Sdl.Video.CreateWindow("DocsSdlImage", 16, 16, SdlWindowFlags.Hidden);
                var renderer = Sdl.Render.CreateRenderer(window, null!);
                try
                {
                    var texture = SdlImage.LoadTexture(renderer, pngPath);
                    Check("LoadTexture returns a texture", !texture.IsNull());
                    Check(
                        "LoadTexture reports the 4x3 size",
                        Sdl.Render.GetTextureSize(texture, out var width, out var height)
                            && width == 4
                            && height == 3
                    );
                    texture.Dispose();
                }
                finally
                {
                    renderer.Dispose();
                }

                // --- Clipboard --------------------------------------------------

                Sdl.PInvoke.SetClipboardText("brutal docs sample");
                try
                {
                    _ = SdlImage.GetClipboardImage();
                    Check("GetClipboardImage throws when the clipboard holds only text", false);
                }
                catch (SdlException ex)
                {
                    Check(
                        "GetClipboardImage throws when the clipboard holds only text",
                        ex.Message.StartsWith("IMG_GetClipboardImage failed")
                    );
                }
                Check(
                    "PInvoke.GetClipboardImage returns null for a text-only clipboard",
                    SdlImage.PInvoke.GetClipboardImage() == null
                );

                ClipboardPng.Data = File.ReadAllBytes(pngPath);
                ClipboardPng.Buffer = (byte*)NativeMemory.Alloc((nuint)ClipboardPng.Data.Length);
                ClipboardPng.Data.CopyTo(new Span<byte>(ClipboardPng.Buffer, ClipboardPng.Data.Length));
                try
                {
                    var mimeBytes = Encoding.UTF8.GetBytes("image/png\0");
                    fixed (byte* mimePtr = mimeBytes)
                    {
                        var mimeTypes = new byte*[] { mimePtr };
                        fixed (byte** mimeTypesPtr = mimeTypes)
                        {
                            if (Sdl.PInvoke.SetClipboardData(&ClipboardPng.Callback, &ClipboardPng.Cleanup, null, mimeTypesPtr, 1) != 0)
                            {
                                var fromClipboard = SdlImage.GetClipboardImage();
                                Check(
                                    "GetClipboardImage decodes image/png clipboard data",
                                    fromClipboard != null && fromClipboard->w == 4 && fromClipboard->h == 3
                                );
                                if (fromClipboard != null)
                                    Sdl.PInvoke.DestroySurface(fromClipboard);
                            }
                            else
                            {
                                Console.WriteLine("SKIPPED: the clipboard rejected image/png data");
                            }
                        }
                    }
                }
                finally
                {
                    Sdl.PInvoke.ClearClipboardData();
                    NativeMemory.Free(ClipboardPng.Buffer);
                }

                // --- Animated cursor --------------------------------------------

                var cursorAnimation = SdlImage.LoadAnimation(twoFramePath);
                Check(
                    "LoadAnimation returns the two-frame GIF for the cursor",
                    cursorAnimation != null && cursorAnimation->count == 2
                );
                if (cursorAnimation != null)
                {
                    var animatedCursor = SdlImage.CreateAnimatedCursor(cursorAnimation, 0, 0);
                    Check("CreateAnimatedCursor returns a live cursor", !animatedCursor.IsNull());
                    if (!animatedCursor.IsNull())
                    {
                        Check("the animated cursor can be set", animatedCursor.Set());
                        animatedCursor.Dispose();
                    }
                    SdlImage.FreeAnimation(cursorAnimation);
                }

                // --- GPU texture load -------------------------------------------

                // SPIR-V, DXBC, MSL, DXIL, and metallib shader formats.
                const uint shaderFormats = 0x1 | 0x2 | 0x8 | 0x10 | 0x20;
                var gpuDevice = Sdl.PInvoke.CreateGpuDevice(shaderFormats, 0, null!);
                if (gpuDevice.IsNull())
                {
                    Console.WriteLine($"SKIPPED: SDL GPU device creation failed: {Sdl.PInvoke.GetError()}");
                }
                else
                {
                    var commandBuffer = Sdl.PInvoke.AcquireGpuCommandBuffer(gpuDevice);
                    var copyPass = Sdl.PInvoke.BeginGpuCopyPass(commandBuffer);
                    Sdl.PInvoke.ClearError();
                    var missingTexture = SdlImage.LoadGPUTexture(
                        gpuDevice,
                        copyPass,
                        Path.Combine(work, "missing.png"),
                        out var missingWidth,
                        out var missingHeight
                    );
                    Check(
                        "LoadGPUTexture returns 0 and leaves the size at 0 for a missing file",
                        missingTexture == 0 && missingWidth == 0 && missingHeight == 0
                    );
                    Check("a failed GPU load leaves SDL error text", !string.IsNullOrEmpty(Sdl.PInvoke.GetError()));
                    var gpuTexture = SdlImage.LoadGPUTexture(
                        gpuDevice,
                        copyPass,
                        pngPath,
                        out var gpuWidth,
                        out var gpuHeight
                    );
                    Check("LoadGPUTexture uploads the PNG at 4x3", gpuTexture != 0 && gpuWidth == 4 && gpuHeight == 3);

                    var gpuIo = Sdl.PInvoke.IOFromFile(pngPath, "rb");
                    var gpuTextureIo = SdlImage.LoadGPUTextureIO(
                        gpuDevice,
                        copyPass,
                        gpuIo,
                        true,
                        out var gpuIoWidth,
                        out var gpuIoHeight
                    );
                    Check(
                        "LoadGPUTextureIO uploads the PNG at 4x3",
                        gpuTextureIo != 0 && gpuIoWidth == 4 && gpuIoHeight == 3
                    );

                    var gpuTypedIo = Sdl.PInvoke.IOFromFile(pngPath, "rb");
                    var gpuTextureTyped = SdlImage.LoadGPUTextureTypedIO(
                        gpuDevice,
                        copyPass,
                        gpuTypedIo,
                        true,
                        "PNG",
                        out var gpuTypedWidth,
                        out var gpuTypedHeight
                    );
                    Check(
                        "LoadGPUTextureTypedIO uploads the PNG at 4x3",
                        gpuTextureTyped != 0 && gpuTypedWidth == 4 && gpuTypedHeight == 3
                    );

                    Sdl.PInvoke.EndGpuCopyPass(copyPass);
                    Check(
                        "SubmitGpuCommandBuffer accepts the copy pass",
                        Sdl.PInvoke.SubmitGpuCommandBuffer(commandBuffer) != 0
                    );
                    if (gpuTexture != 0)
                        Sdl.PInvoke.ReleaseGpuTexture(gpuDevice, gpuTexture);
                    if (gpuTextureIo != 0)
                        Sdl.PInvoke.ReleaseGpuTexture(gpuDevice, gpuTextureIo);
                    if (gpuTextureTyped != 0)
                        Sdl.PInvoke.ReleaseGpuTexture(gpuDevice, gpuTextureTyped);
                    Sdl.PInvoke.DestroyGpuDevice(gpuDevice);
                }
            }
            finally
            {
                Sdl.Init.Quit();
            }
        }

        Sdl.PInvoke.DestroySurface(surface);
    }
    finally
    {
        try
        {
            Directory.Delete(work, true);
        }
        catch
        {
            // Temporary files only.
        }
    }
}

Console.WriteLine(Environment.ExitCode == 0 ? "ALL CHECKS PASSED" : "SOME CHECKS FAILED");

// Walks the GIF blocks and returns the LZW minimum code size byte of the second
// image, so the decode-error fixture can corrupt it.
static int SecondFrameMinimumCodeSizeOffset(byte[] gif)
{
    var offset = 13;
    if ((gif[10] & 0x80) != 0)
        offset += 3 * (1 << ((gif[10] & 7) + 1));

    var images = 0;
    while (offset < gif.Length)
    {
        var block = gif[offset];
        if (block == 0x3B)
            break;
        if (block == 0x21)
        {
            offset += 2;
            while (offset < gif.Length && gif[offset] != 0)
                offset += 1 + gif[offset];
            offset++;
            continue;
        }
        if (block != 0x2C)
            break;

        var packed = gif[offset + 9];
        var minimumCode = offset + 10;
        if ((packed & 0x80) != 0)
            minimumCode += 3 * (1 << ((packed & 7) + 1));
        if (++images == 2)
            return minimumCode;

        offset = minimumCode + 1;
        while (offset < gif.Length && gif[offset] != 0)
            offset += 1 + gif[offset];
        offset++;
    }
    return -1;
}

// A readable SDL_IOStream that refuses to report a size or seek.
static unsafe class NonSeekStream
{
    private static byte[] _data = [];
    private static int _position;

    public static void Reset(byte[] data)
    {
        _data = data;
        _position = 0;
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    public static long Size(void* userdata) => -1;

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    public static long Seek(void* userdata, long offset, SdlIOWhence whence) => -1;

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    public static nuint Read(void* userdata, void* ptr, nuint size, SdlIOStatus* status)
    {
        var remaining = _data.Length - _position;
        if (remaining <= 0)
        {
            *status = SdlIOStatus.Eof;
            return 0;
        }
        var count = (int)Math.Min((long)size, remaining);
        new ReadOnlySpan<byte>(_data, _position, count).CopyTo(new Span<byte>(ptr, count));
        _position += count;
        *status = SdlIOStatus.Ready;
        return (nuint)count;
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    public static nuint Write(void* userdata, void* ptr, nuint size, SdlIOStatus* status)
    {
        *status = SdlIOStatus.Writeonly;
        return 0;
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    public static byte Flush(void* userdata, SdlIOStatus* status) => 1;

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    public static byte Close(void* userdata) => 1;
}

// Serves PNG bytes to SDL for the "image/png" clipboard mime type.
static unsafe class ClipboardPng
{
    public static byte[] Data = [];
    public static byte* Buffer;

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    public static void* Callback(void* userdata, byte* mime, nuint* size)
    {
        if (Marshal.PtrToStringUTF8((nint)mime) != "image/png")
            return null;
        *size = (nuint)Data.Length;
        return Buffer;
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    public static void Cleanup(void* userdata) { }
}
