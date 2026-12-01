# Mesh optimization

**Subsystem:** `meshoptimizer`
**Libraries:** `Brutal.MeshOptimizer` (`Brutal.MeshOptimizer`)
**Sample:** [`samples/Docs/DocsMeshOptimizer.cs`](../../samples/Docs/DocsMeshOptimizer.cs) pinned to `Ahwoo.Brutal.MeshOptimizer@2026.10.2`

**Package differences:** Pinned `Ahwoo.Brutal.MeshOptimizer@2026.10.2`: none found.

**Verification scope:** both (source and `Ahwoo.Brutal.MeshOptimizer@2026.10.2`). Behavior confirmed by running the sample is verified against the pinned package, not against this checkout.

## Purpose

`Brutal.MeshOptimizer` exposes the native meshoptimizer library to managed code. It reorders, simplifies, quantizes, compresses, and measures mesh data on the CPU. Every entry point is a static method on `MeshOptimizer` that takes caller-owned buffers as pointers plus explicit element and byte sizes. The managed surface holds no state between calls. **Verified** (`Brutal.MeshOptimizer/Generated/MeshOptimizer.cs`, `MeshOptimizer`, all 82 member signatures, no fields or instance members).

The 82 declarations are the complete entry point set of the shipped Windows binary. The sample reflects over `MeshOptimizer`, derives the expected name of each native function, reads the export directory of the `meshoptimizer.dll` copied from the package, and compares the two sets. Both hold 82 names and the sets are equal. **Verified** (`samples/Docs/DocsMeshOptimizer.cs`, `ReadExportedNames`, printed `entry points: 82 declared, 82 exported by meshoptimizer.dll`).

The functions cover five jobs:

| Job | Example entry points | Evidence |
| --- | --- | --- |
| Reorder indices and vertices for the GPU | `OptimizeVertexCache`, `OptimizeOverdraw`, `OptimizeVertexFetch` | **Verified** (`Brutal.MeshOptimizer/Generated/MeshOptimizer.cs`, `OptimizeVertexCache`, `OptimizeOverdraw`, `OptimizeVertexFetch`) |
| Reduce triangle count | `Simplify`, `SimplifyWithAttributes`, `SimplifySloppy`, `SimplifyPoints` | **Verified** (`Brutal.MeshOptimizer/Generated/MeshOptimizer.cs`, `Simplify`, `SimplifyWithAttributes`, `SimplifySloppy`, `SimplifyPoints`) |
| Split a mesh into meshlets and cluster data | `BuildMeshlets`, `ComputeClusterBounds`, `PartitionClusters` | **Verified** (`Brutal.MeshOptimizer/Generated/MeshOptimizer.cs`, `BuildMeshlets`, `ComputeClusterBounds`, `PartitionClusters`) |
| Compress and decompress index, vertex, and meshlet data | `EncodeIndexBuffer`, `EncodeVertexBuffer`, `EncodeMeshlet`, `DecodeIndexBuffer` | **Verified** (`Brutal.MeshOptimizer/Generated/MeshOptimizer.cs`, `EncodeIndexBuffer`, `EncodeVertexBuffer`, `EncodeMeshlet`, `DecodeIndexBuffer`) |
| Measure the result | `AnalyzeVertexCache`, `AnalyzeOverdraw`, `AnalyzeCoverage` | **Verified** (`Brutal.MeshOptimizer/Generated/MeshOptimizer.cs`, `AnalyzeVertexCache`, `AnalyzeOverdraw`, `AnalyzeCoverage`) |

The native implementation is shipped as a per-runtime binary. `Brutal.MeshOptimizer/LICENSES/BRUTAL-MESHOPTIMIZER-THIRD-PARTY-NOTICES.txt` names meshoptimizer 1.1, built from upstream `v1.1.1-36-gc8359675`, shipped as `meshoptimizer.dll`, `libmeshoptimizer.so`, and `libmeshoptimizer.dylib`. **Unverified** (`Brutal.MeshOptimizer/LICENSES/BRUTAL-MESHOPTIMIZER-THIRD-PARTY-NOTICES.txt`, "Version" and "Shipped as" rows).

The sample builds a 4x4 grid, scrambles its triangle order, reorders and simplifies it, merges a duplicate vertex through one stream and through two streams, measures a bounding sphere and a normal cone, decodes the 8-bit cone fields, checks fetch, overdraw, and coverage statistics, builds meshlets, checks quantization, compares struct sizes and the field values native code writes into all seven structs, sweeps every truncated prefix of the index, sequence, vertex, and meshlet streams and every single-byte corruption of the index stream through the decoders, and compares the declared entry points with the native exports. It printed `ALL CHECKS PASSED` on run. **Verified** (`samples/Docs/DocsMeshOptimizer.cs`, `dotnet run samples/Docs/DocsMeshOptimizer.cs`). Behavior confirmed by that run is verified against package `2026.10.2`, not against this checkout.

## Key types

| Type | Namespace | Role | Evidence |
| --- | --- | --- | --- |
| `MeshOptimizer` | `Brutal.MeshOptimizer` | Static entry class. Declares 82 public static partial methods and no public fields, properties, or constructors. | **Verified** (`Brutal.MeshOptimizer/Generated/MeshOptimizer.cs`, `MeshOptimizer`) |
| `MeshOptEncodeExpMode` | `Brutal.MeshOptimizer` | Exponent sharing mode for `EncodeFilterExp`. Four members. | **Verified** (`Brutal.MeshOptimizer/Generated/Enums.cs`, `MeshOptEncodeExpMode`) |
| `MeshOptBounds` | `Brutal.MeshOptimizer` | Bounding sphere and normal cone returned by the three `Compute*Bounds` methods. 48 bytes. | **Verified** (`Brutal.MeshOptimizer/Generated/Structs/MeshOptBounds.cs`, `MeshOptBounds`, `samples/Docs/DocsMeshOptimizer.cs` prints `MeshOptBounds=48`) |
| `MeshOptVertexCacheStatistics` | `Brutal.MeshOptimizer` | Result of `AnalyzeVertexCache`: transformed vertices, warps, ACMR, ATVR. 16 bytes. | **Verified** (`Brutal.MeshOptimizer/Generated/Structs/MeshOptVertexCacheStatistics.cs`, `MeshOptVertexCacheStatistics`, `samples/Docs/DocsMeshOptimizer.cs` reads `Acmr`, `Atvr`, `VerticesTransformed`) |
| `MeshOptVertexFetchStatistics` | `Brutal.MeshOptimizer` | Result of `AnalyzeVertexFetch`: bytes fetched and overfetch ratio. 8 bytes. | **Verified** (`Brutal.MeshOptimizer/Generated/Structs/MeshOptVertexFetchStatistics.cs`, `MeshOptVertexFetchStatistics`) |
| `MeshOptOverdrawStatistics` | `Brutal.MeshOptimizer` | Result of `AnalyzeOverdraw`: covered pixels, shaded pixels, ratio. 12 bytes. | **Verified** (`Brutal.MeshOptimizer/Generated/Structs/MeshOptOverdrawStatistics.cs`, `MeshOptOverdrawStatistics`) |
| `MeshOptCoverageStatistics` | `Brutal.MeshOptimizer` | Result of `AnalyzeCoverage`: per-axis coverage and viewport extent. 16 bytes. | **Verified** (`Brutal.MeshOptimizer/Generated/Structs/MeshOptCoverageStatistics.cs`, `MeshOptCoverageStatistics`) |
| `MeshOptMeshlet` | `Brutal.MeshOptimizer` | One meshlet header: vertex and triangle offsets and counts. 16 bytes. | **Verified** (`Brutal.MeshOptimizer/Generated/Structs/MeshOptMeshlet.cs`, `MeshOptMeshlet`, `samples/Docs/DocsMeshOptimizer.cs` prints `MeshOptMeshlet=16`) |
| `MeshOptStream` | `Brutal.MeshOptimizer` | Descriptor for one vertex stream: data pointer, size, stride. 24 bytes. | **Verified** (`Brutal.MeshOptimizer/Generated/Structs/MeshOptStream.cs`, `MeshOptStream`, `samples/Docs/DocsMeshOptimizer.cs` prints `MeshOptStream=24`) |

## Lifecycle

1. Provide buffers. Every function takes `Ptr`, `Ptr<T>`, or `ByteSize` and `ByteSize64` lengths and strides. The caller owns both the input and the destination storage. **Verified** (`Brutal.MeshOptimizer/Generated/MeshOptimizer.cs`, all member signatures, for example `OptimizeVertexCache`, `Simplify`).
2. Call a function. There is no init, handle, context, or disposal step in the managed surface. Each method is an extern-style declaration bound to `meshoptimizer`. **Verified** (`Brutal.MeshOptimizer/Generated/MeshOptimizer.cs`, `[LibraryImport("meshoptimizer", ...)]` on every method, no instance members).
3. Read the result. Reordering methods write into `destination` and return `void`. Simplification, encoding, and building methods return the element or byte count they produced. **Verified** (`Brutal.MeshOptimizer/Generated/MeshOptimizer.cs`, `OptimizeVertexCache` returns `void`, `Simplify` and `BuildMeshlets` return `ByteSize64`).
4. Optionally measure. The `Analyze*` methods return a statistics struct by value. **Verified** (`Brutal.MeshOptimizer/Generated/MeshOptimizer.cs`, `AnalyzeVertexCache`, `AnalyzeVertexFetch`, `AnalyzeOverdraw`, `AnalyzeCoverage`).
5. Optionally install allocators. `SetAllocator` replaces the native allocator for all later temporary allocations. It returns nothing and has no reset overload. **Verified** (`Brutal.MeshOptimizer/Generated/MeshOptimizer.cs`, `SetAllocator`).

The sample follows the sequence end to end: analyze, reorder, analyze, simplify, remap, measure, quantize. **Verified** (`samples/Docs/DocsMeshOptimizer.cs`, run output `ACMR: 1.5000 -> 0.7812`, `simplify: 32 -> 15 triangles`, `remap: 3 unique vertices`).

## Interactions

| Direction | Detail | Source |
| --- | --- | --- |
| Uses `Brutal.Core` | Pointer parameters are `Brutal.Pointers.Ptr` and `Ptr<T>`. Lengths and strides use `Brutal.ByteSize` and `Brutal.ByteSize64`. | **Verified** (`Brutal.MeshOptimizer/Generated/MeshOptimizer.cs`, `AnalyzeVertexFetch` takes `ByteSize64 vertexSize`, `Simplify` takes `Ptr<int>`, `Brutal.Core/Pointers/PtrOfT.cs`, `Ptr<T>`, `Brutal.Core/Types/ByteSize.cs`, `ByteSize64`) |
| Uses `Brutal.Numerics` | `MeshOptBounds` stores `float3` and `byte3` fields. | **Verified** (`Brutal.MeshOptimizer/Generated/Structs/MeshOptBounds.cs`, `MeshOptBounds.Center`, `MeshOptBounds.ConeAxisS8`) |
| Calls the native `meshoptimizer` library | Every method is declared `[LibraryImport("meshoptimizer", EntryPoint = "meshopt_...")]`. | **Verified** (`Brutal.MeshOptimizer/Generated/MeshOptimizer.cs`, attributes on all 82 methods) |
| Used by `Brutal.Render.Mesh` | No reference to `Brutal.MeshOptimizer` was found in that library. | **Verified** (grep of `Brutal.Render.Mesh/**` for `MeshOptimizer`) |

The [core](core.md), [interop](interop.md), and [numerics](numerics.md) pages document those dependencies. `Brutal.MeshOptimizer/GlobalUsings.cs` declares `global using System.Runtime.InteropServices;` and no `Brutal.*` alias. **Verified** (`Brutal.MeshOptimizer/GlobalUsings.cs`).

## Related pages

- [numerics](../concepts/numerics.md)
- [core](../concepts/core.md)
- [`docs/api/meshoptimizer.md`](../api/meshoptimizer.md) documents the generated entry class, the statistics structs, and the enum.

## Constraints and gotchas

- No method checks a pointer, a length, or a buffer capacity. Each doc comment states the destination size the caller must provide. The sample sizes its destination buffers by hand. **Verified** (`Brutal.MeshOptimizer/Generated/MeshOptimizer.cs`, `OptimizeVertexCache` remark, `Simplify` remark, `samples/Docs/DocsMeshOptimizer.cs`).
- `OptimizeVertexCache` accepts the same pointer for `destination` and `indices`. The sample passes `p, p` and the reorder took effect. **Verified** (`samples/Docs/DocsMeshOptimizer.cs`, run printed `ACMR: 1.5000 -> 0.7812`).
- `Simplify` can stop before the target count when topology or the error limit blocks it. The sample asked for 16 triangles and got 15. **Verified** (`Brutal.MeshOptimizer/Generated/MeshOptimizer.cs`, `Simplify` summary, `samples/Docs/DocsMeshOptimizer.cs` prints `simplify: 32 -> 15 triangles`).
- `Simplify` needs room for `indexCount` elements in `destination`, not `targetIndexCount`. **Verified** (`Brutal.MeshOptimizer/Generated/MeshOptimizer.cs`, `Simplify` remark).
- The `options` parameter of the simplifiers is a raw `int` bitmask. The bindings expose no named constants for it, and 0 is documented as the safe default. **Verified** (`Brutal.MeshOptimizer/Generated/MeshOptimizer.cs`, `Simplify` remark, no `public const` in `Brutal.MeshOptimizer/`).
- `EncodeIndexVersion` and `EncodeVertexVersion` set process-wide encoder format versions and return nothing. Both default to 1. **Verified** (`Brutal.MeshOptimizer/Generated/MeshOptimizer.cs`, `EncodeIndexVersion`, `EncodeVertexVersion`).
- Decoders return 0 on success and a non-zero error code on failure. They do not throw. The truncation and corruption sweeps in the sample reach both outcomes and never observe an exception. **Verified** (`Brutal.MeshOptimizer/Generated/MeshOptimizer.cs`, `DecodeIndexBuffer`, `DecodeIndexSequence`, `DecodeVertexBuffer`, `samples/Docs/DocsMeshOptimizer.cs`).
- Truncated and corrupted streams are safe and are reported by return code. The sample encodes the grid index buffer to 67 bytes and feeds every one of its 67 prefixes and all 67 single-byte corruptions to `DecodeIndexBuffer`, then rejects every truncated prefix of the 101-byte sequence, 77-byte vertex, and 16-byte meshlet streams. Every prefix returned a non-zero (negative) code, no call returned a positive code, and canary bytes on both sides of every destination were unchanged. **Verified** (`samples/Docs/DocsMeshOptimizer.cs`, printed `decode truncations: 67 prefixes, 0 accepted, 0 overran`, `decode corruptions: 67 cases, 47 decoded, 19 with out-of-range indices`, `sequence decode: 101 bytes, 0 truncated prefixes accepted, exact yes`, `vertex decode: 77 bytes, 0 truncated prefixes accepted, exact yes`, `meshlet decode: 16 bytes, code 0, 0 truncated prefixes accepted`).
- A decode never validates indices against a vertex count. The sample encodes a stream for a million-vertex mesh, decodes it into a destination sized for the 25-vertex grid, and gets 96 indices above 25 with code 0. Of the 47 corruptions the decoder accepted, 19 also carry out-of-range indices. **Verified** (same run, printed `decode range: code 0, 96 of 96 indices above the vertex count, first 1000000`).
- `DecodeIndexBuffer` preserves the triangle set but not the corner order inside a triangle: 24 of the 32 grid triangles came back rotated, while `DecodeIndexSequence` restored its 96 indices unchanged. Compare decoded triangle-list output by triangle, not element by element. **Verified** (same run, printed `decode: 67 bytes, 32 triangles restored, 24 with rotated corners, code 0`, `sequence decode: 101 bytes, 0 truncated prefixes accepted, exact yes`).
- Reads past `bufferSize` are not observable from managed code, so the sample cannot show that the decoder stops reading exactly at the end of the encoded buffer; it shows only that no tested prefix faults and no destination is overrun. **Unverified** (reason: the embedded bytes are still mapped memory, so proving the read bound needs a guard-page harness the sample does not install).
- `SetAllocator` is global native state. Callbacks must match `delegate* unmanaged[Cdecl]<ByteSize64, Ptr>` and `delegate* unmanaged[Cdecl]<Ptr, void>`. **Verified** (`Brutal.MeshOptimizer/Generated/MeshOptimizer.cs`, `SetAllocator`).
- `MeshOptBounds` and `MeshOptStream` use explicit field offsets. The sample confirms 48 and 24 bytes. **Verified** (`Brutal.MeshOptimizer/Generated/Structs/MeshOptBounds.cs`, `Brutal.MeshOptimizer/Generated/Structs/MeshOptStream.cs`, `samples/Docs/DocsMeshOptimizer.cs` prints `MeshOptBounds=48`, `MeshOptStream=24`).
- The explicit field offsets of the seven structs match the native layout. The sample reads back values native code wrote into every field of `MeshOptBounds`, `MeshOptVertexCacheStatistics`, `MeshOptVertexFetchStatistics`, `MeshOptOverdrawStatistics`, `MeshOptCoverageStatistics`, `MeshOptMeshlet`, and `MeshOptStream`, and each matches the documented meaning. **Verified** (`samples/Docs/DocsMeshOptimizer.cs`, printed `bounds: center <0.5000, 0.5000, 0.0000>, axis <0.0000, 0.0000, 1.0000>`, `fetch: 320 bytes, overfetch 1.066667`, `overdraw: 32640 covered, 65280 shaded, ratio 2.0000`, `coverage: <0.0000, 0.0000, 0.4980>, extent 1.0000`, `meshlets: 1 for 32 triangles`).
- Vertex positions passed to the cluster and simplification functions must be a `float3` in the first 12 bytes of each vertex. The sample uses a 12-byte stride for exactly this reason. **Verified** (`Brutal.MeshOptimizer/Generated/MeshOptimizer.cs`, `ComputeClusterBounds` remark, `samples/Docs/DocsMeshOptimizer.cs`).
- Statistics from `Analyze*` are model estimates. The doc comments say the results may not match actual GPU performance. **Unverified** (`Brutal.MeshOptimizer/Generated/MeshOptimizer.cs`, `AnalyzeVertexCache` summary).
- No member synchronizes. The library keeps no managed state, but `SetAllocator`, `EncodeIndexVersion`, and `EncodeVertexVersion` mutate native globals. **Verified** (`Brutal.MeshOptimizer/Generated/MeshOptimizer.cs`, `SetAllocator`, `EncodeIndexVersion`, `EncodeVertexVersion`).

## Minimal example

```csharp
fixed (int* p = indices)
fixed (float* v = positions)
{
    var before = MeshOptimizer.AnalyzeVertexCache(p, indices.Length, VertexCount, 16, 0, 0);
    MeshOptimizer.OptimizeVertexCache(p, p, indices.Length, VertexCount);
    var after = MeshOptimizer.AnalyzeVertexCache(p, indices.Length, VertexCount, 16, 0, 0);

    Console.WriteLine($"ACMR: {before.Acmr:F4} -> {after.Acmr:F4}");

    if (!(after.Acmr <= before.Acmr))
        throw new InvalidOperationException("OptimizeVertexCache increased vertex work");
}
```

The full sample adds simplification, a vertex remap over a duplicate vertex, cluster bounds, quantization, struct-size checks, statistics field checks, meshlet checks, and the entry point comparison: [`samples/Docs/DocsMeshOptimizer.cs`](../../samples/Docs/DocsMeshOptimizer.cs). It built and ran with `dotnet build samples/Docs/DocsMeshOptimizer.cs` and `dotnet run samples/Docs/DocsMeshOptimizer.cs`. **Verified** (exit code 0, against package `2026.10.2`).

## Inferences

None.
