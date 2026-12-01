/*
 * DocsGltf
 *
 * Parses an inline glTF document from JSON text, reads positions and indices through an in-memory
 * IGltfLoader, reads the same asset through GltfLoader from a file with an external .bin buffer,
 * applies a node transform to the vertices, checks the coordinate transform helpers, decodes an
 * embedded PNG, saves the asset as .gltf and .glb, packs and unpacks it, and checks the loader and
 * schema error paths.
 * Prints every result and asserts it.
 */

#:package Ahwoo.Brutal.Gltf@2026.10.3
#:package Ahwoo.Brutal.Texture@2026.10.3
#:package Ahwoo.Brutal.Numerics@2026.10.2

using System.Buffers.Binary;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using Brutal.GltfApi;
using Brutal.Numerics;
using Brutal.TextureApi;

var root = Path.Combine(Path.GetTempPath(), "brutal-docs-gltf");
if (Directory.Exists(root))
    Directory.Delete(root, recursive: true);
Directory.CreateDirectory(root);

var checks = 0;
var failures = 0;

// ------------------------------------------------------------------ fixture
// Three-vertex triangle. Positions, normals and tangents occupy their own buffer views, so the
// buffers can be read with a single component cast. Tangents are float4 with the handedness in W.
var positions = new float3[] { new(0, 0, 0), new(1, 0, 2), new(0, 1, 3) };
var normals = new float3[] { new(0, 0, 1), new(0, 0, 1), new(0, 0, 1) };
var tangents = new float4[] { new(1, 0, 0, 1), new(1, 0, 0, 1), new(1, 0, 0, 1) };
var indices = new ushort[] { 0, 1, 2 };

const int PositionBytes = 3 * 12;
const int NormalBytes = 3 * 12;
const int TangentBytes = 3 * 16;
const int IndexBytes = 3 * 2;
const int BufferBytes = PositionBytes + NormalBytes + TangentBytes + IndexBytes;
const int NormalOffset = PositionBytes;
const int TangentOffset = NormalOffset + NormalBytes;
const int IndexOffset = TangentOffset + TangentBytes;

var bin = new byte[BufferBytes];
MemoryMarshal.Cast<float3, byte>(positions).CopyTo(bin.AsSpan(0, PositionBytes));
MemoryMarshal.Cast<float3, byte>(normals).CopyTo(bin.AsSpan(NormalOffset, NormalBytes));
MemoryMarshal.Cast<float4, byte>(tangents).CopyTo(bin.AsSpan(TangentOffset, TangentBytes));
MemoryMarshal.Cast<ushort, byte>(indices).CopyTo(bin.AsSpan(IndexOffset, IndexBytes));

string BuildGltfJson(string bufferUri) => $$"""
    {
      "asset": { "version": "2.0", "generator": "DocsGltf" },
      "extensionsUsed": ["KHR_lights_punctual"],
      "buffers": [{ "byteLength": {{BufferBytes}}, "uri": "{{bufferUri}}" }],
      "bufferViews": [
        { "buffer": 0, "byteOffset": 0, "byteLength": {{PositionBytes}}, "byteStride": 12, "target": 34962 },
        { "buffer": 0, "byteOffset": {{NormalOffset}}, "byteLength": {{NormalBytes}}, "byteStride": 12, "target": 34962 },
        { "buffer": 0, "byteOffset": {{TangentOffset}}, "byteLength": {{TangentBytes}}, "byteStride": 16, "target": 34962 },
        { "buffer": 0, "byteOffset": {{IndexOffset}}, "byteLength": {{IndexBytes}}, "target": 34963 }
      ],
      "accessors": [
        { "bufferView": 0, "componentType": 5126, "count": 3, "type": "VEC3", "min": [0, 0, 0], "max": [1, 1, 3] },
        { "bufferView": 1, "componentType": 5126, "count": 3, "type": "VEC3" },
        { "bufferView": 2, "componentType": 5126, "count": 3, "type": "VEC4" },
        { "bufferView": 3, "componentType": 5123, "count": 3, "type": "SCALAR" }
      ],
      "materials": [{
        "name": "mat",
        "alphaMode": "MASK",
        "alphaCutoff": 0.25,
        "doubleSided": true,
        "pbrMetallicRoughness": {
          "baseColorFactor": [1, 0, 0, 1],
          "metallicFactor": 0.5,
          "roughnessFactor": 0.25
        }
      }],
      "meshes": [{
        "name": "tri",
        "primitives": [{
          "attributes": { "POSITION": 0, "NORMAL": 1, "TANGENT": 2 },
          "indices": 3,
          "material": 0,
          "mode": 4
        }]
      }],
      "nodes": [
        { "name": "root", "mesh": 0, "translation": [1, 2, 3],
          "extensions": { "KHR_lights_punctual": { "light": 0 } } },
        { "name": "child", "rotation": [0.5, 0.5, 0.5, 0.5] }
      ],
      "scenes": [{ "nodes": [0, 1] }],
      "scene": 0,
      "extensions": {
        "KHR_lights_punctual": {
          "lights": [{ "type": "point", "color": [1, 0.5, 0.25], "intensity": 4 }]
        }
      }
    }
    """;

var dataUri = "data:application/gltf-buffer;base64," + Convert.ToBase64String(bin);
var json = BuildGltfJson(dataUri);

// ------------------------------------------------------------------ inline json
var model = GltfUtility.DeserializeModelJson(json);

Check(model.Asset.Version == "2.0", "Asset.Version is read from the inline document");
Check(model.Asset.Generator == "DocsGltf", "Asset.Generator is read from the inline document");
Check(model.Accessors.Length == 4, "four accessors are parsed");
Check(model.BufferViews.Length == 4, "four buffer views are parsed");
Check(model.Buffers.Length == 1, "one buffer is parsed");
Check(model.Meshes.Length == 1 && model.Nodes.Length == 2, "one mesh and two nodes are parsed");
Check(model.Scene == 0 && model.Scenes.Length == 1, "the default scene index is parsed");
Check(model.Accessors[0].Type == Accessor.TypeEnum.Vec3, "\"VEC3\" maps to TypeEnum.Vec3");
Check(model.Accessors[3].ComponentType == Accessor.ComponentTypeEnum.UnsignedShort, "5123 maps to UnsignedShort");
Check(model.Accessors[0].Count == 3 && model.Accessors[0].ByteOffset == 0, "accessor count and offset are parsed");
Check(model.Accessors[0].Min is [0, 0, 0] && model.Accessors[0].Max is [1, 1, 3], "accessor min and max are parsed");

var primitive = model.Meshes[0].Primitives[0];
Check(primitive.Mode == MeshPrimitive.ModeEnum.Triangles, "mode 4 maps to ModeEnum.Triangles");
Check(primitive.Attributes["POSITION"] == 0 && primitive.Attributes["NORMAL"] == 1, "primitive attributes are parsed");
Check(primitive.Indices == 3 && primitive.Material == 0, "primitive index and material references are parsed");

var material = model.Materials[0];
Check(material.AlphaMode == Material.AlphaModeEnum.Mask, "\"MASK\" maps to AlphaModeEnum.Mask");
Check(Near(material.AlphaCutoff, 0.25f), "alphaCutoff is parsed");
Check(material.DoubleSided, "doubleSided is parsed");
Check(Near(material.PbrMetallicRoughness.MetallicFactor, 0.5f), "metallicFactor is parsed");
Check(Near(material.PbrMetallicRoughness.RoughnessFactor, 0.25f), "roughnessFactor is parsed");
Check(material.PbrMetallicRoughness.BaseColorFactor == new float4(1, 0, 0, 1), "baseColorFactor is parsed");

Check((int)model.Accessors[0].ElementSize() == 12, "VEC3/FLOAT element size is 12 bytes");
Check((int)model.Accessors[2].ElementSize() == 16, "VEC4/FLOAT element size is 16 bytes");
Check((int)model.Accessors[3].ElementSize() == 2, "SCALAR/UNSIGNED_SHORT element size is 2 bytes");

// ------------------------------------------------------------------ inline loading
// GltfUtility.LoadModel accepts a seekable stream. It disposes the stream, including the text path.
var stream = new MemoryStream(Encoding.UTF8.GetBytes(json));
var streamModel = GltfUtility.LoadModel(stream);
Check(streamModel.Nodes.Length == 2, "LoadModel(Stream) parses text glTF");
Throws<ObjectDisposedException>(() => _ = stream.Position, "LoadModel(Stream) disposes the caller's stream");

// IGltfLoader exposes the document and raw buffer views. An inline implementation avoids file IO.
var inline = new InlineLoader(model, bin);
Check(ReferenceEquals(inline.GltfJson, model), "IGltfLoader.GltfJson returns the loaded document");

var positionSpan = inline.GetAccessorBufferSpan(0);
var indexSpan = inline.GetAccessorBufferSpan(3);
Check(positionSpan.Length == PositionBytes, "position accessor span is 36 bytes");
Check(indexSpan.Length == IndexBytes, "index accessor span is 6 bytes");

var readPositions = MemoryMarshal.Cast<byte, float3>(positionSpan).ToArray();
var readIndices = MemoryMarshal.Cast<byte, ushort>(indexSpan).ToArray();
Check(readPositions.Length == 3, "three positions are read");
Check(readIndices is [0, 1, 2], "three indices are read");
Check(readPositions[0] == new float3(0, 0, 0), "position 0 is the origin");
Check(readPositions[1] == new float3(1, 0, 2), "position 1 is (1, 0, 2)");
Check(readPositions[2] == new float3(0, 1, 3), "position 2 is (0, 1, 3)");
Check(NearV(MemoryMarshal.Read<float3>(inline.GetAccessorBufferSpan(1)), new float3(0, 0, 1)), "normal 0 faces +Z");
Check(MemoryMarshal.Read<float4>(inline.GetAccessorBufferSpan(2)) == new float4(1, 0, 0, 1), "tangent 0 is (1, 0, 0, 1)");

// ------------------------------------------------------------------ node transform
var rootNode = model.Nodes[0];
Check(rootNode.Translation == new float3(1, 2, 3), "node translation is parsed");
Check(rootNode.Scale == new float3(1, 1, 1), "node scale defaults to one");
Check(rootNode.Rotation == new floatQuat(0, 0, 0, 1), "node rotation defaults to identity");
Check(rootNode.Matrix == float4x4.Identity, "node matrix defaults to identity");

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

// A unit quaternion rotates (1, 0, 0) to (0, 1, 0).
var childRotation = float4x4.CreateFromQuaternion(model.Nodes[1].Rotation);
var rotated = float3.Transform(new float3(1, 0, 0), childRotation);
Check(NearV(rotated, new float3(0, 1, 0)), "node rotation turns +X into +Y");

// ------------------------------------------------------------------ file loader
var binPath = Path.Combine(root, "mesh.bin");
File.WriteAllBytes(binPath, bin);
var fileGltfPath = Path.Combine(root, "mesh.gltf");
File.WriteAllText(fileGltfPath, BuildGltfJson("mesh.bin"));

using var loader = new GltfLoader(fileGltfPath);
Check(loader.FilePath == fileGltfPath, "GltfLoader.FilePath records the source path");
Check(loader.LoadedBuffers.Length == 1, "the loader allocates one buffer slot");
Check(loader.LoadedImages.Length == 0, "the loader allocates no image slots");
Check(loader.LoadedBuffers[0] is null, "buffers load lazily");

var bufferSpan = loader.GetOrLoadBuffer(0);
Check(bufferSpan.Length == BufferBytes, "GetOrLoadBuffer returns the whole buffer");
var cachedArray = loader.LoadedBuffers[0];
Check(cachedArray is not null, "GetOrLoadBuffer caches the loaded buffer");
var secondBufferSpan = loader.GetOrLoadBuffer(0);
Check(ReferenceEquals(cachedArray, loader.LoadedBuffers[0]), "a second GetOrLoadBuffer returns the cached array");
Check(bufferSpan.SequenceEqual(secondBufferSpan), "a second GetOrLoadBuffer returns the same bytes");

Check(loader.GetBufferView(0).Length == PositionBytes, "buffer view 0 is 36 bytes");
Check(loader.GetBufferView(3).Length == IndexBytes, "buffer view 3 is 6 bytes");
Check(MemoryMarshal.Cast<byte, float3>(loader.GetBufferView(0))[1] == new float3(1, 0, 2), "buffer view 0 addresses the positions");
Check(MemoryMarshal.Cast<byte, ushort>(loader.GetBufferView(3)) is [0, 1, 2], "buffer view 3 addresses the indices");

var loaderPositions = MemoryMarshal.Cast<byte, float3>(loader.GetAccessorBufferSpan(0)).ToArray();
var loaderIndices = MemoryMarshal.Cast<byte, ushort>(loader.GetAccessorBufferSpan(3)).ToArray();
Check(loaderPositions.Length == 3 && loaderPositions[1] == new float3(1, 0, 2), "the file loader reads the same positions");
Check(loaderIndices is [0, 1, 2], "the file loader reads the same indices");

// A buffer view stride that is larger than the element size is applied to the span length only.
var strided = new byte[48];
var stridedPositions = new float3[] { new(1, 0, 0), new(2, 0, 0), new(3, 0, 0) };
for (var i = 0; i < stridedPositions.Length; i++)
    MemoryMarshal.Write(strided.AsSpan(i * 16), in stridedPositions[i]);
var stridedModel = GltfUtility.DeserializeModelJson($$"""
    {
      "asset": { "version": "2.0" },
      "buffers": [{ "byteLength": 48, "uri": "data:application/gltf-buffer;base64,{{Convert.ToBase64String(strided)}}" }],
      "bufferViews": [{ "buffer": 0, "byteOffset": 0, "byteLength": 48, "byteStride": 16 }],
      "accessors": [{ "bufferView": 0, "componentType": 5126, "count": 3, "type": "VEC3" }]
    }
    """);
var stridedPath = Path.Combine(root, "strided.gltf");
File.WriteAllText(stridedPath, stridedModel.SerializeModelJson());
using (var stridedLoader = new GltfLoader(stridedPath))
{
    var span = stridedLoader.GetAccessorBufferSpan(0);
    Check(span.Length == 48, "a 16-byte stride makes the VEC3 span 48 bytes, not 36");
    Check(MemoryMarshal.Read<float3>(span[16..]) == new float3(2, 0, 0), "the caller strides by 16 to reach element 1");
}

// ------------------------------------------------------------------ external resolvers
var missingGltfPath = Path.Combine(root, "missing.gltf");
File.WriteAllText(missingGltfPath, BuildGltfJson("missing.bin"));
using (var resolverLoader = new GltfLoader(missingGltfPath))
{
    var resolved = new List<string>();
    resolverLoader.ExternalResolveBuffer = uri =>
    {
        resolved.Add(uri);
        return bin;
    };
    Check(resolverLoader.GetOrLoadBuffer(0).Length == BufferBytes, "ExternalResolveBuffer supplies a missing buffer");
    Check(resolved is ["missing.bin"], "ExternalResolveBuffer is called once with the raw URI");
    _ = resolverLoader.GetOrLoadBuffer(0);
    Check(resolved.Count == 1, "the resolved buffer is cached, so the resolver runs once");
}

// ------------------------------------------------------------------ coordinate transforms
// FlipZAxis rewrites nodes, mesh accessor data, indices, skins and animations in place.
var flipPath = Path.Combine(root, "flip.gltf");
File.WriteAllText(flipPath, BuildGltfJson("mesh.bin"));
using (var flipLoader = new GltfLoader(flipPath))
{
    flipLoader.FlipZAxis();
    Check(flipLoader.GltfJson.Nodes[0].Translation == new float3(1, 2, -3), "FlipZAxis negates node translation Z");
    Check(flipLoader.GltfJson.Nodes[1].Rotation == new floatQuat(-0.5f, -0.5f, 0.5f, 0.5f), "FlipZAxis negates quaternion X and Y");
    var flipPositions = MemoryMarshal.Cast<byte, float3>(flipLoader.GetAccessorBufferSpan(0));
    Check(flipPositions[0] == new float3(0, 0, 0), "FlipZAxis keeps the origin at the origin");
    Check(NearV(flipPositions[1], new float3(1, 0, -2)), "FlipZAxis negates mesh position Z");
    Check(NearV(flipPositions[2], new float3(0, 1, -3)), "FlipZAxis negates every position Z");
    Check(MemoryMarshal.Cast<byte, float3>(flipLoader.GetAccessorBufferSpan(1))[0] == new float3(0, 0, -1), "FlipZAxis negates normal Z");
    var flippedTangent = MemoryMarshal.Read<float4>(flipLoader.GetAccessorBufferSpan(2));
    Check(NearV(flippedTangent.XYZ, new float3(1, 0, 0)) && Near(flippedTangent.W, -1f), "FlipZAxis negates tangent Z and handedness W");
    Check(MemoryMarshal.Cast<byte, ushort>(flipLoader.GetAccessorBufferSpan(3)) is [0, 2, 1], "FlipZAxis reverses triangle winding");

    flipLoader.Scale(2f);
    Check(flipLoader.GltfJson.Nodes[0].Translation == new float3(2, 4, -6), "Scale multiplies node translation");
    Check(MemoryMarshal.Cast<byte, float3>(flipLoader.GetAccessorBufferSpan(0))[1] == new float3(2, 0, -4), "Scale multiplies mesh positions");
    Check(MemoryMarshal.Cast<byte, float3>(flipLoader.GetAccessorBufferSpan(1))[0] == new float3(0, 0, -1), "Scale leaves normals alone");
    Check(MemoryMarshal.Read<float4>(flipLoader.GetAccessorBufferSpan(2)).W == -1f, "Scale leaves tangent handedness alone");
}

var handednessPath = Path.Combine(root, "handedness.gltf");
File.WriteAllText(handednessPath, BuildGltfJson("mesh.bin"));
using (var handednessLoader = new GltfLoader(handednessPath))
{
    handednessLoader.FlipHandedness();
    Check(handednessLoader.GltfJson.Nodes[0].Translation.Z == -3, "FlipHandedness matches FlipZAxis");
}

// ------------------------------------------------------------------ images
var pngBytes = Convert.FromBase64String(
    "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8BQDwAEhQGAhKmMIQAAAABJRU5ErkJggg=="
);

var imageDoc = new Gltf
{
    Asset = new Asset { Version = "2.0" },
    Buffers =
    [
        new Brutal.GltfApi.Buffer
        {
            ByteLength = pngBytes.Length,
            Uri = "data:application/octet-stream;base64," + Convert.ToBase64String(pngBytes),
        },
    ],
    BufferViews = [new BufferView { Buffer = 0, ByteOffset = 0, ByteLength = pngBytes.Length }],
    Images = [new Image { BufferView = 0, MimeType = Image.MimeTypePng }],
    Textures = [new Texture { Source = 0 }],
};
var imagePath = Path.Combine(root, "image.gltf");
File.WriteAllText(imagePath, imageDoc.SerializeModelJson());

var imagesBefore = TextureLoader.CurrentLoadedCount;
using (var imageLoader = new GltfLoader(imagePath))
{
    Check(imageLoader.LoadedImages.Length == 1, "the loader allocates one image slot");
    var texture = imageLoader.GetOrLoadImage(0);
    Check(ReferenceEquals(texture, imageLoader.GetOrLoadImage(0)), "GetOrLoadImage caches the decoded texture");
    Check(texture.Extent.X == 1 && texture.Extent.Y == 1, "the embedded 1x1 PNG decodes to one texel");
    Check(texture.LevelCount == 1, "the 1x1 PNG has one mip level");
    Check(TextureLoader.CurrentLoadedCount == imagesBefore + 1, "a decoded image counts as one loaded texture");
}
Check(TextureLoader.CurrentLoadedCount == imagesBefore, "GltfLoader.Dispose unloads every image it decoded");

var uriImageDoc = new Gltf
{
    Asset = new Asset { Version = "2.0" },
    Images = [new Image { Uri = "data:image/png;base64," + Convert.ToBase64String(pngBytes) }],
    Textures = [new Texture { Source = 0 }],
};
var uriImagePath = Path.Combine(root, "uri-image.gltf");
File.WriteAllText(uriImagePath, uriImageDoc.SerializeModelJson());
using (var uriImageLoader = new GltfLoader(uriImagePath))
{
    Check(uriImageLoader.GetOrLoadImage(0).Extent.X == 1, "a data-URI image decodes");
}

var noUriImageDoc = new Gltf
{
    Asset = new Asset { Version = "2.0" },
    Images = [new Image()],
    Textures = [new Texture { Source = 0 }],
};
var noUriImagePath = Path.Combine(root, "no-uri-image.gltf");
File.WriteAllText(noUriImagePath, noUriImageDoc.SerializeModelJson());
using (var noUriImageLoader = new GltfLoader(noUriImagePath))
{
    Throws<NullReferenceException>(
        () => noUriImageLoader.GetOrLoadImage(0),
        "an image with neither URI nor buffer view fails with NullReferenceException"
    );
}

var embedded = new Image { Uri = "data:image/png;base64," + Convert.ToBase64String(pngBytes) };
Check(embedded.IsEmbedded(), "IsEmbedded detects a data-URI image");
Check(embedded.OpenEmbeddedImage(out var embeddedExtension).Length == pngBytes.Length, "OpenEmbeddedImage decodes the payload");
Check(embeddedExtension == "png", "OpenEmbeddedImage reports the png extension");
Check(!new Image { Uri = "textures/tex.png" }.IsEmbedded(), "IsEmbedded rejects a file URI");

var externalImageDoc = new Gltf
{
    Asset = new Asset { Version = "2.0" },
    Images = [new Image { Uri = "textures/tex.png" }],
    Textures = [new Texture { Source = 0 }],
};
var externalImagePath = Path.Combine(root, "external-image.gltf");
File.WriteAllText(externalImagePath, externalImageDoc.SerializeModelJson());
using (var externalImageLoader = new GltfLoader(externalImagePath))
{
    var requested = new List<string>();
    externalImageLoader.ExternalResolveImage = uri =>
    {
        requested.Add(uri);
        return pngBytes;
    };
    Check(externalImageLoader.GetOrLoadImage(0).Extent.X == 1, "ExternalResolveImage supplies image bytes");
    Check(requested is ["textures/tex.png"], "ExternalResolveImage is called with the raw URI");
}

using (var emptyResolverLoader = new GltfLoader(externalImagePath))
{
    emptyResolverLoader.ExternalResolveImage = _ => [];
    Throws<InvalidOperationException>(() => emptyResolverLoader.GetOrLoadImage(0), "an empty resolver result is rejected");
}

// ------------------------------------------------------------------ saving
var savedGltfPath = Path.Combine(root, "saved.gltf");
loader.SaveAsGltf(savedGltfPath);
var savedText = File.ReadAllText(savedGltfPath);
Check(savedText.Contains("\"type\":\"Vec3\"", StringComparison.Ordinal), "SaveAsGltf writes the enum member name \"Vec3\"");
Check(!savedText.Contains("VEC3", StringComparison.Ordinal), "SaveAsGltf does not write the spec string \"VEC3\"");
Check(savedText.Contains("\"alphaMode\":\"Mask\"", StringComparison.Ordinal), "SaveAsGltf writes the enum member name \"Mask\"");
Check(savedText.Contains("\"mode\":4", StringComparison.Ordinal), "SaveAsGltf writes the numeric primitive mode");

using (var savedDocument = JsonDocument.Parse(savedText))
{
    var savedRoot = savedDocument.RootElement;
    var savedNode = savedRoot.GetProperty("nodes"u8)[0];
    Check(savedNode.TryGetProperty("matrix"u8, out _), "SaveAsGltf writes the default identity node matrix");
    Check(savedNode.TryGetProperty("rotation"u8, out _) && savedNode.TryGetProperty("scale"u8, out _), "SaveAsGltf writes default TRS values");
    Check(savedNode.TryGetProperty("LightIndex"u8, out var lightIndex) && lightIndex.GetInt32() == 0, "SaveAsGltf leaks Node.LightIndex into the JSON");
    Check(savedRoot.TryGetProperty("LightData"u8, out _), "SaveAsGltf leaks Gltf.LightData into the JSON");
    Check(savedRoot.GetProperty("accessors"u8)[0].TryGetProperty("normalized"u8, out _), "SaveAsGltf writes default accessor values");
}

Check(loader.GltfJson.Buffers[0].Uri == "mesh.bin", "SaveAsGltf leaves the loaded document untouched");

var glbPath = Path.Combine(root, "saved.glb");
loader.SaveAsGlb(glbPath);
var glb = File.ReadAllBytes(glbPath);
Check(BinaryPrimitives.ReadUInt32LittleEndian(glb) == 0x46546C67, "SaveAsGlb writes the glTF magic");
Check(BinaryPrimitives.ReadUInt32LittleEndian(glb.AsSpan(4)) == 2, "SaveAsGlb writes version 2");
Check(BinaryPrimitives.ReadUInt32LittleEndian(glb.AsSpan(8)) == glb.Length, "the GLB header length matches the file");
var jsonChunkLength = BinaryPrimitives.ReadUInt32LittleEndian(glb.AsSpan(12));
Check(BinaryPrimitives.ReadUInt32LittleEndian(glb.AsSpan(16)) == 0x4E4F534A, "the first GLB chunk is JSON");
Check(jsonChunkLength % 4 == 0, "the JSON chunk is padded to four bytes");
var binChunkStart = 20 + (int)jsonChunkLength;
Check(BinaryPrimitives.ReadUInt32LittleEndian(glb.AsSpan(binChunkStart + 4)) == 0x004E4942, "the second GLB chunk is BIN");
Check(loader.GltfJson.Buffers[0].Uri == "mesh.bin", "SaveAsGlb leaves the loaded document untouched");
Check(loader.GltfJson.BufferViews[1].ByteOffset == NormalOffset, "SaveAsGlb does not remap the loaded buffer views");

var glbModel = GltfUtility.LoadModel(glbPath);
Check(glbModel.Accessors.Length == 4, "the saved GLB reloads with four accessors");
Check(glbModel.Buffers.Length == 1 && glbModel.Buffers[0].Uri is null, "the saved GLB stores its buffer in the BIN chunk");
using (var glbLoader = new GltfLoader(glbPath))
{
    Check(glbLoader.GetOrLoadBuffer(0).Length is >= BufferBytes and <= BufferBytes + 3, "the BIN chunk loads as the single buffer, padded to four bytes");
    Check(MemoryMarshal.Cast<byte, float3>(glbLoader.GetAccessorBufferSpan(0))[2] == new float3(0, 1, 3), "the saved GLB keeps the vertex data");
}

var glbStream = new MemoryStream();
loader.SaveAsGlb(glbStream);
Check(glbStream.ToArray().AsSpan().SequenceEqual(glb), "SaveAsGlb(Stream) writes the same bytes");

var gltfStream = new MemoryStream();
loader.SaveAsGltf(gltfStream);
Check(Encoding.UTF8.GetString(gltfStream.ToArray()) == savedText, "SaveAsGltf(Stream) writes the same text");

// ------------------------------------------------------------------ pack and unpack
var packedPath = Path.Combine(root, "packed.glb");
GltfUtility.Pack(fileGltfPath, packedPath);
Check(File.Exists(packedPath), "GltfUtility.Pack writes a GLB");
var packedModel = GltfUtility.LoadModel(packedPath);
Check(packedModel.BufferViews.Length == 4 && packedModel.Buffers[0].Uri is null, "Pack embeds every buffer view into the BIN chunk");

var unpackDirectory = Path.Combine(root, "unpacked");
Directory.CreateDirectory(unpackDirectory);
GltfUtility.Unpack(packedPath, unpackDirectory);
Check(File.Exists(Path.Combine(unpackDirectory, "packed.gltf")), "Unpack writes the .gltf file");
Check(File.Exists(Path.Combine(unpackDirectory, "packed.bin")), "Unpack writes the .bin file");
var unpackedPath = Path.Combine(unpackDirectory, "packed.gltf");
var unpackedModel = GltfUtility.LoadModel(unpackedPath);
Check(unpackedModel.Buffers[0].Uri == "packed.bin", "Unpack points the buffer at the extracted .bin");
Check(unpackedModel.LoadBinaryBuffer(0, unpackedPath).Length == BufferBytes, "the extracted .bin keeps the buffer bytes");

// ------------------------------------------------------------------ merge
var mergeModel = GltfUtility.DeserializeModelJson("""
    {
      "asset": { "version": "2.0" },
      "buffers": [{ "byteLength": 4 }, { "byteLength": 4 }],
      "bufferViews": [
        { "buffer": 0, "byteOffset": 0, "byteLength": 4 },
        { "buffer": 1, "byteOffset": 0, "byteLength": 4 }
      ]
    }
    """);
var merged = mergeModel.MergeBuffers([new byte[] { 1, 2, 3, 4 }, new byte[] { 5, 6, 7, 8 }]);
Check(merged.Length == 8, "MergeBuffers concatenates the inputs");
Check(mergeModel.Buffers.Length == 1 && mergeModel.Buffers[0].ByteLength == 8, "MergeBuffers collapses the buffer list");
Check(mergeModel.BufferViews[0].Buffer == 0 && mergeModel.BufferViews[0].ByteOffset == 0, "MergeBuffers keeps the first view at offset 0");
Check(mergeModel.BufferViews[1].Buffer == 0 && mergeModel.BufferViews[1].ByteOffset == 4, "MergeBuffers remaps the second view");

// ------------------------------------------------------------------ extensions
Check(model.Nodes[0].LightIndex == 0, "Node.LightIndex reads the KHR_lights_punctual index");
Check(model.Nodes[1].LightIndex is null, "Node.LightIndex is null without the extension");
var lightData = model.LightData;
Check(lightData is not null && lightData.Lights.Length == 1, "Gltf.LightData reads the document extension");
Check(lightData!.Lights[0].Type == "point", "the light type is parsed");
Check(Near(lightData.Lights[0].Intensity, 4f), "the light intensity is parsed");
Check(lightData.Lights[0].Color is [1f, 0.5f, 0.25f], "the light colour is parsed");
Check(ReferenceEquals(lightData, model.LightData), "Gltf.LightData caches the parsed extension");
Check(model.GetExtension<LightsPunctualGltfDocumentExtension>("KHR_lights_punctual") is not null, "GetExtension returns the typed extension");
Check(model.GetExtension<LightsPunctualGltfDocumentExtension>("EXT_missing") is null, "GetExtension returns null for an absent extension");

var programmaticLight = new LightsPunctualLightProperties { Type = "spot", Intensity = 2f };
model.Nodes[1].Extensions = new Dictionary<string, object> { ["custom"] = programmaticLight };
Check(
    ReferenceEquals(model.Nodes[1].GetExtension<LightsPunctualLightProperties>("custom"), programmaticLight),
    "GetExtension returns a programmatically assigned typed object"
);

// ------------------------------------------------------------------ schema rules
Throws<ArgumentOutOfRangeException>(() => _ = new Accessor { Count = 0 }, "Accessor.Count rejects zero");
Throws<ArgumentOutOfRangeException>(() => _ = new Brutal.GltfApi.Buffer { ByteLength = 0 }, "Buffer.ByteLength rejects zero");
Throws<ArgumentException>(() => _ = new Node { Children = [] }, "Node.Children rejects an empty array");
Throws<JsonException>(
    () => _ = GltfUtility.DeserializeModelJson("""{"asset":{"version":"2.0"},"accessors":[{"count":1,"type":"VEC3"}]}"""),
    "a missing required accessor property is rejected"
);
Throws<JsonException>(() => _ = GltfUtility.DeserializeModelJson("""{"asset":{}}"""), "a missing Asset.Version is rejected");
Throws<ArgumentException>(() => _ = GltfUtility.DeserializeModelJson("""{"asset":{"version":"2.0"},"meshes":[]}"""), "an empty mesh array is rejected");

// ------------------------------------------------------------------ error paths
Throws<IndexOutOfRangeException>(() => _ = loader.GetOrLoadBuffer(1), "GetOrLoadBuffer rejects an out-of-range index");
Throws<IndexOutOfRangeException>(() => _ = loader.GetBufferView(4), "GetBufferView rejects an out-of-range index");
Throws<IndexOutOfRangeException>(() => _ = loader.GetOrLoadImage(0), "GetOrLoadImage rejects an out-of-range index");
var sparseLoader = new InlineLoader(
    new Gltf
    {
        Asset = new Asset { Version = "2.0" },
        Accessors = [new Accessor { Count = 1, ComponentType = Accessor.ComponentTypeEnum.Float, Type = Accessor.TypeEnum.Vec3 }],
    },
    []
);
Throws<Exception>(() => _ = sparseLoader.GetAccessorBufferSpan(0), "an accessor without a buffer view is rejected");
Throws<NotSupportedException>(
    () => _ = new Accessor { Count = 1, ComponentType = Accessor.ComponentTypeEnum.Byte, Type = Accessor.TypeEnum.Mat3 }.ElementSize(),
    "a Mat3/byte accessor is rejected"
);
Throws<InvalidOperationException>(
    () => _ = new Accessor { Count = 1, ComponentType = (Accessor.ComponentTypeEnum)1, Type = Accessor.TypeEnum.Vec3 }.ElementSize(),
    "an unknown component type is rejected"
);
Throws<InvalidOperationException>(
    () => _ = new Accessor { Count = 1, ComponentType = Accessor.ComponentTypeEnum.Float, Type = (Accessor.TypeEnum)99 }.ElementSize(),
    "an unknown accessor type is rejected"
);

var emptyPath = Path.Combine(root, "empty.gltf");
File.WriteAllText(emptyPath, """{"asset":{"version":"2.0"}}""");
using (var emptyLoader = new GltfLoader(emptyPath))
{
    Check(emptyLoader.LoadedBuffers.Length == 0, "a document without buffers allocates no buffer slots");
    Throws<NullReferenceException>(() => _ = emptyLoader.GetBufferView(0), "GetBufferView throws when the document has no buffer views");
    Throws<NullReferenceException>(() => _ = emptyLoader.GltfJson.Nodes.Length, "absent document arrays stay null");
}

var shortBufferPath = Path.Combine(root, "short-buffer.gltf");
File.WriteAllText(shortBufferPath, """
    {
      "asset": { "version": "2.0" },
      "buffers": [{ "byteLength": 4, "uri": "data:application/gltf-buffer;base64,AAAAAAAAAAA=" }]
    }
    """);
using (var shortBufferLoader = new GltfLoader(shortBufferPath))
{
    Throws<InvalidDataException>(() => _ = shortBufferLoader.GetOrLoadBuffer(0), "a buffer shorter than its declared byteLength is rejected");
}

Throws<FileNotFoundException>(() => _ = new GltfLoader(Path.Combine(root, "absent.gltf")), "GltfLoader rejects a missing file");

var imageUriBufferPath = Path.Combine(root, "image-uri-buffer.gltf");
File.WriteAllText(imageUriBufferPath, $$"""
    {
      "asset": { "version": "2.0" },
      "buffers": [{ "byteLength": 4, "uri": "data:image/png;base64,AAAAAA==" }]
    }
    """);
using (var imageUriLoader = new GltfLoader(imageUriBufferPath))
{
    Throws<IOException>(
        () => _ = imageUriLoader.GetOrLoadBuffer(0),
        "a data URI whose media type is not a glTF buffer type is treated as a file path"
    );
}

var badGlbPath = Path.Combine(root, "bad.glb");
using (var badGlb = new BinaryWriter(File.Create(badGlbPath)))
{
    badGlb.Write(0x46546C67u);
    badGlb.Write(1u);
    badGlb.Write(12u);
}
Throws<InvalidDataException>(() => _ = GltfUtility.LoadModel(badGlbPath), "LoadModel rejects a GLB with version 1");

// ------------------------------------------------------------------ summary
Console.WriteLine();
Console.WriteLine($"{checks} checks, {failures} failed");
return failures == 0 ? 0 : 1;

void Check(bool condition, string label)
{
    checks++;
    if (condition)
    {
        Console.WriteLine($"ok   {label}");
        return;
    }
    failures++;
    Console.WriteLine($"FAIL {label}");
}

static bool Near(float actual, float expected, float tolerance = 1e-4f) => MathF.Abs(actual - expected) <= tolerance;

static bool NearV(float3 actual, float3 expected, float tolerance = 1e-4f) =>
    float3.Distance(actual, expected) <= tolerance;

void Throws<TException>(Action action, string label)
    where TException : Exception
{
    try
    {
        action();
    }
    catch (TException)
    {
        Check(true, label);
        return;
    }
    catch (Exception exception)
    {
        Check(false, $"{label} (threw {exception.GetType().Name})");
        return;
    }
    Check(false, $"{label} (no exception)");
}

sealed class InlineLoader(Gltf gltf, byte[] buffer) : IGltfLoader
{
    public Gltf GltfJson { get; } = gltf;

    public ReadOnlySpan<byte> GetBufferView(int bufferViewIndex)
    {
        var view = GltfJson.BufferViews[bufferViewIndex];
        return buffer.AsSpan(view.ByteOffset, view.ByteLength);
    }
}
