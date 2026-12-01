# Brutal.Render.Mesh API

**Namespace:** `Brutal.Render.Mesh`
**Library:** `Brutal.Render.Mesh`
**Package version:** `2026.10.2` (sample only)

**Verification scope:** both (source and `Ahwoo.Brutal.Render.Mesh@2026.10.2`)
**Package differences:** Pinned `Ahwoo.Brutal.Render.Mesh@2026.10.2`: None found.

The checkout has no project files, so this page documents the three source files in `Brutal.Render.Mesh/`. **Verified** (repository root contains no `.sln`, `.csproj` or `Directory.*` files). `samples/Docs/DocsRenderMesh.cs` pins `Ahwoo.Brutal.Render.Mesh@2026.10.2`. Results quoted from running it are verified against that package, not against this checkout. **Verified** (`dotnet run samples/Docs/DocsRenderMesh.cs`, exit 0, 137 assertions printed).

The comparison covered the type list and the member list of the pinned assembly. **Verified** (`python docs/tools/compare_types.py --package-id Ahwoo.Brutal.Render.Mesh --version 2026.10.2 --assembly Brutal.Render.Mesh --library Brutal.Render.Mesh` printed `checkout types: 8`, `package types: 8`, `missing from checkout index: 0`, `missing from package: 0`, and a reflection dump of every public field, property and method of the assembly matched the source declarations).

## Hand-written types

The library contains eight public types, all in `Brutal.Render.Mesh`. All eight are documented below. The library declares no enums, no delegates, and no generated bindings.

### Namespace `Brutal.Render.Mesh`

#### `IVertexBufferMap<TKey>`

```csharp
public interface IVertexBufferMap<TKey>
{
    public NativeStrideList GetVertexList(TKey key);
    public void SetVertexList(TKey key, NativeStrideList vertexList);
    public bool RemoveVertexList(TKey key);
    public bool ContainsKey(TKey key);
    public bool TryGetVertexList(TKey key, [MaybeNullWhen(false)] out NativeStrideList value);
    public IEnumerable<TKey> GetVertexKeys();
    int VertexCount { get; }
}
```

- **Parameters:** `key` identifies one vertex channel. `vertexList` is the buffer to store.
- **Behavior:** Contract for a keyed set of vertex channels. `VertexCount` is the official vertex count of the mesh and is not derived from the buffers. The interface imposes no ownership rule on its implementations.
- **Verified** (`Brutal.Render.Mesh/Mesh.cs`, `IVertexBufferMap<TKey>`)

#### `IIndexBufferStorage`

```csharp
public interface IIndexBufferStorage
{
    public NativeStrideList? IndexBuffer { get; }
    public void SetIndexBuffer(NativeStrideList indexList);
    public void RemoveIndexBuffer();
    int IndexCount { get; }
}
```

- **Behavior:** Contract for one optional index buffer. `IndexBuffer` is null when the mesh has no indices, and `IndexCount` reports zero in that case for `Mesh<TKey>`. The interface does not state that `SetIndexBuffer` disposes the previous buffer, and `Mesh<TKey>` does exactly that.
- **Verified** (`Brutal.Render.Mesh/Mesh.cs`, `IIndexBufferStorage`, `Mesh<TKey>.IndexCount`, `Mesh<TKey>.SetIndexBuffer`)

#### `IMeshStorage<TKey>`

```csharp
public interface IMeshStorage<TKey> : IVertexBufferMap<TKey>, IIndexBufferStorage { }
```

- **Behavior:** Combines the vertex map and the index buffer into one contract. It adds no member.
- **Verified** (`Brutal.Render.Mesh/Mesh.cs`, `IMeshStorage<TKey>`)

#### `Mesh<TKey>`

```csharp
public class Mesh<TKey> : IDisposable, IMeshStorage<TKey>
    where TKey : unmanaged
{
    public NativeStrideList? IndexBuffer { get; protected set; }
    public Dictionary<TKey, NativeStrideList> VertexBufferMap { get; protected set; } = new();
    public int VertexCount { get; set; }
    public int IndexCount => IndexBuffer?.Count ?? 0;

    public bool TryGetVertexList(TKey key, [MaybeNullWhen(false)] out NativeStrideList value);
    public bool ContainsKey(TKey key);
    public IEnumerable<TKey> GetVertexKeys();
    public void SetIndexBuffer(NativeStrideList indexList);
    public void RemoveIndexBuffer();
    public Span<T> GetVertexSpan<T>(TKey key) where T : unmanaged;
    public NativeStrideList GetVertexList(TKey key);
    public bool RemoveVertexList(TKey key);
    public void SetVertexList(TKey key, NativeStrideList vertexList);
    public void Clear();
    public void Release();
    public void Dispose();
}
```

- **Type parameters:** `TKey` is `unmanaged`, so an `int` or an enum type works as the channel key.
- **Properties:** `IndexBuffer` and `VertexBufferMap` have protected setters and are public to read. `VertexCount` is stored and freely settable. `IndexCount` reads the index buffer.
- **Behavior:**
  - `SetIndexBuffer` disposes the buffer it replaces, then stores the new one.
  - `RemoveIndexBuffer` disposes the buffer and sets the property to null.
  - `RemoveVertexList` disposes the buffer, removes the entry, and returns false when the key is absent.
  - `SetVertexList` replaces the dictionary entry and does not dispose the old buffer.
  - `GetVertexList` throws when the key is absent.
  - `GetVertexSpan<T>` returns `default` when the key is absent, and inside `ToSpan<T>` throws when `T` does not match the buffer stride.
  - `Clear` sets `VertexCount` to zero and clears every buffer without releasing them.
  - `Release` sets `VertexCount` to zero, disposes the index buffer, disposes every vertex buffer, and clears the map.
  - `Dispose` calls `Release`. A second call is a no-op because the map is already empty and `NativeStrideList.Dispose` tolerates a second call.
- **Threading or ordering:** No member takes a lock or uses an atomic operation. `GetVertexKeys` returns the live key collection of the backing dictionary. **Verified** (`Mesh.cs`, `Mesh<TKey>`, no synchronization, `GetVertexKeys` returns `VertexBufferMap.Keys`).
- **Exceptions:** `GetVertexList` throws `Exception` with the message `Vertex list for key {key} not found`. `GetVertexSpan<T>` throws `Exception` when the type size differs from the stored stride.
- **Verified** (`Brutal.Render.Mesh/Mesh.cs`, `Mesh<TKey>`, `samples/Docs/DocsRenderMesh.cs` asserts each behavior listed above)

#### `MeshExtensions`

```csharp
public static partial class MeshExtensions
{
    public static NativeStrideList EnsureVertexBuffer<TKey>(this IVertexBufferMap<TKey> mesh, TKey key, ElementCount size, ByteSize stride);
    public static NativeStrideList EnsureIndexBuffer(this IIndexBufferStorage mesh, ElementCount size, ByteSize stride);
    public static void SetIndicesFromData(this IIndexBufferStorage mesh, NativeStrideSpan data);
    public static void SetIndicesFromData<T>(this IIndexBufferStorage mesh, [Fixed] Span<T> data) where T : unmanaged;
    public static void SetVerticesFromData<TKey>(this IVertexBufferMap<TKey> mesh, TKey key, NativeStrideSpan data);
    public static void SetVerticesFromData<TKey, T>(this IVertexBufferMap<TKey> mesh, TKey key, [Fixed] Span<T> data) where T : unmanaged;
    public static void AddVerticesFromData<TKey>(this IVertexBufferMap<TKey> mesh, TKey key, NativeStrideSpan data);
    public static void AddVerticesFromData<TKey, T>(this IVertexBufferMap<TKey> mesh, TKey key, [Fixed] Span<T> data) where T : unmanaged;
    public static void AddIndicesFromData(this IIndexBufferStorage mesh, NativeStrideSpan data);
    public static void AddIndicesFromData<T>(this IIndexBufferStorage mesh, [Fixed] Span<T> data) where T : unmanaged;
    public static bool TryGetVertexSpan<TKey, T>(this IVertexBufferMap<TKey> mesh, TKey key, out Span<T> data) where T : unmanaged;
    public static bool TryGetIndexSpan<T>(this IIndexBufferStorage mesh, out Span<T> data) where T : unmanaged;
}
```

- **Behavior:**
  - `EnsureVertexBuffer` reuses the channel buffer when the stride matches, otherwise allocates a new one with the previous capacity. It then sets `Count` to `size` and returns the buffer. The replaced buffer is not disposed.
  - `EnsureIndexBuffer` reuses the index buffer when the stride matches, otherwise calls `SetIndexBuffer` with a new buffer of the previous capacity, which disposes the old buffer on `Mesh<TKey>`. It then sets `Count` to `size`.
  - `SetVerticesFromData` and `SetIndicesFromData` copy the data into a new `NativeStrideList` and store it. The vertex form goes through `SetVertexList` and leaves a replaced buffer undisposed. The index form goes through `SetIndexBuffer` and disposes a replaced buffer on `Mesh<TKey>`.
  - `AddVerticesFromData` and `AddIndicesFromData` append when the buffer exists and create it otherwise.
  - `TryGetVertexSpan` and `TryGetIndexSpan` return false with an empty span when the buffer is absent, and throw `Exception` from `ToSpan<T>` when `T` does not match the stride.
- **Exceptions:** The span overloads carry `[Fixed]`, so the Brutal analyzer `BRUTALCORE0009` rejects a `Span<T>` argument that does not come from a fixed source. The sample passes a `NativeStrideSpan` built from a `fixed` statement instead.
- **Verified** (`Brutal.Render.Mesh/Mesh.cs`, `MeshExtensions`, `samples/Docs/DocsRenderMesh.cs` asserts the reuse, replace, append and span behaviors, and the build reports `BRUTALCORE0009` for an array-backed `Span<T>`)

#### `NativeStrideListExtensions`

```csharp
public static class NativeStrideListExtensions
{
    public static void AddData(this NativeStrideList list, NativeStrideSpan data);
    public static Span<T> ToSpan<T>(this NativeStrideList list) where T : unmanaged;
    public static void ValidateSameStrides(ByteSize first, ByteSize second);
}
```

- **Behavior:**
  - `AddData` validates that both strides are equal and appends the bytes.
  - `ToSpan<T>` throws when the buffer stride differs from the size of `T`, then returns the buffer as a span.
  - `ValidateSameStrides` throws `ArgumentException` with the message `Strides not equal`.
- **Exceptions:** `AddData` and `ToSpan<T>` throw `Exception`. `ToSpan<T>` reports `Invalid conversion: buffer stored with stride {stride} but converting to type with stride {size}`.
- **Note:** The declaration comment describes the class as functions added while updating `Brutal.Core` to 0.2.2 and its dependent packages. **Unverified** (`Brutal.Render.Mesh/Mesh.cs`, `NativeStrideListExtensions` doc comment).
- **Verified** (`Brutal.Render.Mesh/Mesh.cs`, `NativeStrideListExtensions`, `samples/Docs/DocsRenderMesh.cs` asserts `ToSpan<int> rejects a 16-bit index buffer`)

#### `ProcGenMesh`

```csharp
public readonly struct ProcGenMesh
{
    public readonly NativeStrideList OutPositions;
    public readonly NativeStrideList? OutNormals;
    public readonly NativeStrideList? OutUVs;
    public readonly NativeStrideList? OutIndices;

    public ProcGenMesh(
        NativeStrideList outPositions,
        NativeStrideList? outIndices = null,
        NativeStrideList? outNormals = null,
        NativeStrideList? outUVs = null
    );

    public int VertexCount => OutPositions.Count;
    public int IndexCount => OutIndices?.Count ?? 0;
    public bool Indices16Bit => OutIndices?.Stride == ByteSize.Of<ushort>();
    public bool Indices32Bit => OutIndices?.Stride == ByteSize.Of<uint>();
}
```

- **Parameters:** The constructor order is positions, indices, normals, UVs. Only positions are required.
- **Behavior:**
  - The struct holds references to the lists. It owns no memory and has no `Dispose`. The caller disposes each list.
  - `VertexCount` reads `OutPositions.Count`, `IndexCount` reads `OutIndices.Count` or zero.
  - `Indices16Bit` and `Indices32Bit` compare the index stride with 2 and 4 bytes, so both are false when there is no index buffer or when the stride is another size.
- **Verified** (`Brutal.Render.Mesh/ProcGenMesh.cs`, `ProcGenMesh`, `samples/Docs/DocsRenderMesh.cs` asserts the counts and the index-width flags)

#### `ProcGenMeshLibrary`

Declared as `public static partial class ProcGenMeshLibrary` across `ProcGenMesh.cs` and `ProcGenMesh.Primitives.cs`.

**Basis fields**

```csharp
public static float3 GlobalRight = float3.UnitX;
public static float3 GlobalUp = float3.UnitY;
```

- **Behavior:** Mutable process-wide basis. The private `GetRightUp(normal, out right, out up)` computes `right = cross(normal, GlobalUp)` and `up = cross(right, normal)`. When `|dot(normal, GlobalUp)|` exceeds `0.9999`, it uses `GlobalRight * sign(dot)` as `right`. The normal-only `CalculateTangents` overload also reads `GlobalUp`.
- **Verified** (`ProcGenMesh.Primitives.cs`, `GetRightUp`, `ProcGenMesh.cs`, `CalculateTangents(NativeStrideList, Span<float3>)`, `samples/Docs/DocsRenderMesh.cs` asserts `GlobalRight parallel to the plane normal collapses the up axis`)

**Buffer and index writers**

```csharp
public static unsafe T* AllocateAtEnd<T>(INativeList<T> list, int count) where T : unmanaged;
public static unsafe T* AllocateAtEnd<T>(NativeStrideList list, int count) where T : unmanaged;
public static unsafe void SwizzleVertices<T>(Span<T> inList, Span<T> outList, Span<int> offsets) where T : unmanaged;
public static unsafe void AddOrderedIndices(NativeStrideList? indices, int start, int count);
public static unsafe void AddGridIndices(NativeStrideList indices, int start, int resolutionX, int resolutionY, bool flip = false);
```

- **`AllocateAtEnd`:** grows `Count` by `count` and returns a pointer to the first new element. The pointer is valid until the buffer is modified again. Throws `Exception` with `Stride mismatch` when the list stride differs from the size of `T`.
- **`SwizzleVertices`:** copies components according to `offsets`, for example `[0, 2, 1]` for XZY. It reads and writes `inList`, and only compares the length of `outList`. Throws `Exception` with `Length mismatch` when the spans differ in length.
- **`AddOrderedIndices`:** writes `start` to `start + count - 1`. A null buffer is a no-op. Supports a 2-byte and a 4-byte stride. Throws `Exception` with `Unsupported index stride` otherwise.
- **`AddGridIndices`:** writes `resolutionX * resolutionY * 6` indices that address a vertex grid one wider and one taller than the cell counts. `flip` reverses the winding. Supports a 2-byte and a 4-byte stride.
- **Verified** (`ProcGenMesh.cs`, the five members, `samples/Docs/DocsRenderMesh.cs` asserts the index values, the flip winding, the null no-op and the stride-mismatch throw)

**Mesh builders**

```csharp
public static unsafe void AddTriangle<T>(NativeStrideList positions, T p0, T p1, T p2) where T : unmanaged;
public static unsafe void AddQuad<T>(NativeStrideList positions, T p0, T p1, T p2, T p3) where T : unmanaged;
public static unsafe void AddQuad<T>(NativeStrideList positions, NativeStrideList indices, T p0, T p1, T p2, T p3) where T : unmanaged;
public static void AddTriangle(in ProcGenMesh output, float3 p0, float3 p1, float3 p2);
public static void AddQuad(in ProcGenMesh output, float3 p0, float3 p1, float3 p2, float3 p3);
public static unsafe void CalculateTangents(NativeStrideList outTangents, Span<float3> positions, Span<int> indices, Span<float3> normals, Span<float2> uvs);
public static unsafe void CalculateTangents(NativeStrideList outTangents, Span<float3> normals);
public static void CalculateTangents(in ProcGenMesh mesh, NativeStrideList outTangents);
```

- **`AddTriangle`** appends three positions. With a `ProcGenMesh` it also appends three zero UVs, three copies of the face normal, and three ordered indices when an index buffer exists.
- **`AddQuad`** appends two triangles as six positions when no index buffer is used, with six UVs and six face normals. With an index buffer it appends four positions, four UVs and 24 indices produced by `AddGridIndices(indices, vertexCount, 2, 2)`. Those indices address vertices 0 to 8 of the new block while only four vertices exist. This is a known discrepancy against the doc comment, which describes a two-triangle quad.
- **`CalculateTangents`** appends one `float4` per vertex, with the handedness sign in W.
  - The five-argument form needs 32-bit indices, normals and UVs. It throws `Exception` when the index buffer stride is not 4, and `DivideByZeroException` when the Gram-Schmidt tangent is a zero vector, which the duplicated pole row of a sphere produces.
  - The two-argument form derives the tangent from `GlobalUp`. It writes `(1, 0, 0, 1)` when `normal.Y >= 1`, which also catches normals with `Y` above one.
  - The `ProcGenMesh` form uses the five-argument form when indices, UVs and normals are all present, the two-argument form when only normals are present, and otherwise throws `Exception` with `Insufficient data to calculate tangents`.
- **Verified** (`ProcGenMesh.cs`, the eight members, `samples/Docs/DocsRenderMesh.cs` prints `indexed quad: vertices=4 indices=24` and `tangents: plane=9 normalOnly=9`, and asserts the throws)

**World-coordinate edits**

```csharp
public static void SwizzleWorldCoords(in ProcGenMesh mesh, Span<int> offsets);
public static unsafe void OffsetWorldCoords(in ProcGenMesh mesh, float3 translation);
public static unsafe void ScaleWorldCoords(in ProcGenMesh mesh, float3 scale);
public static unsafe void TransformWorldCoords(in ProcGenMesh mesh, float4x4 matrix);
```

- **`SwizzleWorldCoords`:** applies `SwizzleVertices` to the position components and, when present, the normal components. Throws `Exception` with `Insufficient data to calculate world coords` unless `offsets` has three entries.
- **`OffsetWorldCoords`:** adds `translation` to every position and leaves normals unchanged.
- **`ScaleWorldCoords`:** multiplies positions and, when present, normals by `scale`. Normals are not renormalised, so a uniform scale of 2 leaves normals of length 2.
- **`TransformWorldCoords`:** transforms positions with `float3.Transform` and normals with `float3.TransformNormal`. Translation moves positions only, and there is no inverse-transpose correction.
- **Verified** (`ProcGenMesh.cs`, the four members, `samples/Docs/DocsRenderMesh.cs` prints `plane after ops: position0=<2, 10, 8> normal0=<0, 2, 0>`)

**Primitive generators**

```csharp
public static unsafe void GenerateGridTopology(in ProcGenMesh output, int resolutionX, int resolutionY);
public static unsafe void GeneratePlane(in ProcGenMesh output, float3 origin, float3 right, float3 up, float size, int resolution);
public static void GeneratePlane(in ProcGenMesh output, float3 origin, float3 normal, float size, int resolution);
public static void GenerateCube(in ProcGenMesh output, float3 origin, float size, int resolution);
public static unsafe void GenerateSphere(in ProcGenMesh output, float3 origin, float radius, int resolutionA, int resolutionB);
public static void GenerateSphere(in ProcGenMesh output, float3 origin, float radius, int resolution);
public static unsafe void GenerateTorus(in ProcGenMesh output, float3 origin, float radiusA, float radiusB, int resolutionA, int resolutionB);
public static unsafe void GenerateDisk(in ProcGenMesh output, float3 origin, float3 axis, float radius, int resolution, bool flip = false);
public static unsafe void GenerateCone(in ProcGenMesh output, float3 origin, float3 axis, float radius, float height, int resolution, bool addCap = true);
public static unsafe void GenerateCylinder(in ProcGenMesh output, float3 origin, float3 axis, float radius, float height, int resolution, bool addCaps = true);
```

Every generator appends to the lists in `output` and never clears them. An index buffer changes the topology from a triangle soup to shared vertices plus indices, and the generators write `ushort` or `uint` indices for either stride.

| Generator | Vertices | Indices |
| --- | --- | --- |
| `GenerateGridTopology(rx, ry)` with an index buffer | `(rx + 1) * (ry + 1)` | `rx * ry * 6` |
| `GenerateGridTopology(rx, ry)` without an index buffer | `rx * ry * 6` | 0 |
| `GeneratePlane(size, resolution)` | grid of `resolution x resolution` | same as grid |
| `GenerateCube(size, resolution)` | six planes | six planes |
| `GenerateSphere(a, b)`, `GenerateTorus(a, b, …)` | `(a + 1) * (b + 1)` | `a * b * 6` |
| `GenerateDisk(resolution)` | `resolution * 3` | `resolution * 3` |
| `GenerateCone(resolution, addCap)` | `resolution * 3`, plus `resolution * 3` for the cap | same as vertices |
| `GenerateCylinder(resolution, addCaps)` | `3 * (resolution + 1)` plus `resolution * 3` per cap | `resolution * 12` plus `resolution * 3` per cap |

- **`GenerateGridTopology`:** writes a unit grid in the XY plane with Z of zero. UVs equal the normalised grid position. Winding for the first cell is `0, 1, realResX + 1` then `0, realResX + 1, realResX`.
- **`GeneratePlane`:** places the grid on `[origin, right, up, size]`. The `right`/`up` overload subtracts half the size from the origin along both axes before mapping the unit grid, and writes the flat normal `normalize(cross(up, right))`. The `normal` overload derives the basis from `GlobalRight` and `GlobalUp`.
- **`GenerateCube`:** calls the `normal` plane overload six times for `+Z, -Z, +X, -X, +Y, -Y` at half the size from the origin. Normals are the six unit axes.
- **`GenerateSphere`:** maps the grid to a sphere. The first vertex sits at `origin + (0, -radius, 0)` and the last grid row reaches `+radius` on Y. UVs span the unit square. Normals are `normalize(position - origin)`. The `resolution` overload passes `resolution / 2` as `resolutionB`.
- **`GenerateTorus`:** maps the grid to a torus with main radius `radiusA` and tube radius `radiusB`. Normals are `normalize(position - origin)`, which points away from the torus centre rather than away from the tube.
- **`GenerateDisk`:** writes `resolution` triangles that share the origin as their apex. All normals equal `axis`. `flip` reverses the winding.
- **`GenerateCone`:** writes `resolution` side triangles from the base ring to `origin + axis * height`. The ring normals are unit length and the third normal of each triangle is their un-normalised average. `addCap` adds a disk with the normal `-axis`.
- **`GenerateCylinder`:** writes a grid of `resolution x 2` warped to the wall, with side normals of length `radius`. `addCaps` adds a disk with the normal `-axis` at the origin and one with the normal `axis` at `origin + axis * height`.
- **Exceptions:** `GeneratePlane` throws `DivideByZeroException` when a normal buffer is present and `cross(up, right)` is zero, which happens when the plane normal is parallel to both `GlobalUp` and `GlobalRight`.
- **Verified** (`ProcGenMesh.Primitives.cs`, the ten members, `samples/Docs/DocsRenderMesh.cs` asserts every count in the table and the position, normal and winding claims)

## Full type index

[`render-mesh.index.md`](render-mesh.index.md) — generated by `python docs/tools/gen_type_index.py Brutal.Render.Mesh --output docs/api/render-mesh.index.md --enums-output docs/api/render-mesh.enums.md --command "python docs/tools/gen_type_index.py Brutal.Render.Mesh --output docs/api/render-mesh.index.md --enums-output docs/api/render-mesh.enums.md"`.

Full enum member list with values: [`render-mesh.enums.md`](render-mesh.enums.md). The library declares no enums, so that appendix is empty.

## Inferences

None.
