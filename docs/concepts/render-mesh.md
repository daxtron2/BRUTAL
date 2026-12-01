# Render meshes

**Subsystem:** `render-mesh`
**Libraries:** `Brutal.Render.Mesh` (`Brutal.Render.Mesh`)
**Sample:** [`samples/Docs/DocsRenderMesh.cs`](../../samples/Docs/DocsRenderMesh.cs) pinned to `Ahwoo.Brutal.Render.Mesh@2026.10.2`

**Verification scope:** both (source and `Ahwoo.Brutal.Render.Mesh@2026.10.2`)
**Package differences:** Pinned `Ahwoo.Brutal.Render.Mesh@2026.10.2`: None found.

## Purpose

`Brutal.Render.Mesh` produces triangle mesh data and holds it in unmanaged buffers. The library has two halves. `ProcGenMeshLibrary` writes primitive shapes and mesh edits into `NativeStrideList` buffers. `Mesh<TKey>` maps attribute channels to those buffers and holds one optional index buffer. **Verified** (`Brutal.Render.Mesh/ProcGenMesh.Primitives.cs`, `ProcGenMeshLibrary`, `Brutal.Render.Mesh/Mesh.cs`, `Mesh<TKey>`).

The storage unit is `NativeStrideList` from `Brutal.Collections`. It wraps a `NativeList` byte buffer, adds one stride applied to every element, and counts count and capacity in elements. A vertex channel is one list whose stride equals the size of the attribute type, for example 12 bytes for `float3`. An index buffer is one list whose stride is 2 for `ushort` indices or 4 for `uint` indices. **Verified** (`Mesh.cs`, `Mesh<TKey>.VertexBufferMap`, `IIndexBufferStorage.IndexBuffer`, `Brutal.Collections/NativeList/NativeStrideList.cs`, `NativeStrideList.Stride`, `NativeStrideList.Count`, `samples/Docs/DocsRenderMesh.cs` prints `16-bit sphere: vertices=15 indices=48 Indices16Bit=True`).

`ProcGenMesh` is a readonly struct that groups four output lists: positions, indices, normals and UVs. Positions are required and the other three are nullable. The struct holds references only, so it never owns memory and has no disposal. **Verified** (`Brutal.Render.Mesh/ProcGenMesh.cs`, `ProcGenMesh`, `ProcGenMesh.OutPositions`, `ProcGenMesh.OutIndices`).

The library does not touch a graphics API. It contains no native imports and no graphics namespace reference, so the caller copies or maps the finished lists into a GPU buffer. **Verified** (the three source files in `Brutal.Render.Mesh/` contain no `LibraryImport` or `DllImport`, and their `using` directives name only `System.*`, `Brutal.Attributes`, `Brutal.Collections`, `Brutal.Memory`, `Brutal.Numerics` and `Brutal.Pointers.Extensions`).

The sample in `samples/Docs/DocsRenderMesh.cs` builds and runs against `Ahwoo.Brutal.Render.Mesh@2026.10.2`. **Verified** (`dotnet build samples/Docs/DocsRenderMesh.cs` and `dotnet run samples/Docs/DocsRenderMesh.cs`, exit 0, 137 assertions printed). Behavior confirmed by running the sample is verified against that package, not against this checkout. The checkout has no project files, so this page documents the source and uses the run to confirm it. **Verified** (repository root contains no `.sln`, `.csproj` or `Directory.*` files).

## Key types

| Type | Namespace | Role | Evidence |
| --- | --- | --- | --- |
| `ProcGenMesh` | `Brutal.Render.Mesh` | Readonly struct of four optional output lists and three count/stride properties. Owns nothing. | **Verified** (`ProcGenMesh.cs`, `ProcGenMesh`) |
| `ProcGenMeshLibrary` | `Brutal.Render.Mesh` | Static generators, index writers, tangent calculation, world-coordinate edits, and two mutable basis fields. | **Verified** (`ProcGenMesh.cs`, `ProcGenMeshLibrary`, `ProcGenMesh.Primitives.cs`, `ProcGenMeshLibrary`) |
| `IVertexBufferMap<TKey>` | `Brutal.Render.Mesh` | Contract for a keyed set of vertex channels with a `VertexCount`. | **Verified** (`Mesh.cs`, `IVertexBufferMap<TKey>`) |
| `IIndexBufferStorage` | `Brutal.Render.Mesh` | Contract for one optional index buffer with an `IndexCount`. | **Verified** (`Mesh.cs`, `IIndexBufferStorage`) |
| `IMeshStorage<TKey>` | `Brutal.Render.Mesh` | Combines the two contracts. | **Verified** (`Mesh.cs`, `IMeshStorage<TKey>`) |
| `Mesh<TKey>` | `Brutal.Render.Mesh` | Dictionary-backed implementation of `IMeshStorage<TKey>` and `IDisposable`. | **Verified** (`Mesh.cs`, `Mesh<TKey>`) |
| `MeshExtensions` | `Brutal.Render.Mesh` | Buffer helpers that work on the interfaces, not on `Mesh<TKey>`. | **Verified** (`Mesh.cs`, `MeshExtensions`) |
| `NativeStrideListExtensions` | `Brutal.Render.Mesh` | Append and stride-checked conversion helpers for `NativeStrideList`. | **Verified** (`Mesh.cs`, `NativeStrideListExtensions`) |

## Lifecycle

1. Allocate one `NativeStrideList` per channel with the stride of the attribute type, for example `new NativeStrideList(ByteSize.Of<float3>())` for positions. Capacity is optional and the list grows on write. **Verified** (`ProcGenMesh.cs`, `AllocateAtEnd` grows `Count`, `NativeStrideList.cs`, `NativeStrideList(ByteSize, ElementCount)`).
2. Wrap the lists in `ProcGenMesh`. The constructor order is positions, indices, normals, UVs. **Verified** (`ProcGenMesh.cs`, `ProcGenMesh(NativeStrideList, NativeStrideList?, NativeStrideList?, NativeStrideList?)`, `samples/Docs/DocsRenderMesh.cs` builds `new ProcGenMesh(spherePositions, sphereIndices, sphereNormals, sphereUVs)`).
3. Call a generator. Every generator appends at the end of the lists, so several calls accumulate into one mesh. `GenerateCube` is six `GeneratePlane` calls on the same output and produces 36 vertices at resolution 1. **Verified** (`ProcGenMesh.Primitives.cs`, `GenerateCube`, `samples/Docs/DocsRenderMesh.cs` prints `cube: soup=36 vertices, indexed=54 vertices / 144 indices`).
4. Choose the topology before generating. With a null `OutIndices` the grid-based generators write a triangle soup of `resolutionX * resolutionY * 6` vertices. With an index buffer they write shared vertices, `(resolutionX + 1) * (resolutionY + 1)` of them, plus `resolutionX * resolutionY * 6` indices. **Verified** (`ProcGenMesh.Primitives.cs`, `GenerateGridTopology`, `samples/Docs/DocsRenderMesh.cs` prints `grid 2x3 indexed: vertices=12 indices=36` and `grid 2x3 soup: vertices=36`).
5. Edit the mesh if needed. `OffsetWorldCoords`, `ScaleWorldCoords` and `TransformWorldCoords` rewrite positions in place. `SwizzleWorldCoords` reorders the X, Y and Z components of positions and normals for a different coordinate system. **Verified** (`ProcGenMesh.cs`, `OffsetWorldCoords`, `ScaleWorldCoords`, `TransformWorldCoords`, `SwizzleWorldCoords`, `samples/Docs/DocsRenderMesh.cs` prints `plane after ops: position0=<2, 10, 8> normal0=<0, 2, 0>`).
6. Calculate tangents when the material needs them. `CalculateTangents` appends `float4` tangents with the handedness sign in W. **Verified** (`ProcGenMesh.cs`, `CalculateTangents(in ProcGenMesh, NativeStrideList)`, `samples/Docs/DocsRenderMesh.cs` prints `tangents: plane=9 normalOnly=9`).
7. Hand the lists to `Mesh<TKey>` with `SetVertexList` and `SetIndexBuffer`, or upload them directly. `Mesh<TKey>` takes ownership of every list it holds. **Verified** (`Mesh.cs`, `Mesh<TKey>.SetVertexList`, `Mesh<TKey>.SetIndexBuffer`, `samples/Docs/DocsRenderMesh.cs` asserts `Mesh.Dispose releases the vertex buffers it was given`).
8. Dispose. `NativeStrideList.Dispose` frees one buffer. `Mesh<TKey>.Dispose` calls `Release`, which disposes the index buffer and every vertex buffer and then clears the map. **Verified** (`Mesh.cs`, `Mesh<TKey>.Release`, `Mesh<TKey>.Dispose`, `samples/Docs/DocsRenderMesh.cs` asserts `Release drops every channel` and `Mesh.Dispose is safe to call twice`).

`Mesh<TKey>.VertexCount` is a stored property. Generators never set it and no member derives it from the buffer lengths, so the caller keeps it in sync. **Verified** (`Mesh.cs`, `Mesh<TKey>.VertexCount`, `samples/Docs/DocsRenderMesh.cs` asserts `Mesh.VertexCount is stored, not derived from the buffers`).

## Interactions

| Direction | Detail | Source |
| --- | --- | --- |
| Uses `collections` | Vertex and index data live in `NativeStrideList`. The extensions also take and return `NativeStrideSpan`, and `AllocateAtEnd` has an `INativeList<T>` overload. See [collections](collections.md). | **Verified** (`Mesh.cs`, `MeshExtensions`, `ProcGenMesh.cs`, `AllocateAtEnd`, `Brutal.Collections/NativeList/NativeStrideList.cs`, `NativeStrideList`, `Brutal.Collections/Span/NativeStrideSpan.cs`, `NativeStrideSpan`) |
| Uses `core` | `ByteSize` and `ElementCount` size every buffer, `Ptr` is the list storage, and `[Fixed]` marks the `Span<T>` parameters of the data helpers. See [core](core.md). | **Verified** (`Mesh.cs`, `using Brutal.Attributes;`, `EnsureVertexBuffer(…, ElementCount size, ByteSize stride)`, `SetVerticesFromData<TKey, T>(…, [Fixed] Span<T> data)`, `Brutal.Core/Types/ByteSize.cs`, `ByteSize`, `Brutal.Core/Types/ElementCount.cs`, `ElementCount`) |
| Uses `numerics` | Every generator takes `float3`, `float2` or `float4x4` from `Brutal.Numerics`, and `float3.Normalize` throws `DivideByZeroException` on a zero vector, which the tangent and normal paths reach. See [numerics](numerics.md). | **Verified** (`ProcGenMesh.Primitives.cs`, `GenerateSphere`, `CalculateTangents`, `Brutal.Numerics/Vector/float3/float3.math-metric.gen.cs`, `Normalize`, `samples/Docs/DocsRenderMesh.cs` asserts `degenerate sphere pole triangles make CalculateTangents throw`) |
| Uses `memory` | `Mesh.cs` and `ProcGenMesh.cs` import `Brutal.Memory` and reference no type from it. See [memory](memory.md). | **Verified** (`Mesh.cs`, `using Brutal.Memory;`, `ProcGenMesh.cs`, `using Brutal.Memory;`, and no `Mem` or `PtrOwner` reference in either file) |
| Used by a renderer | Nothing in this library uploads data. The caller reads each list through `ToSpan<T>` or the raw `Ptr` and copies it into a graphics buffer. | **Verified** (`Mesh.cs`, `NativeStrideListExtensions.ToSpan`, `NativeStrideList.Ptr`, absence of any graphics API reference) |

## Related pages

- [collections](collections.md) and [collections API](../api/collections.md)
- [core](core.md) and [core API](../api/core.md)
- [numerics](numerics.md) and [numerics API](../api/numerics.md)
- [memory](memory.md) and [memory API](../api/memory.md)
- [Brutal.Render.Mesh API](../api/render-mesh.md)

## Constraints and gotchas

- The `ProcGenMesh` constructor takes positions, then indices, then normals, then UVs. Channels of the same stride have the same type, so swapping two of them compiles and produces a mesh with mislabelled data. **Verified** (`ProcGenMesh.cs`, `ProcGenMesh` constructor, `samples/Docs/DocsRenderMesh.cs` passes `(positions, indices, normals, uvs)`).
- An index buffer changes the topology of the grid-based generators. With `null` they write a triangle soup of `resolutionX * resolutionY * 6` vertices and no index buffer. With a buffer they write `(resolutionX + 1) * (resolutionY + 1)` shared vertices plus indices. **Verified** (`ProcGenMesh.Primitives.cs`, `GenerateGridTopology`, `samples/Docs/DocsRenderMesh.cs` prints `grid 2x3 indexed: vertices=12 indices=36` and `grid 2x3 soup: vertices=36`).
- Index buffers must have a stride of 2 or 4 bytes. `AddOrderedIndices` and `AddGridIndices` throw `Exception` with `Unsupported index stride` for any other stride. **Verified** (`ProcGenMesh.cs`, `AddOrderedIndices`, `AddGridIndices`).
- `ToSpan<T>` throws `Exception` when the type size does not match the list stride. As a result `ToSpan<int>` fails on a 16-bit index buffer, and `CalculateTangents` on a `ProcGenMesh` needs 32-bit indices. **Verified** (`Mesh.cs`, `NativeStrideListExtensions.ToSpan`, `ProcGenMesh.cs`, `CalculateTangents(in ProcGenMesh, NativeStrideList)`, `samples/Docs/DocsRenderMesh.cs` asserts `ToSpan<int> rejects a 16-bit index buffer` and `CalculateTangents requires 32-bit indices`).
- `CalculateTangents` with UVs throws `DivideByZeroException` when the Gram-Schmidt tangent is a zero vector. Every vertex of a sphere pole row maps to the same position, so the triangles there contribute a zero tangent sum and `float3.Normalize` throws. **Verified** (`ProcGenMesh.cs`, `CalculateTangents(outTangents, positions, indices, normals, uvs)` calls `float3.Normalize`, `Brutal.Numerics/Vector/float3/float3.math-metric.gen.cs`, `Normalize` throws when the length is zero, `samples/Docs/DocsRenderMesh.cs` asserts `degenerate sphere pole triangles make CalculateTangents throw`).
- `GenerateTorus` writes `normalize(position - origin)`, the same expression `GenerateSphere` uses. The result points away from the torus centre, not away from the tube surface. **Verified** (`ProcGenMesh.Primitives.cs`, `GenerateTorus` normal loop, `samples/Docs/DocsRenderMesh.cs` asserts `torus normals point away from the mesh centre`).
- `GenerateCylinder` writes side normals scaled by the radius, so their length equals the radius rather than one. **Verified** (`ProcGenMesh.Primitives.cs`, `GenerateCylinder` normal branch, `samples/Docs/DocsRenderMesh.cs` asserts `cylinder side normals are scaled by the radius`).
- `GenerateCone` writes a unit ring normal for two vertices of each side triangle and their un-normalised average for the third. **Verified** (`ProcGenMesh.Primitives.cs`, `GenerateCone` normal loop, `samples/Docs/DocsRenderMesh.cs` asserts `cone triangle normals are the un-normalised ring average`).
- `ScaleWorldCoords` multiplies normals by the scale vector without normalising them, so a scale of 2 leaves normals of length 2. **Verified** (`ProcGenMesh.cs`, `ScaleWorldCoords`, `samples/Docs/DocsRenderMesh.cs` asserts `ScaleWorldCoords scales normals without normalising`).
- `TransformWorldCoords` moves positions with `float3.Transform` and normals with `float3.TransformNormal`, so translation leaves normals alone and there is no inverse-transpose correction. **Verified** (`ProcGenMesh.cs`, `TransformWorldCoords`, `samples/Docs/DocsRenderMesh.cs` asserts `TransformWorldCoords treats normals as directions`).
- `SwizzleVertices` reads and writes the same memory. Its `outList` parameter is only checked for length, so the swizzle always happens in `inList`. **Verified** (`ProcGenMesh.cs`, `SwizzleVertices`, which writes through the `inList` pointer, `samples/Docs/DocsRenderMesh.cs` asserts `SwizzleWorldCoords swizzles normals in place`).
- `GlobalRight` and `GlobalUp` are mutable static fields. The normal-based `GeneratePlane`, `GenerateCube`, `GenerateDisk`, `GenerateCone` and `GenerateCylinder` build their basis from them, and so does the normal-only `CalculateTangents`. **Verified** (`ProcGenMesh.Primitives.cs`, `GetRightUp`, `ProcGenMesh.cs`, `CalculateTangents(NativeStrideList, Span<float3>)`, both read `GlobalUp`).
- When the normal is parallel to `GlobalUp`, the basis switches to `GlobalRight`. If `GlobalRight` is also parallel to the normal, `up` becomes the zero vector and the shape collapses. With a normal buffer present, `GeneratePlane` then throws `DivideByZeroException` from `float3.Normalize(cross(up, right))`. **Verified** (`ProcGenMesh.Primitives.cs`, `GetRightUp`, `GeneratePlane`, `samples/Docs/DocsRenderMesh.cs` asserts `GlobalRight parallel to the plane normal collapses the up axis` and `the collapsed basis throws when a normal buffer is present`).
- `Mesh<TKey>.SetIndexBuffer`, `RemoveIndexBuffer` and `RemoveVertexList` dispose the buffer they drop. `SetVertexList` replaces the dictionary entry without disposing the old list, so the caller must dispose a replaced vertex buffer. **Verified** (`Mesh.cs`, the four members, `samples/Docs/DocsRenderMesh.cs` asserts `SetIndexBuffer releases the replaced index buffer` and `SetVertexList does not release the replaced vertex buffer`).
- `EnsureVertexBuffer` allocates a new list when the stride differs and does not dispose the old one. The destination mesh is still replaced, so the old list is unreachable but allocated. **Verified** (`Mesh.cs`, `EnsureVertexBuffer`, `samples/Docs/DocsRenderMesh.cs` asserts `EnsureVertexBuffer does not release the replaced buffer`).
- `GetVertexList` throws a plain `Exception` for a missing key while `TryGetVertexList` returns false and `GetVertexSpan<T>` returns an empty span. **Verified** (`Mesh.cs`, the three members, `samples/Docs/DocsRenderMesh.cs` asserts all three).
- `Clear` keeps the allocation and the channel keys and zeroes the counts. `Release` disposes every buffer and empties the map. `Dispose` calls `Release`. **Verified** (`Mesh.cs`, `Clear`, `Release`, `Dispose`, `samples/Docs/DocsRenderMesh.cs` asserts `Clear keeps the capacity` and `Release drops every channel`).
- `Mesh<TKey>` declares no finalizer, so `Dispose` and `Release` are the only paths that release its buffers. **Verified** (`Mesh.cs`, `Mesh<TKey>` has no destructor).
- `AddQuad` with an index buffer appends four vertices but writes 24 indices for a 2x2 grid of cells. Those indices address vertices 0 to 8 of the quad's vertex block, which do not exist. The doc comment describes a two-triangle quad. This is a known discrepancy. **Verified** (`ProcGenMesh.cs`, `AddQuad(NativeStrideList, NativeStrideList, …)` calls `AddGridIndices(indices, vCount, 2, 2)`, `samples/Docs/DocsRenderMesh.cs` prints `indexed quad: vertices=4 indices=24` and asserts the largest index is 8).
- `AddTriangle` with a `ProcGenMesh` writes zero UVs because it has no UV coordinates to derive. **Verified** (`ProcGenMesh.cs`, `AddTriangle(in ProcGenMesh, …)`, `samples/Docs/DocsRenderMesh.cs` asserts `AddTriangle writes zero uvs`).
- A `ProcGenMesh` value is readonly but its lists are not. `in` parameters and readonly fields do not protect the buffers. **Verified** (`ProcGenMesh.cs`, `readonly struct ProcGenMesh`, `NativeStrideList` is a class, `samples/Docs/DocsRenderMesh.cs` mutates lists held by a `ProcGenMesh` variable).

## Minimal example

The sphere section of the sample, with the assertions it prints:

```csharp
var spherePositions = new NativeStrideList(ByteSize.Of<float3>(), 64);
var sphereNormals = new NativeStrideList(ByteSize.Of<float3>(), 64);
var sphereUVs = new NativeStrideList(ByteSize.Of<float2>(), 64);
var sphereIndices = new NativeStrideList(ByteSize.Of<uint>(), 128);

var sphere = new ProcGenMesh(spherePositions, sphereIndices, sphereNormals, sphereUVs);
ProcGenMeshLibrary.GenerateSphere(sphere, sphereOrigin, SphereRadius, SphereResolutionU, SphereResolutionV);

Check(sphere.VertexCount == sphereVertexCount, "ProcGenMesh.VertexCount reads OutPositions");
Check(sphereVertexCount == (SphereResolutionU + 1) * (SphereResolutionV + 1), "sphere vertex count");
Check(sphereIndexCount == SphereResolutionU * SphereResolutionV * 6, "sphere index count");
Check(sphere.Indices32Bit && !sphere.Indices16Bit, "sphere indices are 32-bit");
```

Full sample: [`samples/Docs/DocsRenderMesh.cs`](../../samples/Docs/DocsRenderMesh.cs).

## Inferences

None.
