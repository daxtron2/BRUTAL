# glTF

**Subsystem:** `gltf`
**Libraries:** `Brutal.Gltf` (`Brutal.GltfApi`)
**Sample:** [`samples/Docs/DocsGltf.cs`](../../samples/Docs/DocsGltf.cs) pinned to `Ahwoo.Brutal.Gltf@2026.10.3`

**Verification scope:** both (source and `Ahwoo.Brutal.Gltf@2026.10.3`)
**Package differences:** Pinned `Ahwoo.Brutal.Gltf@2026.10.3`: None found.

## Purpose

`Brutal.Gltf` reads and writes glTF 2.0 assets. It parses JSON `.gltf` text and binary `.glb` files, exposes the document as typed classes generated from the Khronos schemas, loads buffers and images on demand, rewrites loaded geometry between coordinate systems, and writes the result back as `.gltf` or `.glb`. **Verified** (`Brutal.Gltf/GltfApi/GltfUtility.cs`, `GltfUtility.LoadModel`, `GltfLoader`, `SaveAsGlb`, `Pack`, `Unpack`).

The library stops at decoded CPU data. It does not issue draw calls, evaluate the node hierarchy, or sample animation channels. The only texture work is decoding image bytes into an `ITexture` through `Brutal.Texture`. **Verified** (the hand-written files use only `System.*`, `Brutal.Numerics`, `Brutal.TextureApi` and the enclosing `Brutal` namespace for `ByteSize`, and no member evaluates the scene graph or samples an animation).

The schema surface is generated. Of the 48 `.gen.cs` files under `Brutal.Gltf/GltfApi/GeneratedSchema/`, 47 declare 60 public types and the last declares the internal JSON context. 55 of the 60 are generated only and 5 are partial classes that hand-written files extend. The index lists 72 public types and 13 public enums with 51 members. **Verified** (`Brutal.Gltf/GltfApi/GeneratedSchema/`, `docs/api/gltf.index.md`, `docs/api/gltf.enums.md`).

`samples/Docs/DocsGltf.cs` builds and runs against `Ahwoo.Brutal.Gltf@2026.10.3`. Behavior quoted from its output is verified against that package, not against this checkout. **Verified** (`dotnet build samples/Docs/DocsGltf.cs` succeeded, `dotnet run samples/Docs/DocsGltf.cs` printed `154 checks, 0 failed` and exited 0).

## Key types

| Type | Namespace | Role | Evidence |
| --- | --- | --- | --- |
| `Gltf` | `Brutal.GltfApi` | Root schema object. Holds the buffer, view, accessor, mesh, node, material and scene arrays and the `KHR_lights_punctual` document extension. | **Verified** (`GeneratedSchema/Gltf.gen.cs`, `Gltf`, `Gltf.cs`, `Gltf.LightData`) |
| `IGltfLoader` | `Brutal.GltfApi` | Two-member contract: the parsed document and a buffer view as bytes. | **Verified** (`GltfLoader.cs`, `IGltfLoader`) |
| `IGltfCachedLoader` | `Brutal.GltfApi` | Adds cached buffer and image access. | **Verified** (`GltfLoader.cs`, `IGltfCachedLoader`) |
| `GltfLoader` | `Brutal.GltfApi` | File-backed loader. Caches buffers and decoded textures, resolves external references, and saves `.gltf` or `.glb`. | **Verified** (`GltfLoader.cs`, `GltfLoader`) |
| `GltfLoaderExtensions` | `Brutal.GltfApi` | Accessor spans, save helpers, and the coordinate transforms `FlipHandedness`, `FlipZAxis`, `FlipXAxis`, `FlipYAxis`, `SwapXYAxes`, `SwapXZAxes`, `SwapYZAxes` and `Scale`. | **Verified** (`GltfLoader.cs`, `GltfLoaderExtensions.GetAccessorBufferSpan`, `GltfLoader.Transform.cs`) |
| `GltfUtility` | `Brutal.GltfApi` | Static JSON and GLB plumbing: parse, serialize, load buffers and images, save, merge, pack and unpack. | **Verified** (`GltfUtility.cs`, `GltfUtility`) |
| `GltfExtensions` | `Brutal.GltfApi` | Typed lookup inside an `Extensions` dictionary. | **Verified** (`IExtensionGltfObject.cs`, `GltfExtensions.GetExtension`) |
| `Accessor` | `Brutal.GltfApi` | Schema accessor plus `ElementSize()`, which computes one element in bytes. | **Verified** (`Accessor.cs`, `Accessor.ElementSize`, `GeneratedSchema/Accessor.gen.cs`, `Accessor`) |
| `Node` | `Brutal.GltfApi` | Schema node with TRS, matrix, child and camera references, plus `LightIndex`. | **Verified** (`GeneratedSchema/Node.gen.cs`, `Node`, `Node.cs`, `Node.LightIndex`) |
| `Material` | `Brutal.GltfApi` | PBR metallic-roughness material with alpha mode, cutoff, double-sided flag and texture slots. | **Verified** (`GeneratedSchema/Material.gen.cs`, `Material`) |
| `Image` | `Brutal.GltfApi` | Image source as a URI or buffer view, plus the three MIME constants. | **Verified** (`GeneratedSchema/Image.gen.cs`, `Image`, `Image.cs`, `Image.MimeTypePng`) |

## Lifecycle

1. Parse. `GltfUtility.LoadModel` reads the first four bytes of the file or stream. A `glTF` magic value selects the GLB path, which validates header, version and total length and returns the JSON chunk. Anything else is treated as UTF-8 JSON text. **Verified** (`GltfUtility.cs`, `LoadModel`, `ReadBinaryHeader`, `ReadBinaryChunk`, `ParseText`).
2. Deserialize. `GltfUtility.DeserializeModelJson` uses source-generated metadata from the internal `GltfJsonContext` as the type-info resolver. Reflection-based metadata is added only when `JsonSerializer.IsReflectionEnabledByDefault` is true. **Verified** (`GltfJsonContext.cs`, `GltfJsonContext`, `GltfUtility.CreateSerializerOptions`, `GeneratedSchema/GltfJsonContext.gen.cs`).
3. Construct a loader. `new GltfLoader(path)` stores the parsed `GltfJson`, records `FilePath`, and allocates one vacant slot per buffer and per image. No binary data is read yet. **Verified** (`GltfLoader.cs`, constructor, `samples/Docs/DocsGltf.cs` prints `buffers load lazily`).
4. Read buffers. `GetOrLoadBuffer` resolves the buffer URI, caches the byte array in `LoadedBuffers`, and returns a span over it. `GetBufferView` slices the view offset and length from that span. `GetAccessorBufferSpan` slices `ByteOffset` and `Count * stride`, where stride is `BufferView.ByteStride` or `Accessor.ElementSize()`. **Verified** (`GltfLoader.cs`, `GetOrLoadBuffer`, `GetBufferView`, `GltfLoaderExtensions.GetAccessorBufferSpan`).
5. Read elements. The accessor span is raw bytes. The caller casts it, for example with `MemoryMarshal.Cast<byte, float3>`, and steps by the buffer view stride. The sample reads three positions and three `ushort` indices this way. **Verified** (`samples/Docs/DocsGltf.cs`, prints `three positions are read` and `three indices are read`).
6. Read images. `GetOrLoadImage` decodes the image through `TextureLoader` from an embedded buffer view, a `data:` URI, the external image resolver, or a file, then caches the `ITexture`. **Verified** (`GltfLoader.cs`, `LoadImage`, `GetOrLoadImage`, `samples/Docs/DocsGltf.cs` prints `the embedded 1x1 PNG decodes to one texel`).
7. Rewrite coordinates if the renderer uses a different convention. The `GltfLoader` transform extensions edit node transforms and accompanying accessor data in place before the caller extracts anything. **Verified** (`GltfLoader.Transform.cs`, `FlipAxisImpl`, `SwapAxesImpl`, `Scale`).
8. Export. `SaveAsGltf` writes JSON text. `SaveAsGlb` packs a deep copy of the document into a GLB, so the loader state stays usable. `GltfUtility.Pack` and `Unpack` convert between the two containers on disk, and `MergeBuffers` folds several buffers into one. **Verified** (`GltfLoader.cs`, `SaveAsGlb`, `GltfUtility.cs`, `SaveBinaryModelPacked`, `Pack`, `Unpack`, `MergeBuffers`).
9. Dispose. `GltfLoader.Dispose` unloads every decoded texture and clears its slot. Buffers are managed arrays and need no release. The class has no finalizer. **Verified** (`GltfLoader.cs`, `Dispose`, `samples/Docs/DocsGltf.cs` prints `GltfLoader.Dispose unloads every image it decoded`).

## Interactions

| Direction | Detail | Source |
| --- | --- | --- |
| Uses `texture` | `GetOrLoadImage` returns `ITexture` decoded by `TextureLoader.LoadFromMemory` or `LoadFromFile`, and `Dispose` calls `TextureLoader.Unload` for each cached image. The MIME constants select the decoder. See [texture](texture.md). | **Verified** (`GltfLoader.cs`, `LoadImage`, `Dispose`, `Image.cs`, `Image.MimeTypePng`, `samples/Docs/DocsGltf.cs` texture counter assertions) |
| Uses `numerics` | Node transforms, material factors, accessor data and the JSON converters use `float3`, `float4`, `floatQuat` and `float4x4`. Building a world matrix from node TRS is the caller's job. See [numerics](numerics.md). | **Verified** (`GeneratedSchema/Node.gen.cs`, `Node.Translation`, `GeneratedSchema/MaterialPbrMetallicRoughness.gen.cs`, `BaseColorFactor`, `JsonHelpers.cs`, `Float4X4JsonConverter`, `samples/Docs/DocsGltf.cs` transform assertions) |

## Constraints and gotchas

- A loaded node exposes both the TRS properties and `Matrix`, because the schema fields all have defaults. Each component defaults to zero, the scale to one, the quaternion and matrix to identity. **Verified** (`GeneratedSchema/Node.gen.cs`, backing fields, `samples/Docs/DocsGltf.cs` prints `node matrix defaults to identity`).
- Saving writes the node `matrix` together with `rotation`, `scale` and `translation`. The glTF 2.0 specification defines a node transform as either one matrix or one TRS triple. **Verified** for the output (`samples/Docs/DocsGltf.cs` prints `SaveAsGltf writes the default identity node matrix`). **Unverified** for the specification rule (Khronos glTF 2.0 specification, nodes section, not in this checkout).
- The generated `ShouldSerialize*` methods are not consulted by `System.Text.Json`. Default-valued properties are written to the output, for example `"normalized":false`, `"byteOffset":0` and an identity `"matrix"`. **Verified** (`samples/Docs/DocsGltf.cs`, parsed saved JSON, and `GeneratedSchema/GltfJsonContext.gen.cs` which configures only null omission).
- String-backed enums are written as member names, not as the spec strings. A saved model contains `"type":"Vec3"` and `"alphaMode":"Mask"`, while reading accepts `"VEC3"` and `"MASK"` case-insensitively. **Verified** (`samples/Docs/DocsGltf.cs` prints both enum assertions, `GeneratedSchema/Accessor.gen.cs`, `JsonStringEnumConverterAttribute`).
- Two computed get-only properties are serialized into the document: `Node.LightIndex` appears as `"LightIndex"` and `Gltf.LightData` appears as `"LightData"` with a second copy of the light data. Reloading the saved GLB succeeds with both present. **Verified** (`Node.cs`, `Node.LightIndex`, `Gltf.cs`, `Gltf.LightData`, `samples/Docs/DocsGltf.cs` prints `SaveAsGltf leaks Node.LightIndex into the JSON` and `SaveAsGltf leaks Gltf.LightData into the JSON`, then reloads the saved GLB successfully).
- `GltfUtility.LoadModel(Stream)` disposes the caller's stream. A later use of the stream throws `ObjectDisposedException`. **Verified** (`GltfUtility.cs`, `ParseText` and `ParseBinary` wrap the stream in a disposing reader, `samples/Docs/DocsGltf.cs` prints the assertion).
- A buffer URI is treated as embedded base64 only when it starts with `data:application/gltf-buffer;base64,` or `data:application/octet-stream;base64,`. Any other `data:` URI is treated as a file path and fails. **Verified** (`GltfUtility.cs`, `TryLoadBase64BinaryBufferUnchecked`, `LoadBinaryBufferUnchecked`, `samples/Docs/DocsGltf.cs` prints the `IOException` assertion).
- A loaded buffer may be up to three bytes longer than the declared `byteLength`, to allow GLB padding. **Verified** (`GltfUtility.cs`, `LoadBinaryBuffer` accepts `numArray.Length - buffer.ByteLength` in 0 to 3, `samples/Docs/DocsGltf.cs` loads a 128-byte BIN chunk for a 126-byte buffer).
- `GetAccessorBufferSpan` returns `Count * stride` bytes and does not compact a strided view. A 16-byte stride over a VEC3 accessor returns 48 bytes, and the caller reads element one at offset 16. **Verified** (`GltfLoader.cs`, `GetAccessorBufferSpan`, `samples/Docs/DocsGltf.cs` prints `a 16-byte stride makes the VEC3 span 48 bytes, not 36`).
- Sparse accessors are not supported. An accessor with a null `BufferView` throws a plain `Exception`. **Verified** (`GltfLoader.cs`, `GetAccessorBufferSpan`, `samples/Docs/DocsGltf.cs` prints `an accessor without a buffer view is rejected`).
- Matrix accessors whose columns are not naturally 4-byte aligned are rejected. `Mat3` with `Byte` or `Short` and `Mat2` with `Byte` throw `NotSupportedException` from `ElementSize()`. **Verified** (`Accessor.cs`, `Accessor.ElementSize`, `samples/Docs/DocsGltf.cs` prints `a Mat3/byte accessor is rejected`).
- Document arrays stay null when the property is absent. `GltfLoader.GetBufferView` and any direct `Nodes` or `Accessors` access then throw `NullReferenceException` rather than returning an empty array. **Verified** (`GeneratedSchema/Gltf.gen.cs`, no array initializers, `samples/Docs/DocsGltf.cs` prints `absent document arrays stay null`).
- An image stored in a buffer view must name a MIME type. Only `image/png` and `image/jpeg` are decoded. `image/ktx2` throws `NotSupportedException`, and a missing MIME type throws `InvalidOperationException`. **Verified** (`GltfLoader.cs`, `LoadImage`, `samples/Docs/DocsGltf.cs` image assertions).
- An image with neither a URI nor a buffer view fails with `NullReferenceException`, because `LoadImage` tests `IsEmbedded()` before its explicit "no URI" check. **Verified** (`GltfLoader.cs`, `LoadImage`, `Image.IsEmbedded`, `samples/Docs/DocsGltf.cs` prints the `NullReferenceException` assertion).
- `GltfLoader` is not thread-safe. Lazy loads write to `LoadedBuffers` and `LoadedImages` without a lock, and the transform extensions rewrite accessor bytes in place. **Verified** (`GltfLoader.cs`, no synchronization on either array, `GltfLoader.Transform.cs`, `NegateComponent`).
- `FilePath` stays settable after construction and is consulted at load time, so changing it redirects later relative buffer and image lookups. **Verified** (`GltfLoader.cs`, `FilePath` setter, `GetOrLoadBuffer`, `LoadImage`).
- The external resolvers run only when data is not cached, and their result is stored. A second call does not resolve again. **Verified** (`GltfLoader.cs`, `GetOrLoadBuffer`, `GetOrLoadImage`, `samples/Docs/DocsGltf.cs` prints `the resolved buffer is cached, so the resolver runs once`).
- `FlipZAxis`, its `FlipHandedness` alias, the other flip and swap helpers, and `Scale` rewrite node transforms and accessor data in place. That includes positions, normals, tangents, index winding, inverse bind matrices and animation translation and rotation tracks. **Verified** (`GltfLoader.Transform.cs`, `FlipAxisImpl`, `SwapAxesImpl`, `Scale`, `samples/Docs/DocsGltf.cs` prints the flip and scale assertions).
- `MergeBuffers` aligns every input to four bytes and rewrites every buffer view to buffer index zero with the new offset. It mutates the model. **Verified** (`GltfUtility.cs`, `MergeBuffers`, `samples/Docs/DocsGltf.cs` prints the four `MergeBuffers` assertions).
- `Pack` requires the source `.gltf` to exist and `Unpack` requires the output directory to exist. Both throw `ArgumentException` otherwise. **Verified** (`GltfUtility.cs`, `Pack`, `Unpack`).
- GLB parsing requires magic `0x46546C67`, version 2, and a declared length equal to the file length. A version 1 file throws `InvalidDataException`. **Verified** (`GltfUtility.cs`, `ReadBinaryHeader`, `samples/Docs/DocsGltf.cs` prints `LoadModel rejects a GLB with version 1`).

## Minimal example

After the accessor bytes are read with `GetAccessorBufferSpan` and cast to `float3`, the sample builds the node's world matrix and transforms each vertex. Copied from the compiled sample:

```csharp
// glTF composes TRS as T * R * S. float3.Transform uses the System.Numerics row-vector convention,
// so the equivalent row-vector product is S * R * T.
var rootMatrix =
    float4x4.CreateScale(rootNode.Scale)
    * float4x4.CreateFromQuaternion(rootNode.Rotation)
    * float4x4.CreateTranslation(rootNode.Translation);

var world0 = float3.Transform(readPositions[0], rootMatrix);
var world1 = float3.Transform(readPositions[1], rootMatrix);
var world2 = float3.Transform(readPositions[2], rootMatrix);
Check(NearV(world0, new float3(1, 2, 3)), "translation maps the origin to (1, 2, 3)");
Check(NearV(world1, new float3(2, 2, 5)), "translation maps (1, 0, 2) to (2, 2, 5)");
Check(NearV(world2, new float3(1, 3, 6)), "translation maps (0, 1, 3) to (1, 3, 6)");
```

The sample reads the vertices with `MemoryMarshal.Cast<byte, float3>(inline.GetAccessorBufferSpan(0))` and the indices with `MemoryMarshal.Cast<byte, ushort>(inline.GetAccessorBufferSpan(3))`, and asserts three positions and the indices `[0, 1, 2]`.

Full sample: [`samples/Docs/DocsGltf.cs`](../../samples/Docs/DocsGltf.cs).

## Related pages

- [texture](texture.md) and [texture API](../api/texture.md)
- [numerics](numerics.md) and [numerics API](../api/numerics.md)
- [Brutal.Gltf API](../api/gltf.md)

## Inferences

None.
