/*
 * DocsMeshOptimizer
 *
 * Builds a small grid mesh, reorders its index buffer for vertex cache, simplifies it,
 * de-duplicates a mesh with a duplicate vertex, and measures a triangle's bounding sphere.
 * Checks the statistics and descriptor structs against values the native library writes,
 * feeds truncated and corrupted streams to the decoders, and compares the managed entry
 * points with the exports of the shipped native binary.
 * Prints each result and asserts it.
 */

#:property AllowUnsafeBlocks=true
#:package Ahwoo.Brutal.MeshOptimizer@2026.10.2
#:package Ahwoo.Brutal.Core@2026.10.4

using System.Reflection;
using System.Runtime.InteropServices;
using Brutal;
using Brutal.MeshOptimizer;
using Brutal.Pointers;

const int GridSize = 4;
const int VertexCount = (GridSize + 1) * (GridSize + 1);
const int Stride = 12; // float3 position

static int[] BuildGridTriangles()
{
    var result = new int[(GridSize * GridSize) * 6];
    var cursor = 0;

    for (var y = 0; y < GridSize; y++)
    for (var x = 0; x < GridSize; x++)
    {
        var i = y * (GridSize + 1) + x;

        result[cursor++] = i;
        result[cursor++] = i + 1;
        result[cursor++] = i + GridSize + 1;

        result[cursor++] = i + 1;
        result[cursor++] = i + GridSize + 2;
        result[cursor++] = i + GridSize + 1;
    }

    return result;
}

static int[] ScrambleTriangles(int[] source)
{
    // Even triangles first, then odd triangles: no triangle changes, the traversal does.
    var result = new int[source.Length];
    var cursor = 0;

    for (var t = 0; t < source.Length / 3; t += 2)
    for (var k = 0; k < 3; k++)
        result[cursor++] = source[t * 3 + k];

    for (var t = 1; t < source.Length / 3; t += 2)
    for (var k = 0; k < 3; k++)
        result[cursor++] = source[t * 3 + k];

    return result;
}

static float[] BuildGridPositions()
{
    var positions = new float[VertexCount * 3];

    for (var y = 0; y <= GridSize; y++)
    for (var x = 0; x <= GridSize; x++)
    {
        var i = (y * (GridSize + 1) + x) * 3;
        positions[i + 0] = x;
        positions[i + 1] = y;
        positions[i + 2] = 0;
    }

    return positions;
}

// Reads the exported names of a PE image using its export directory.
static string[] ReadExportedNames(string path)
{
    var image = File.ReadAllBytes(path);
    var peOffset = BitConverter.ToInt32(image, 0x3C);
    var sectionCount = BitConverter.ToUInt16(image, peOffset + 6);
    var optionalSize = BitConverter.ToUInt16(image, peOffset + 20);
    var optional = peOffset + 24;
    var magic = BitConverter.ToUInt16(image, optional);
    var directory = optional + (magic == 0x20B ? 112 : 96);
    var exportRva = BitConverter.ToInt32(image, directory);

    int OffsetOf(int rva)
    {
        for (var i = 0; i < sectionCount; i++)
        {
            var header = optional + optionalSize + i * 40;
            var va = BitConverter.ToInt32(image, header + 12);
            var size = Math.Max(BitConverter.ToInt32(image, header + 8), BitConverter.ToInt32(image, header + 16));

            if (rva >= va && rva < va + size)
                return BitConverter.ToInt32(image, header + 20) + rva - va;
        }

        throw new InvalidOperationException($"no PE section contains RVA {rva}");
    }

    var exportTable = OffsetOf(exportRva);
    var nameCount = BitConverter.ToInt32(image, exportTable + 24);
    var namesOffset = OffsetOf(BitConverter.ToInt32(image, exportTable + 32));
    var names = new string[nameCount];

    for (var i = 0; i < nameCount; i++)
    {
        var offset = OffsetOf(BitConverter.ToInt32(image, namesOffset + i * 4));
        var end = Array.IndexOf(image, (byte)0, offset);
        names[i] = System.Text.Encoding.ASCII.GetString(image, offset, end - offset);
    }

    return names;
}

var positions = BuildGridPositions();
var original = BuildGridTriangles();
var indices = ScrambleTriangles(original);

Console.WriteLine($"grid: {VertexCount} vertices, {indices.Length / 3} triangles, {indices.Length} indices");

unsafe
{
    // 1. Vertex cache analysis and reordering.
    fixed (int* p = indices)
    fixed (float* v = positions)
    {
        var before = MeshOptimizer.AnalyzeVertexCache(p, indices.Length, VertexCount, 16, 0, 0);
        MeshOptimizer.OptimizeVertexCache(p, p, indices.Length, VertexCount);
        var after = MeshOptimizer.AnalyzeVertexCache(p, indices.Length, VertexCount, 16, 0, 0);

        Console.WriteLine($"ACMR: {before.Acmr:F4} -> {after.Acmr:F4}");
        Console.WriteLine($"ATVR: {before.Atvr:F4} -> {after.Atvr:F4}");
        Console.WriteLine($"vertices transformed: {before.VerticesTransformed} -> {after.VerticesTransformed}");

        if (!(after.Acmr <= before.Acmr) || !(after.VerticesTransformed <= before.VerticesTransformed))
            throw new InvalidOperationException("OptimizeVertexCache increased vertex work");

        if (after.Atvr < 1.0f)
            throw new InvalidOperationException($"ATVR below the documented best case: {after.Atvr}");

        // The four statistics fields must agree with each other.
        var triangleCount = indices.Length / 3f;

        if (MathF.Abs(before.Acmr - before.VerticesTransformed / triangleCount) > 1e-4f
            || MathF.Abs(before.Atvr - before.VerticesTransformed / (float)VertexCount) > 1e-4f
            || before.WarpsExecuted < 1)
            throw new InvalidOperationException("MeshOptVertexCacheStatistics fields are inconsistent");

        // 2. Simplification to half the original triangle count.
        var targetIndexCount = indices.Length / 2;
        var simplified = new int[indices.Length];

        fixed (int* d = simplified)
        fixed (float* err = stackalloc float[1])
        {
            var newIndexCount = (int)MeshOptimizer.Simplify(
                d, p, indices.Length, v, VertexCount, (ByteSize64)Stride, targetIndexCount, 1.0f, 0, err);

            Console.WriteLine($"simplify: {indices.Length / 3} -> {newIndexCount / 3} triangles, error {err[0]:F6}");

            if (newIndexCount > targetIndexCount || newIndexCount <= 0 || newIndexCount % 3 != 0)
                throw new InvalidOperationException($"unexpected simplified index count: {newIndexCount}");
        }
    }

    // 3. Vertex remap on a mesh with a duplicate vertex.
    var quadPositions = new float[]
    {
        0, 0, 0, // 0
        1, 0, 0, // 1
        0, 1, 0, // 2
        0, 0, 0, // 3, binary duplicate of vertex 0
    };

    var quadNormals = new float[]
    {
        0, 0, 1,
        0, 0, 1,
        0, 0, 1,
        0, 0, 1,
    };

    var quadIndices = new[] { 0, 1, 2, 3, 2, 1 };
    var remap = new int[4];
    var remapped = new int[quadIndices.Length];

    fixed (float* v = quadPositions)
    fixed (int* i = quadIndices)
    fixed (int* r = remap)
    fixed (int* d = remapped)
    {
        var uniqueVertices = (int)MeshOptimizer.GenerateVertexRemap(r, i, quadIndices.Length, v, 4, (ByteSize64)Stride);

        Console.WriteLine($"remap: {uniqueVertices} unique vertices, table [{remap[0]}, {remap[1]}, {remap[2]}, {remap[3]}]");

        if (uniqueVertices != 3 || remap[3] != remap[0])
            throw new InvalidOperationException("GenerateVertexRemap did not merge the duplicate vertex");

        MeshOptimizer.RemapIndexBuffer(d, i, quadIndices.Length, r);

        Console.WriteLine($"remapped indices: [{string.Join(", ", remapped)}]");

        if (remapped[3] != remapped[0] || remapped[4] != remapped[2])
            throw new InvalidOperationException("RemapIndexBuffer did not apply the remap table");
    }

    // 3b. The same remap through two MeshOptStream descriptors must match the single-stream result.
    fixed (float* v = quadPositions)
    fixed (float* n = quadNormals)
    fixed (int* i = quadIndices)
    fixed (int* r = remap)
    {
        var streams = stackalloc MeshOptStream[2];
        streams[0] = new MeshOptStream { Data = (Ptr)v, Size = (ByteSize64)Stride, Stride = (ByteSize64)Stride };
        streams[1] = new MeshOptStream { Data = (Ptr)n, Size = (ByteSize64)Stride, Stride = (ByteSize64)Stride };

        var uniqueStreamed = (int)MeshOptimizer.GenerateVertexRemapMulti(
            r, i, quadIndices.Length, 4, (Ptr<MeshOptStream>)streams, 2);

        Console.WriteLine($"stream remap: {uniqueStreamed} unique vertices, table [{remap[0]}, {remap[1]}, {remap[2]}, {remap[3]}]");

        if (uniqueStreamed != 3 || remap[3] != remap[0] || remap[1] != 1 || remap[2] != 2)
            throw new InvalidOperationException("GenerateVertexRemapMulti did not read the MeshOptStream fields");
    }

    // 4. Bounding sphere and normal cone of one triangle.
    var triangle = new float[] { 0, 0, 0, 1, 0, 0, 0, 1, 0 };
    var triangleIndices = new[] { 0, 1, 2 };

    fixed (float* v = triangle)
    fixed (int* i = triangleIndices)
    {
        var bounds = MeshOptimizer.ComputeClusterBounds(i, 3, v, 3, (ByteSize64)Stride);
        var expectedRadius = MathF.Sqrt(0.5f);

        Console.WriteLine($"bounds: radius {bounds.Radius:F6}, cutoff {bounds.ConeCutoff:F4}");
        Console.WriteLine($"bounds: center <{bounds.Center.X:F4}, {bounds.Center.Y:F4}, {bounds.Center.Z:F4}>, axis <{bounds.ConeAxis.X:F4}, {bounds.ConeAxis.Y:F4}, {bounds.ConeAxis.Z:F4}>");
        Console.WriteLine($"bounds: 8-bit axis <{bounds.ConeAxisS8.X}, {bounds.ConeAxisS8.Y}, {bounds.ConeAxisS8.Z}>, 8-bit cutoff {bounds.ConeCutoffS8}");

        if (MathF.Abs(bounds.Radius - expectedRadius) > 1e-3f)
            throw new InvalidOperationException($"unexpected bounds radius: {bounds.Radius}");

        // Every MeshOptBounds field must hold the value the native library wrote.
        if (MathF.Abs(bounds.Center.X - 0.5f) > 1e-4f || MathF.Abs(bounds.Center.Y - 0.5f) > 1e-4f || MathF.Abs(bounds.Center.Z) > 1e-4f)
            throw new InvalidOperationException($"unexpected bounds center: {bounds.Center}");

        if (MathF.Abs(bounds.ConeApex.X - bounds.Center.X) > 1e-4f || MathF.Abs(bounds.ConeApex.Y - bounds.Center.Y) > 1e-4f)
            throw new InvalidOperationException($"unexpected cone apex: {bounds.ConeApex}");

        var axisLength = MathF.Sqrt(
            bounds.ConeAxis.X * bounds.ConeAxis.X
            + bounds.ConeAxis.Y * bounds.ConeAxis.Y
            + bounds.ConeAxis.Z * bounds.ConeAxis.Z);

        if (MathF.Abs(axisLength - 1f) > 1e-4f || MathF.Abs(bounds.ConeAxis.Z) < 1f - 1e-4f)
            throw new InvalidOperationException($"unexpected cone axis: {bounds.ConeAxis}");

        if (bounds.ConeCutoff is < -1f or > 1f)
            throw new InvalidOperationException($"cone cutoff out of range: {bounds.ConeCutoff}");

        if (MathF.Abs(bounds.ConeAxisS8.X / 127f - bounds.ConeAxis.X) > 1f / 127f
            || MathF.Abs(bounds.ConeAxisS8.Y / 127f - bounds.ConeAxis.Y) > 1f / 127f
            || MathF.Abs(bounds.ConeAxisS8.Z / 127f - bounds.ConeAxis.Z) > 1f / 127f)
            throw new InvalidOperationException($"8-bit cone axis does not match the float axis: {bounds.ConeAxisS8}");

        if (MathF.Abs(bounds.ConeCutoffS8 / 127f - bounds.ConeCutoff) > 1f / 127f)
            throw new InvalidOperationException($"8-bit cone cutoff does not match the float cutoff: {bounds.ConeCutoffS8}");

        // ComputeSphereBounds fills only the sphere fields.
        var sphere = MeshOptimizer.ComputeSphereBounds(v, 3, (ByteSize64)Stride, default, (ByteSize64)0);

        Console.WriteLine($"sphere: radius {sphere.Radius:F6}, cone apex <{sphere.ConeApex.X}, {sphere.ConeApex.Y}, {sphere.ConeApex.Z}>");

        if (MathF.Abs(sphere.Radius - expectedRadius) > 1e-3f
            || MathF.Abs(sphere.Center.X - 0.5f) > 1e-4f
            || sphere.ConeApex.X != 0f || sphere.ConeApex.Y != 0f || sphere.ConeApex.Z != 0f
            || sphere.ConeAxis.X != 0f || sphere.ConeAxis.Y != 0f || sphere.ConeAxis.Z != 0f
            || sphere.ConeCutoff != 0f)
            throw new InvalidOperationException("ComputeSphereBounds did not fill MeshOptBounds as documented");
    }

    // 4b. Fetch, overdraw, and coverage statistics.
    fixed (int* p = original)
    fixed (float* v = positions)
    {
        var fetch = MeshOptimizer.AnalyzeVertexFetch(p, original.Length, VertexCount, (ByteSize64)Stride);
        var expectedOverfetch = fetch.BytesFetched / (float)(VertexCount * Stride);

        Console.WriteLine($"fetch: {fetch.BytesFetched} bytes, overfetch {fetch.Overfetch:F6}");

        if (fetch.BytesFetched <= 0 || MathF.Abs(fetch.Overfetch - expectedOverfetch) > 1e-3f)
            throw new InvalidOperationException("MeshOptVertexFetchStatistics fields are inconsistent");
    }

    var flatTriangle = new float[] { 0, 0, 0, 1, 0, 0, 0, 1, 0 };
    var doubledTriangle = new[] { 0, 1, 2, 0, 1, 2 };

    fixed (float* v = flatTriangle)
    fixed (int* d = doubledTriangle)
    {
        var overdraw = MeshOptimizer.AnalyzeOverdraw(d, doubledTriangle.Length, v, 3, (ByteSize64)Stride);

        Console.WriteLine($"overdraw: {overdraw.PixelsCovered} covered, {overdraw.PixelsShaded} shaded, ratio {overdraw.Overdraw:F4}");

        if (overdraw.PixelsCovered <= 0
            || overdraw.PixelsShaded != overdraw.PixelsCovered * 2
            || MathF.Abs(overdraw.Overdraw - 2f) > 1e-4f)
            throw new InvalidOperationException("MeshOptOverdrawStatistics fields are inconsistent");

        var coverage = MeshOptimizer.AnalyzeCoverage(d, 3, v, 3, (ByteSize64)Stride);

        Console.WriteLine($"coverage: <{coverage.Coverage.X:F4}, {coverage.Coverage.Y:F4}, {coverage.Coverage.Z:F4}>, extent {coverage.Extent:F4}");

        if (MathF.Abs(coverage.Coverage.X) > 1e-6f || MathF.Abs(coverage.Coverage.Y) > 1e-6f
            || coverage.Coverage.Z <= 0f || coverage.Coverage.Z > 1f
            || MathF.Abs(coverage.Extent - 1f) > 1e-6f)
            throw new InvalidOperationException("MeshOptCoverageStatistics fields are inconsistent");
    }

    // 5. Meshlet header and micro index buffers.
    var meshletBound = Math.Max(1, (int)MeshOptimizer.BuildMeshletsBound(original.Length, (ByteSize64)64, (ByteSize64)64));
    var meshlets = new MeshOptMeshlet[meshletBound];
    var meshletVertices = new int[meshletBound * 64];
    var meshletTriangles = new byte[meshletBound * 64 * 3];

    fixed (int* p = original)
    fixed (float* v = positions)
    fixed (MeshOptMeshlet* m = meshlets)
    fixed (int* mv = meshletVertices)
    fixed (byte* mt = meshletTriangles)
    {
        var meshletCount = (int)MeshOptimizer.BuildMeshlets(
            m, mv, mt, p, original.Length, v, VertexCount, (ByteSize64)Stride, (ByteSize64)64, (ByteSize64)64, 0f);

        Console.WriteLine($"meshlets: {meshletCount} for {original.Length / 3} triangles");

        if (meshletCount <= 0 || meshletCount > meshletBound)
            throw new InvalidOperationException($"unexpected meshlet count: {meshletCount}");

        var coveredTriangles = 0;

        for (var i = 0; i < meshletCount; i++)
        {
            var meshlet = meshlets[i];

            if (meshlet.VertexCount <= 0 || meshlet.VertexCount > 64
                || meshlet.TriangleCount <= 0 || meshlet.TriangleCount > 64)
                throw new InvalidOperationException($"meshlet {i} has an invalid count: {meshlet.VertexCount}/{meshlet.TriangleCount}");

            if (meshlet.VertexOffset < 0 || meshlet.VertexOffset + meshlet.VertexCount > meshletVertices.Length
                || meshlet.TriangleOffset < 0 || meshlet.TriangleOffset + meshlet.TriangleCount * 3 > meshletTriangles.Length)
                throw new InvalidOperationException($"meshlet {i} has an invalid offset: {meshlet.VertexOffset}/{meshlet.TriangleOffset}");

            for (var k = 0; k < meshlet.VertexCount; k++)
            {
                var vertex = meshletVertices[meshlet.VertexOffset + k];

                if (vertex < 0 || vertex >= VertexCount)
                    throw new InvalidOperationException($"meshlet {i} references vertex {vertex}");
            }

            coveredTriangles += meshlet.TriangleCount;
        }

        if (coveredTriangles != original.Length / 3)
            throw new InvalidOperationException($"meshlets cover {coveredTriangles} of {original.Length / 3} triangles");
    }
}

// 6. Quantization helpers.
var halfOne = MeshOptimizer.QuantizeHalf(1.0f);
var backToOne = MeshOptimizer.DequantizeHalf(0x3C00);
var third = 1.0f / 3.0f;
var quantizedThird = MeshOptimizer.QuantizeFloat(third, 8);

Console.WriteLine($"quantize half: 1.0 -> 0x{halfOne:X4}, 0x3C00 -> {backToOne}");
Console.WriteLine($"quantize float: {third:F6} -> {quantizedThird:F6}");

if (halfOne != 0x3C00 || backToOne != 1.0f)
    throw new InvalidOperationException("half precision round trip failed");

if ((BitConverter.SingleToInt32Bits(quantizedThird) & 0x7FFF) != 0)
    throw new InvalidOperationException("QuantizeFloat did not clear the low mantissa bits");

if (MathF.Abs(quantizedThird - third) > 0.001f)
    throw new InvalidOperationException($"QuantizeFloat drifted too far: {quantizedThird}");

// 7. Struct layouts declared by the bindings.
unsafe
{
    Console.WriteLine($"layout: MeshOptMeshlet={sizeof(MeshOptMeshlet)}, MeshOptBounds={sizeof(MeshOptBounds)}, MeshOptStream={sizeof(MeshOptStream)}");

    if (sizeof(MeshOptMeshlet) != 16 || sizeof(MeshOptBounds) != 48 || sizeof(MeshOptStream) != 24)
        throw new InvalidOperationException("unexpected struct size");
}

// 8. Entry point coverage: every declaration must name an export of the shipped binary,
//    and the binary must export nothing the bindings do not declare.
var declared = typeof(MeshOptimizer)
    .GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly)
    .Select(method => "meshopt_" + char.ToLowerInvariant(method.Name[0]) + method.Name[1..])
    .OrderBy(name => name, StringComparer.Ordinal)
    .ToArray();

var nativePath = Path.Combine(
    AppContext.BaseDirectory, "runtimes", "win-x64", "native", "meshoptimizer.dll");

if (!File.Exists(nativePath))
{
    Console.WriteLine($"entry points: {declared.Length} declared, export check skipped, no {nativePath}");
}
else
{
    var exported = ReadExportedNames(nativePath)
        .Where(name => name.StartsWith("meshopt_", StringComparison.Ordinal))
        .OrderBy(name => name, StringComparer.Ordinal)
        .ToArray();

    Console.WriteLine($"entry points: {declared.Length} declared, {exported.Length} exported by meshoptimizer.dll");

    if (!declared.SequenceEqual(exported, StringComparer.Ordinal))
    {
        var missing = exported.Except(declared).Concat(declared.Except(exported));

        throw new InvalidOperationException($"bindings and native exports differ: [{string.Join(", ", missing)}]");
    }

    var handle = NativeLibrary.Load(nativePath);

    if (!declared.All(name => NativeLibrary.TryGetExport(handle, name, out _)))
        throw new InvalidOperationException("a declared entry point does not resolve in meshoptimizer.dll");
}

// 9. Malformed input. The decoders are documented as safe for untrusted input: a truncated or
//    corrupted stream must not throw and must not write past the destination the caller sized,
//    truncation must report a non-zero error code, and a successful decode is not validated
//    against any vertex count.
var indexBound = (int)MeshOptimizer.EncodeIndexBufferBound(indices.Length, VertexCount);
var indexPayload = indices.Length * 4;
const int DecodeGuard = 32;
const byte GuardFill = 0xCD;
var indexStream = new byte[indexBound];
var indexStreamSize = 0;
var decodeBuffer = new byte[DecodeGuard + indexPayload + DecodeGuard];
var decodedIndices = new int[indices.Length];

unsafe
{
    fixed (int* p = indices)
    fixed (byte* b = indexStream)
        indexStreamSize = (int)MeshOptimizer.EncodeIndexBuffer(
            (Ptr<byte>)b, (ByteSize64)indexBound, (Ptr<int>)p, indices.Length);

    static bool GuardIntact(byte[] buffer, int payload)
    {
        for (var i = 0; i < DecodeGuard; i++)
        {
            if (buffer[i] != GuardFill || buffer[DecodeGuard + payload + i] != GuardFill)
                return false;
        }

        return true;
    }

    int DecodeIndexStream(byte[] source, int sourceSize)
    {
        Array.Fill(decodeBuffer, GuardFill);

        int code;
        fixed (byte* d = decodeBuffer)
        fixed (byte* s = source)
            code = MeshOptimizer.DecodeIndexBuffer(
                (Ptr)(d + DecodeGuard), indices.Length, (ByteSize64)4, (Ptr<byte>)s, (ByteSize64)sourceSize);

        // Copy whatever the decoder left behind so the caller can inspect it.
        Buffer.BlockCopy(decodeBuffer, DecodeGuard, decodedIndices, 0, indexPayload);

        return code;
    }

    // The index decoder preserves the triangles but may rotate the corners of a triangle,
    // so compare the triangle set with each triangle's winding order kept.
    static string[] Triangles(int[] source)
    {
        var result = new string[source.Length / 3];

        for (var t = 0; t < result.Length; t++)
        {
            int a = source[t * 3 + 0], b = source[t * 3 + 1], c = source[t * 3 + 2];

            if (a <= b && a <= c)
                result[t] = $"{a},{b},{c}";
            else if (b <= c)
                result[t] = $"{b},{c},{a}";
            else
                result[t] = $"{c},{a},{b}";
        }

        Array.Sort(result, StringComparer.Ordinal);

        return result;
    }

    var roundTrip = DecodeIndexStream(indexStream, indexStreamSize);
    var sameTriangles = Triangles(decodedIndices).SequenceEqual(Triangles(indices), StringComparer.Ordinal);
    var rotatedCorners = 0;

    for (var t = 0; t < indices.Length / 3; t++)
    {
        if (decodedIndices[t * 3 + 0] != indices[t * 3 + 0]
            || decodedIndices[t * 3 + 1] != indices[t * 3 + 1]
            || decodedIndices[t * 3 + 2] != indices[t * 3 + 2])
            rotatedCorners++;
    }

    if (roundTrip != 0 || !GuardIntact(decodeBuffer, indexPayload) || !sameTriangles || rotatedCorners == 0)
        throw new InvalidOperationException(
            $"valid stream did not decode to the same triangles: code {roundTrip}, guard {(GuardIntact(decodeBuffer, indexPayload) ? "intact" : "broken")}, triangles {sameTriangles}, rotated {rotatedCorners}");

    Console.WriteLine($"decode: {indexStreamSize} bytes, {indices.Length / 3} triangles restored, {rotatedCorners} with rotated corners, code {roundTrip}");

    // Every strict prefix must be rejected, and no byte outside the destination may change.
    var acceptedTruncations = 0;
    var damagedGuards = 0;

    for (var size = 0; size < indexStreamSize; size++)
    {
        var truncated = new byte[Math.Max(size, 1)];
        Array.Copy(indexStream, truncated, size);

        var code = DecodeIndexStream(truncated, size);

        if (code >= 0)
            acceptedTruncations++;

        if (!GuardIntact(decodeBuffer, indexPayload))
            damagedGuards++;
    }

    if (acceptedTruncations != 0 || damagedGuards != 0)
        throw new InvalidOperationException(
            $"truncated input: {acceptedTruncations} accepted, {damagedGuards} wrote outside the destination");

    Console.WriteLine($"decode truncations: {indexStreamSize} prefixes, {acceptedTruncations} accepted, {damagedGuards} overran");

    // Single-byte corruption: the call must return, never report a positive code, never overrun.
    // A zero code is allowed, and its indices are not checked against VertexCount by contract.
    var corruptionSuccesses = 0;
    var corruptionOutOfRange = 0;
    var corruptionPositive = 0;

    for (var position = 0; position < indexStreamSize; position++)
    {
        var corrupted = (byte[])indexStream.Clone();
        corrupted[position] ^= 0x5A;

        var code = DecodeIndexStream(corrupted, indexStreamSize);

        if (code > 0)
            corruptionPositive++;

        if (code != 0)
            continue;

        corruptionSuccesses++;

        for (var i = 0; i < decodedIndices.Length; i++)
        {
            if ((uint)decodedIndices[i] >= VertexCount)
            {
                corruptionOutOfRange++;
                break;
            }
        }

        if (!GuardIntact(decodeBuffer, indexPayload))
            damagedGuards++;
    }

    // Rejected input is the majority; the cases that decode are the ones the doc warns about.
    if (corruptionPositive != 0 || damagedGuards != 0 || corruptionOutOfRange == 0)
        throw new InvalidOperationException(
            $"corrupted input: {corruptionPositive} positive codes, {damagedGuards} overran, {corruptionOutOfRange} out-of-range");

    Console.WriteLine($"decode corruptions: {indexStreamSize} cases, {corruptionSuccesses} decoded, {corruptionOutOfRange} with out-of-range indices");

    // The decoder has no vertex count to validate against, so indices outside any caller model
    // survive a clean decode. This is the documented "may produce out-of-range indices".
    var wideIndices = new int[indices.Length];

    for (var i = 0; i < wideIndices.Length; i++)
        wideIndices[i] = 1_000_000 - i;

    var wideBound = (int)MeshOptimizer.EncodeIndexBufferBound(wideIndices.Length, 1_000_001);
    var wideStream = new byte[wideBound];
    var wideStreamSize = 0;

    fixed (int* w = wideIndices)
    fixed (byte* b = wideStream)
        wideStreamSize = (int)MeshOptimizer.EncodeIndexBuffer(
            (Ptr<byte>)b, (ByteSize64)wideBound, (Ptr<int>)w, wideIndices.Length);

    // Same stream, decoded into a destination sized for the original 25-vertex mesh.
    var wideCode = DecodeIndexStream(wideStream, wideStreamSize);
    var unclamped = 0;

    for (var i = 0; i < decodedIndices.Length; i++)
    {
        if ((uint)decodedIndices[i] >= VertexCount)
            unclamped++;
    }

    if (wideCode != 0 || unclamped == 0)
        throw new InvalidOperationException(
            $"decoder output was clamped to the vertex count: code {wideCode}, {unclamped} out-of-range indices");

    Console.WriteLine($"decode range: code {wideCode}, {unclamped} of {decodedIndices.Length} indices above the vertex count, first {decodedIndices[0]}");

    // The other decoders share the contract. Truncations are rejected and no destination byte
    // outside the documented size changes.
    var sequenceBound = (int)MeshOptimizer.EncodeIndexSequenceBound(indices.Length, VertexCount);
    var sequenceStream = new byte[sequenceBound];
    var sequenceSize = 0;

    fixed (int* p = indices)
    fixed (byte* b = sequenceStream)
        sequenceSize = (int)MeshOptimizer.EncodeIndexSequence(
            (Ptr<byte>)b, (ByteSize64)sequenceBound, (Ptr<int>)p, indices.Length);

    var sequenceAccepted = 0;

    for (var size = 0; size <= sequenceSize; size++)
    {
        var truncated = new byte[Math.Max(size, 1)];
        Array.Copy(sequenceStream, truncated, size);

        Array.Fill(decodeBuffer, GuardFill);

        int code;
        fixed (byte* d = decodeBuffer)
        fixed (byte* s = truncated)
            code = MeshOptimizer.DecodeIndexSequence(
                (Ptr)(d + DecodeGuard), indices.Length, (ByteSize64)4, (Ptr<byte>)s, (ByteSize64)size);

        if (code >= 0 && size != sequenceSize)
            sequenceAccepted++;

        if (!GuardIntact(decodeBuffer, indexPayload))
            damagedGuards++;
    }

    // The sequence codec is lossless, unlike the triangle-list codec.
    var sequenceRestored = true;

    for (var i = 0; i < indices.Length; i++)
    {
        if (BitConverter.ToInt32(decodeBuffer, DecodeGuard + i * 4) != indices[i])
            sequenceRestored = false;
    }

    Console.WriteLine($"sequence decode: {sequenceSize} bytes, {sequenceAccepted} truncated prefixes accepted, exact {(sequenceRestored ? "yes" : "no")}");

    if (sequenceAccepted != 0 || damagedGuards != 0 || !sequenceRestored)
        throw new InvalidOperationException(
            $"sequence decode: {sequenceAccepted} truncated prefixes accepted, {damagedGuards} overran, exact {sequenceRestored}");

    var vertexPayload = VertexCount * Stride;
    var vertexBound = (int)MeshOptimizer.EncodeVertexBufferBound(VertexCount, (ByteSize64)Stride);
    var vertexStream = new byte[vertexBound];
    var vertexStreamSize = 0;

    fixed (float* v = positions)
    fixed (byte* b = vertexStream)
        vertexStreamSize = (int)MeshOptimizer.EncodeVertexBuffer(
            (Ptr<byte>)b, (ByteSize64)vertexBound, (Ptr<float>)v, VertexCount, (ByteSize64)Stride);

    var vertexLoad = new byte[DecodeGuard + vertexPayload + DecodeGuard];
    var vertexAccepted = 0;

    for (var size = 0; size <= vertexStreamSize; size++)
    {
        var truncated = new byte[Math.Max(size, 1)];
        Array.Copy(vertexStream, truncated, size);

        Array.Fill(vertexLoad, GuardFill);

        int code;
        fixed (byte* d = vertexLoad)
        fixed (byte* s = truncated)
            code = MeshOptimizer.DecodeVertexBuffer(
                (Ptr)(d + DecodeGuard), VertexCount, (ByteSize64)Stride, (Ptr<byte>)s, (ByteSize64)size);

        if (code >= 0 && size != vertexStreamSize)
            vertexAccepted++;

        if (!GuardIntact(vertexLoad, vertexPayload))
            damagedGuards++;
    }

    var expectedVertices = new byte[vertexPayload];
    Buffer.BlockCopy(positions, 0, expectedVertices, 0, vertexPayload);
    var vertexRestored = expectedVertices.AsSpan().SequenceEqual(
        vertexLoad.AsSpan(DecodeGuard, vertexPayload));

    Console.WriteLine($"vertex decode: {vertexStreamSize} bytes, {vertexAccepted} truncated prefixes accepted, exact {(vertexRestored ? "yes" : "no")}");

    if (vertexAccepted != 0 || damagedGuards != 0 || !vertexRestored)
        throw new InvalidOperationException(
            $"vertex decode: {vertexAccepted} truncated prefixes accepted, {damagedGuards} overran, exact {vertexRestored}");

    var meshletVertices = new int[] { 0, 1, 2, 3 };
    var meshletTriangles = new byte[] { 0, 1, 2, 0, 2, 3 };
    var meshletStream = new byte[(int)MeshOptimizer.EncodeMeshletBound((ByteSize64)4, (ByteSize64)2)];
    var meshletStreamSize = 0;

    fixed (int* mv = meshletVertices)
    fixed (byte* mt = meshletTriangles)
    fixed (byte* b = meshletStream)
        meshletStreamSize = (int)MeshOptimizer.EncodeMeshlet(
            (Ptr<byte>)b, (ByteSize64)meshletStream.Length, (Ptr<int>)mv, meshletVertices.Length,
            (Ptr<byte>)mt, meshletTriangles.Length / 3);

    var meshletVertexPayload = 4 * 4;
    var meshletTrianglePayload = 2 * 4;
    var meshletVerticesLoad = new byte[DecodeGuard + meshletVertexPayload + DecodeGuard];
    var meshletTrianglesLoad = new byte[DecodeGuard + meshletTrianglePayload + DecodeGuard];
    var meshletAccepted = 0;
    var meshletFullCode = -1;

    for (var size = 0; size <= meshletStreamSize; size++)
    {
        var truncated = new byte[Math.Max(size, 1)];
        Array.Copy(meshletStream, truncated, size);

        Array.Fill(meshletVerticesLoad, GuardFill);
        Array.Fill(meshletTrianglesLoad, GuardFill);

        int code;
        fixed (byte* d = meshletVerticesLoad)
        fixed (byte* t = meshletTrianglesLoad)
        fixed (byte* s = truncated)
            code = MeshOptimizer.DecodeMeshlet(
                (Ptr)(d + DecodeGuard), 4, (ByteSize64)4,
                (Ptr)(t + DecodeGuard), 2, (ByteSize64)4,
                (Ptr<byte>)s, (ByteSize64)size);

        if (size == meshletStreamSize)
            meshletFullCode = code;
        else if (code >= 0)
            meshletAccepted++;

        if (!GuardIntact(meshletVerticesLoad, meshletVertexPayload)
            || !GuardIntact(meshletTrianglesLoad, meshletTrianglePayload))
            damagedGuards++;
    }

    Console.WriteLine($"meshlet decode: {meshletStreamSize} bytes, code {meshletFullCode}, {meshletAccepted} truncated prefixes accepted");

    if (meshletFullCode != 0 || meshletAccepted != 0 || damagedGuards != 0)
        throw new InvalidOperationException(
            $"meshlet decode: code {meshletFullCode}, {meshletAccepted} truncated prefixes accepted, {damagedGuards} overran");
}

Console.WriteLine("ALL CHECKS PASSED");
