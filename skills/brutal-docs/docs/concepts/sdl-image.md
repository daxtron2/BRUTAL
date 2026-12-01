# SDL_image

**Subsystem:** `sdl`
**Libraries:** `Brutal.Sdl.Image` (`Brutal.SdlApi.Image`)
**Sample:** [`samples/Docs/DocsSdlImage.cs`](../../samples/Docs/DocsSdlImage.cs) pinned to `Ahwoo.BRUTAL.Sdl.Image@2026.10.3`

**Verification scope:** both (source and `Ahwoo.BRUTAL.Sdl.Image@2026.10.3`)
**Package differences:** Pinned `Ahwoo.BRUTAL.Sdl.Image@2026.10.3`: 9 public package types against 7 checkout types. The two extra types are the nested `[InteropHandle]`-generated `Handle` structs for `ImgAnimationDecoder` and `ImgAnimationEncoder`. No checkout type is absent from the package. **Verified** (`python docs/tools/compare_types.py --package-id Ahwoo.BRUTAL.Sdl.Image --version 2026.10.3 --assembly Brutal.Sdl.Image --library Brutal.Sdl.Image`).

## Purpose

`Brutal.Sdl.Image` binds SDL_image 3 for image loading, saving, format detection, XPM decoding, and animation encode/decode. Loaded still images are returned as core `SdlSurface` pointers or `SdlTexture` handles, and the package reuses the core types instead of defining its own image objects. **Verified** (`Brutal.Sdl.Image/Generated/SdlImage.PInvoke.gen.cs`, `Load`, `LoadTexture`; `Brutal.Sdl.Image/Generated/SdlImage.Handles.gen.cs`).

The package depends on `Ahwoo.BRUTAL.Sdl.Image.Native`, which carries the native SDL3_image binaries. The Windows run loaded SDL3_image 3.4.4 and `SdlImage.Version()` returned `3004004`. **Verified** (`Ahwoo.BRUTAL.Sdl.Image@2026.10.3` nuspec dependency; `ahwoo.brutal.sdl.image.native/2026.10.3/runtimes/win-x64/native/SDL3_image.dll` file version 3.4.4; `dotnet run samples/Docs/DocsSdlImage.cs`).

SDL_image has no init or quit function in the binding. There are 102 native entry points and none of them is an `IMG_Init` or `IMG_Quit` equivalent. **Verified** (`Brutal.Sdl.Image/Generated/SdlImage.PInvoke.gen.cs`, the full `[LibraryImport]` list).

## Key types

Every type is in `Brutal.SdlApi.Image`.

| Type | Namespace | Role | Evidence |
| --- | --- | --- | --- |
| `SdlImage` | `Brutal.SdlApi.Image` | Static root. Holds the import name `Dll`, the `SdlImage` log category, and the nested `PInvoke` class with the native resolver. | **Verified** (`Brutal.Sdl.Image/SdlImage.cs`, `SdlImage.Dll`, `SdlImage.TraceLog`, `SdlImage.PInvoke`) |
| `SdlImage.PInvoke` | `Brutal.SdlApi.Image` | 102 raw `[LibraryImport]` wrappers, one per `IMG_*` entry point, plus the load-once `SDL3_image` resolver. | **Verified** (`Brutal.Sdl.Image/Generated/SdlImage.PInvoke.gen.cs`; `Brutal.Sdl.Image/SdlImage.cs`, `Resolve`) |
| `SdlImage.Constants` | `Brutal.SdlApi.Image` | 29 string constants for the `SDL_image.*` property names used by animation and metadata APIs. | **Verified** (`Brutal.Sdl.Image/Generated/SdlImage.Constants.gen.cs`) |
| `ImgAnimation` | `Brutal.SdlApi.Image` | Public struct with `w`, `h`, `count`, `SdlSurface** frames`, and `int* delays`. Returned by the animation loaders. | **Verified** (`Brutal.Sdl.Image/Generated/SdlImage.Structs.gen.cs`, `ImgAnimation`) |
| `ImgAnimationDecoder` | `Brutal.SdlApi.Image` | `[InteropHandle]` struct over `IMG_AnimationDecoder`. `Close`, `GetFrame`, `GetProperties`, `GetStatus`, `Reset`, `Dispose`. | **Verified** (`Brutal.Sdl.Image/Generated/SdlImage.Handles.gen.cs`, `ImgAnimationDecoder`; `SdlImage.HandleMethods.gen.cs`, the instance members) |
| `ImgAnimationEncoder` | `Brutal.SdlApi.Image` | `[InteropHandle]` struct over `IMG_AnimationEncoder`. `AddFrame`, `Close`, `Dispose`. | **Verified** (`Brutal.Sdl.Image/Generated/SdlImage.Handles.gen.cs`, `ImgAnimationEncoder`; `SdlImage.HandleMethods.gen.cs`, `AddFrame`) |
| `ImgAnimationDecoderStatus` | `Brutal.SdlApi.Image` | Decoder state enum: `Invalid = -1`, `Ok = 0`, `Failed = 1`, `Complete = 2`. | **Verified** (`Brutal.Sdl.Image/Generated/Enums/ImgAnimationDecoderStatus.gen.cs`) |

The generated ergonomic class `SdlImage` adds 100 wrappers over the 102 raw entry points. The two raw-only entry points are `ReadXPMFromArray` and `ReadXPMFromArrayToRGB888`. **Verified** (`Brutal.Sdl.Image/Generated/Libraries/SdlImage.Ergonomic.gen.cs`, public method list; `SdlImage.PInvoke.gen.cs`, the two `IMG_ReadXPMFromArray*` imports).

## Lifecycle

1. Touch any `SdlImage` member. The `PInvoke` static constructor first calls `Sdl.PInvoke.GetVersion()` so the core SDL3 library loads before SDL3_image, which links against it. **Verified** (`Brutal.Sdl.Image/SdlImage.cs`, `PInvoke` static constructor).
2. The constructor installs `NativeLibrary.SetDllImportResolver` for the `Brutal.Sdl.Image` assembly. The resolver only answers the import name `SDL3_image`. **Verified** (`Brutal.Sdl.Image/SdlImage.cs`, `Resolve`).
3. On the first `SDL3_image` import, the resolver tries the platform candidate list, caches the first successful handle, and throws `DllNotFoundException` with every candidate's error when all fail. Windows tries `SDL3_image.dll` then `SDL3_image`, macOS tries `libSDL3_image.dylib` then `SDL3_image`, and other platforms try `libSDL3_image.so.0`, `libSDL3_image.so`, then `SDL3_image`. The load is guarded by a `Lock`. **Verified** (`Brutal.Sdl.Image/SdlImage.cs`, `Resolve`, `Candidates`, `ResolveLock`).
4. Call `SdlImage.Version()` for the native version, or a load function. `Load`, `LoadIO`, and `LoadTypedIO` return an owned `SdlSurface*`. `LoadTexture*` returns an owned `SdlTexture` handle. **Verified** (`Brutal.Sdl.Image/Generated/Libraries/SdlImage.Ergonomic.gen.cs`, `Version`, `Load`, `LoadTexture`).
5. Free a surface with `Sdl.PInvoke.DestroySurface`, and dispose a texture handle with `SdlTexture.Dispose`. **Verified against the package** (`dotnet run samples/Docs/DocsSdlImage.cs`, the BMP and texture checks; `Brutal.Sdl/Generated/Sdl.Handles.gen.cs`, `SdlTexture.Dispose`).
6. For decoding, call `CreateAnimationDecoder(file)` or a property-based overload, then `GetFrame` until it returns `false`. `GetStatus` reports `Ok`, then `Complete` at the end. `Close` or `Dispose` frees the decoder once. **Verified against the package** (the sample's animation checks).
7. For encoding, call `CreateAnimationEncoder(file)`, add each surface with `AddFrame(surface, duration)`, then `Close`. Closing writes and frees the encoder. **Verified against the package** (the sample's GIF encode checks).
8. Free an `ImgAnimation*` with `SdlImage.FreeAnimation`. **Verified** (`Brutal.Sdl.Image/Generated/Libraries/SdlImage.Ergonomic.gen.cs`, `FreeAnimation`; the sample calls it after `LoadAnimation`).
9. There is no shutdown call. Unload happens with the process or through the loader cache. **Verified** (`Brutal.Sdl.Image/Generated/SdlImage.PInvoke.gen.cs`, no `IMG_Quit` entry point; `SdlImage.cs`, no shutdown member).

The sample follows steps 1, 4, 5, 6, 7, and 8, and reaches `ALL CHECKS PASSED`. **Verified against the package** (`dotnet run samples/Docs/DocsSdlImage.cs`, exit 0).

## Interactions

| Direction | Detail | Source |
| --- | --- | --- |
| Uses [sdl](sdl.md) | Surfaces are `SdlSurface*`, textures are `SdlTexture`, renderers are `SdlRenderer`, and GPU loads take `SdlGpuDevice`. Failures throw `SdlException.FromError`. Strings use the core `CustomStringMarshaller`. | **Verified** (`SdlImage.PInvoke.gen.cs`, `Load`, `LoadTexture`; `SdlImage.Ergonomic.gen.cs`, `SdlException.FromError`) |
| Uses [interop](interop.md) | The two animation handles carry `[InteropHandle]` and implement `IDisposable`. The generator supplies `Handle` and `IsNull()`, and the package emits the nested `Handle` types. | **Verified** (`SdlImage.Handles.gen.cs`, `[InteropHandle]`, `IsNull()`; package comparison, two package-only `Handle` types) |
| Uses [logging](logging.md) | `TraceLog` is `LogCategory.Make("SdlImage")`, and every raw wrapper calls `SdlImage.TraceLog.Trace()` before the native call. | **Verified** (`Brutal.Sdl.Image/SdlImage.cs`, `TraceLog`; `SdlImage.PInvoke.gen.cs`, `Load`) |
| Counterpart of [gli](gli.md) | `Brutal.Gli` owns its own `Gli.Texture` handle and texture-container API. `Brutal.Sdl.Image` returns core SDL surfaces and textures and shares no type with `Brutal.Gli`. | **Verified** (`Brutal.Sdl.Image/Generated/SdlImage.PInvoke.gen.cs`, `Load`, `LoadTexture`; `Brutal.Gli/Gli.cs`, `Gli.Texture`) |

## Related pages

- [sdl](sdl.md)
- [interop](interop.md)
- [logging](logging.md)
- [gli](gli.md)
- [sdl-image API](../api/sdl-image.md)
- [sdl-image type index](../api/sdl-image.index.md)
- [sdl-image enum members](../api/sdl-image.enums.md)

## Constraints and gotchas

- A failed native load throws `DllNotFoundException` naming every candidate and its OS error. The sample prints `SKIPPED` and exits 0 for that exception. **Verified against the package** (run with `SDL3_image.dll` removed from the output directory, exit 0).
- The checked load wrappers throw `SdlException` when the native call returns a null pointer. `PInvoke.Load` and the other raw wrappers return the null pointer instead. **Verified against the package** (the sample checks both on a missing file).
- The checked save wrappers return `void` and throw `SdlException` when the native call returns 0. The raw save wrappers return the native `byte` flag. **Verified** (`SdlImage.Ergonomic.gen.cs`, `SaveBMP`; `SdlImage.PInvoke.gen.cs`, `_SaveBMP`).
- `LoadGPUTexture`, `LoadGPUTextureIO`, and `LoadGPUTextureTypedIO` return a raw `nint` and do not check it. **Verified** (`SdlImage.Ergonomic.gen.cs`, `LoadGPUTexture`; no null check in the body). A zero result is a failure with the text in `SDL_GetError`. **Verified against the package** (the sample's GPU section: with a D3D12 device and an open copy pass, a missing file returns 0, leaves `width` and `height` at 0, and leaves `Couldn't open ...` in the error; the same pass then uploads the PNG as a live texture at 4x3 through `LoadGPUTexture`, `LoadGPUTextureIO`, and `LoadGPUTextureTypedIO`).
- The three GPU loaders initialize `width` and `height` to 0 before the native call. **Verified** (`SdlImage.Ergonomic.gen.cs`, `LoadGPUTexture`, `LoadGPUTextureIO`, `LoadGPUTextureTypedIO`).
- The 19 `Is*` probes take an `SDL_IOStream`. `IsBMP` detected the BMP and left the stream at position 0 in the run. **Verified against the package** (the sample's `TellIO` check). The generated "readable/seekable" comment overstates the requirement for probes: `IsBMP` returned true on a readable stream that reports no size and rejects every seek. The format-specific loaders do need seeking; `LoadBMPIO` returned null on a fresh non-seekable stream of the same bytes. **Verified against the package** (the sample's non-seekable `OpenIO` checks).
- XPM loading exists only on the raw `PInvoke` surface, as `ReadXPMFromArray(byte**)` and `ReadXPMFromArrayToRGB888(byte**)`. The ergonomic class has no XPM-array wrapper. **Verified** (`SdlImage.PInvoke.gen.cs`, the two imports; `SdlImage.Ergonomic.gen.cs`, no matching method). `ReadXPMFromArray` decoded a 4x1 array in the run. **Verified against the package** (the sample's XPM check).
- `SdlImage.Constants.PropAnimationDecoderCreateGifNumColorsNumber` and `PropAnimationDecoderCreateGifTransparentColorIndexNumber` hold the encoder keys `SDL_image.animation_encoder.create.gif.num_colors` and `SDL_image.animation_encoder.create.gif.transparent_color_index`, not decoder keys. **Verified** (`SdlImage.Constants.gen.cs`, both literals; the sample asserts the first).
- An animation handle is a copyable value struct. `Close` and `Dispose` both call the one native destructor, so calling either twice, or on a copy, frees the native decoder or encoder twice. **Verified** (`SdlImage.Handles.gen.cs`, `Dispose`; `SdlImage.HandleMethods.gen.cs`, `Close`).
- `Close` on a default handle returns `false` without a native call, and `Dispose` on a default handle is a no-op. **Verified against the package** (the sample's default-handle checks).
- `GetFrame` returns `false` both at the end of the animation and on a decode error. `GetStatus` distinguishes the two: `Complete` after the last frame with an empty SDL error, `Failed` with error text on a decode error. Between frames it reports `Ok`. **Verified against the package** (the sample's two-frame GIF reports `Ok` after each frame, then `Complete` with an empty error; a copy whose second-frame LZW minimum code size is patched to `0xFF` reports `Failed` with `error reading image`).
- `Reset` restarts the decoder at frame zero. `GetStatus` keeps reporting `Complete` until the next `GetFrame`, which returns the first frame again and moves the status back to `Ok`. **Verified against the package** (the sample's reset checks on the two-frame GIF).
- `GetProperties` returns the decoder's property set. The two-frame GIF has no metadata but still reported a non-zero property set, so the documented 0 return was produced only by a default handle, which also sets `Parameter 'decoder' is invalid`. **Verified against the package** (the sample's property-set and default-handle checks).
- Encoder frame durations are scaled by the encoder timebase properties. With a 1/10 timebase, `AddFrame` durations of 5 and 3 produced GIF delays of 500 and 300 ms. **Verified against the package** (the sample's `two-frame.gif` checks).
- The decoder-named timebase properties do not rescale frame durations in SDL_image 3.4.4. The native constructor reads the encoder-named keys (`IMG_PROP_ANIMATION_ENCODER_CREATE_TIMEBASE_*`) when it builds a decoder, so `PropAnimationDecoderCreateTimebase*` leaves a 500 ms GIF delay at 500, while the encoder-named keys with 1/10 return 5. **Verified against the package** (the sample's two timebase decoders). This contradicts the generated `GetFrame` comment, which names the decoder property.
- The generated `GetFrame` comment says the caller must free the returned surface with `SDL_FreeSurface`. The sample frees it with `Sdl.PInvoke.DestroySurface`, which succeeded. **Unverified** (the ownership rule is a doc comment; the free call is **Verified against the package**, in the sample's decoder section).
- `FreeAnimation` calls `IMG_FreeAnimation`. Whether that call also frees every `frames` entry is stated only by its remark, so the exact ownership split is **Unverified** (`SdlImage.Ergonomic.gen.cs`, `FreeAnimation` remark).
- `LoadAnimation` reports the frame count and the delay array through `ImgAnimation`. The sample observed `count == 1`, `delays[0] == 100`, and `w == 4` for a GIF it wrote. **Verified against the package** (the sample's animation checks).
- The bundled Windows runtime decoded BMP, PNG, JPG, GIF, TGA, ICO, CUR, PNM, QOI, SVG, and XPM in the run. **Verified against the package** (the sample's TGA/ICO/CUR saves, PNM/QOI/SVG fixtures, and the earlier format checks). AVIF, JXL, TIFF, and WEBP are not compiled into this runtime: `SaveAVIF`, `SaveWEBP`, and the matching loads fail with `SDL_image built without ... support`, and `IsAVIF`, `IsJXL`, `IsTIF`, and `IsWEBP` return false on valid fixtures. **Verified against the package** (separate run against the same pinned native package, not part of the sample). LBM, XV, XCF, and ANI were not exercised. **Unverified** (`SdlImage.PInvoke.gen.cs`, the format-specific imports).
- `GetClipboardImage` throws `SdlException` when no clipboard image is available; `PInvoke.GetClipboardImage` returns null instead. A text-only clipboard produces `No clipboard image available`, and clipboard data advertised as `image/png` decodes at 4x3. **Verified against the package** (the sample's clipboard checks).
- `CreateAnimatedCursor` builds a live cursor from a two-frame `ImgAnimation`, and `SdlCursor.Set` accepts it. **Verified against the package** (the sample's cursor checks).
- `LoadSizedSVGIO` rendered the 4x2 SVG fixture at 8x4. **Verified against the package** (the sample's sized-SVG check).
- The generated wrappers add no thread-affinity check. The resolver is the only managed lock. SDL's main-thread rules for the image functions are **Unverified** (`Brutal.Sdl.Image/SdlImage.cs`, `ResolveLock`; no other lock in the library).
- The `since SDL_image 3.4.0` tags on the encoder and decoder functions are generated doc comments. The bundled runtime is 3.4.4 and those calls succeeded, but the tags themselves are **Unverified** (`SdlImage.HandleMethods.gen.cs`, `Close`).

## Minimal example

```csharp
var bmpPath = Path.Combine(Path.GetTempPath(), "roundtrip.bmp");
SdlImage.SaveBMP(surface, bmpPath);
var bmp = SdlImage.Load(bmpPath);
Check("Load reads the saved BMP at 4x3", bmp != null && bmp->w == 4 && bmp->h == 3);
Sdl.PInvoke.DestroySurface(bmp);
```

The full sample also checks the native version, constants, error wrappers, BMP/PNG/JPG/TGA/ICO/CUR round-trips, PNM/QOI/SVG fixtures, IOStream detection on seekable and non-seekable streams, XPM decoding, animation encoder and decoder timebases, decoder reset and status transitions, the clipboard image path, an animated cursor, a renderer texture load, and a GPU texture load: [`samples/Docs/DocsSdlImage.cs`](../../samples/Docs/DocsSdlImage.cs). **Verified against the package** (`dotnet run`, exit 0, `ALL CHECKS PASSED`).

## Inferences

None.
