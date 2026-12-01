/*
 * DocsRenderMesh
 *
 * Generates a sphere, a cube, and the other procedural primitives, checks their vertex and index
 * counts against the generation formulas, checks positions, normals and UVs, converts generated
 * data into Mesh<TKey>, and checks the storage and disposal rules of the mesh types.
 * Prints each result and asserts it.
 */

#:property AllowUnsafeBlocks=true
#:package Ahwoo.Brutal.Render.Mesh@2026.10.2
#:package Ahwoo.Brutal.Collections@2026.10.2
#:package Ahwoo.Brutal.Core@2026.10.4
#:package Ahwoo.Brutal.Memory@2026.10.2
#:package Ahwoo.Brutal.Numerics@2026.10.2

using Brutal;
using Brutal.Collections;
using Brutal.Numerics;
using Brutal.Render.Mesh;

const int SphereResolutionU = 8;
const int SphereResolutionV = 4;
const float SphereRadius = 2f;
var sphereOrigin = new float3(1, 2, 3);

// ------------------------------------------------------------------ sphere
// An index buffer switches GenerateGridTopology to shared vertices: (U+1)*(V+1) vertices and
// U*V*6 indices replace the U*V*6-vertex triangle soup.
var spherePositions = new NativeStrideList(ByteSize.Of<float3>(), 64);
var sphereNormals = new NativeStrideList(ByteSize.Of<float3>(), 64);
var sphereUVs = new NativeStrideList(ByteSize.Of<float2>(), 64);
var sphereIndices = new NativeStrideList(ByteSize.Of<uint>(), 128);

var sphere = new ProcGenMesh(spherePositions, sphereIndices, sphereNormals, sphereUVs);
ProcGenMeshLibrary.GenerateSphere(sphere, sphereOrigin, SphereRadius, SphereResolutionU, SphereResolutionV);

int sphereVertexCount = spherePositions.Count;
int sphereIndexCount = sphereIndices.Count;

Check(sphere.VertexCount == sphereVertexCount, "ProcGenMesh.VertexCount reads OutPositions");
Check(sphereVertexCount == (SphereResolutionU + 1) * (SphereResolutionV + 1), "sphere vertex count");
Check(sphereIndexCount == SphereResolutionU * SphereResolutionV * 6, "sphere index count");
Check(sphere.Indices32Bit && !sphere.Indices16Bit, "sphere indices are 32-bit");
Check(sphereNormals.Count == sphereVertexCount, "sphere normal count");
Check(sphereUVs.Count == sphereVertexCount, "sphere uv count");

var spherePos = spherePositions.ToSpan<float3>();
var sphereNrm = sphereNormals.ToSpan<float3>();
var sphereUv = sphereUVs.ToSpan<float2>();

var onSurface = 0;
var unitNormal = 0;
var maxIndex = 0u;
foreach (var p in spherePos)
    if (Near(float3.Distance(p, sphereOrigin), SphereRadius, 1e-3f))
        onSurface++;
for (var i = 0; i < spherePos.Length; i++)
{
    var radial = float3.Normalize(spherePos[i] - sphereOrigin);
    if (Near(float3.Distance(sphereNrm[i], radial), 0f, 1e-3f))
        unitNormal++;
}
foreach (var index in sphereIndices.ToSpan<uint>())
    maxIndex = Math.Max(maxIndex, index);

Check(onSurface == sphereVertexCount, "every sphere vertex lies on the surface");
Check(unitNormal == sphereVertexCount, "every sphere normal points away from the origin");
Check(maxIndex < sphereVertexCount, "every sphere index addresses a generated vertex");
Check(NearV(spherePos[0], sphereOrigin + new float3(0, -SphereRadius, 0), 1e-3f), "first sphere vertex is the south pole");
Check(Near(sphereUv[0].X, 0f) && Near(sphereUv[0].Y, 0f), "first sphere uv is the grid origin");
Check(Near(sphereUv[^1].X, 1f) && Near(sphereUv[^1].Y, 1f), "last sphere uv is the grid corner");

var minY = float.MaxValue;
var maxY = float.MinValue;
foreach (var p in spherePos)
{
    minY = MathF.Min(minY, p.Y);
    maxY = MathF.Max(maxY, p.Y);
}
Check(Near(minY, sphereOrigin.Y - SphereRadius, 1e-3f), "sphere reaches -radius on Y");
Check(Near(maxY, sphereOrigin.Y + SphereRadius, 1e-3f), "sphere reaches +radius on Y");

Console.WriteLine($"sphere: vertices={sphereVertexCount} indices={sphereIndexCount}");

// The three-argument overload uses resolution/2 for the latitude count.
var shortSpherePositions = new NativeStrideList(ByteSize.Of<float3>());
var shortSphereIndices = new NativeStrideList(ByteSize.Of<uint>());
var shortSphere = new ProcGenMesh(shortSpherePositions, shortSphereIndices);
ProcGenMeshLibrary.GenerateSphere(shortSphere, float3.Zero, 1f, SphereResolutionU);
Check(
    shortSpherePositions.Count == sphereVertexCount && shortSphereIndices.Count == sphereIndexCount,
    "the resolution overload halves the latitude count"
);
shortSpherePositions.Dispose();
shortSphereIndices.Dispose();

// ---------------------------------------------------------------- tangents
// Tangents are written as float4 with a handedness sign in W. The UV path needs 32-bit indices,
// UVs and normals. A triangle with zero UV area leaves a zero tangent, and float3.Normalize
// throws DivideByZeroException for a zero vector, which is what the sphere poles produce.
var tangentPositions = new NativeStrideList(ByteSize.Of<float3>());
var tangentNormals = new NativeStrideList(ByteSize.Of<float3>());
var tangentUVs = new NativeStrideList(ByteSize.Of<float2>());
var tangentIndices = new NativeStrideList(ByteSize.Of<uint>());
var tangentPlane = new ProcGenMesh(tangentPositions, tangentIndices, tangentNormals, tangentUVs);
ProcGenMeshLibrary.GeneratePlane(tangentPlane, float3.Zero, float3.UnitZ, 1f, 2);

var planeTangents = new NativeStrideList(ByteSize.Of<float4>());
ProcGenMeshLibrary.CalculateTangents(tangentPlane, planeTangents);
Check(planeTangents.Count == tangentPositions.Count, "tangent count matches vertex count");
Check(planeTangents.ToSpan<float4>().ToArray().All(t => t.W == 1f || t.W == -1f), "every tangent has handedness 1 or -1");

var flatTangents = 0;
foreach (var t in planeTangents.ToSpan<float4>())
{
    var direction = new float3(t.X, t.Y, t.Z);
    if (Near(float3.Dot(direction, float3.UnitZ), 0f, 1e-4f) && Near(float3.Distance(direction, default), 1f, 1e-4f))
        flatTangents++;
}
Check(flatTangents == planeTangents.Count, "plane tangents are unit length and orthogonal to the normal");

var degenerateTangents = new NativeStrideList(ByteSize.Of<float4>());
Check(
    Throws<DivideByZeroException>(() => ProcGenMeshLibrary.CalculateTangents(sphere, degenerateTangents)),
    "degenerate sphere pole triangles make CalculateTangents throw"
);

// Without UVs the tangent is built from GlobalUp: normalise(cross(normal, cross(normal, up))).
var normalTangents = new NativeStrideList(ByteSize.Of<float4>());
ProcGenMeshLibrary.CalculateTangents(normalTangents, tangentNormals.ToSpan<float3>());
Check(normalTangents.Count == tangentNormals.Count, "normal-only tangent count");
Check(
    normalTangents.ToSpan<float4>().ToArray().All(t => NearV(new float3(t.X, t.Y, t.Z), new float3(0, -1, 0)) && t.W == 1f),
    "normal-only tangents follow GlobalUp"
);
Console.WriteLine($"tangents: plane={(int)planeTangents.Count} normalOnly={(int)normalTangents.Count}");
tangentPositions.Dispose();
tangentNormals.Dispose();
tangentUVs.Dispose();
tangentIndices.Dispose();
planeTangents.Dispose();
degenerateTangents.Dispose();
normalTangents.Dispose();

// --------------------------------------------------- 16-bit indices
// AddOrderedIndices and AddGridIndices honour a ushort stride, so every primitive can emit
// 16-bit indices. The tangent helper and ToSpan<int> require a 32-bit index buffer.
var halfPositions = new NativeStrideList(ByteSize.Of<float3>());
var halfNormals = new NativeStrideList(ByteSize.Of<float3>());
var halfUVs = new NativeStrideList(ByteSize.Of<float2>());
var halfIndices = new NativeStrideList(ByteSize.Of<ushort>(), 64);
var halfSphere = new ProcGenMesh(halfPositions, halfIndices, halfNormals, halfUVs);
ProcGenMeshLibrary.GenerateSphere(halfSphere, float3.Zero, 1f, 4, 2);

int halfVertexCount = halfPositions.Count;
int halfIndexCount = halfIndices.Count;

Check(halfSphere.Indices16Bit && !halfSphere.Indices32Bit, "16-bit index buffer is detected");
Check(halfVertexCount == 5 * 3, "16-bit sphere vertex count");
Check(halfIndexCount == 4 * 2 * 6, "16-bit sphere index count");
Check(Throws<Exception>(() => halfIndices.ToSpan<int>()), "ToSpan<int> rejects a 16-bit index buffer");
Check(
    Throws<Exception>(() => ProcGenMeshLibrary.CalculateTangents(halfSphere, new NativeStrideList(ByteSize.Of<float4>()))),
    "CalculateTangents requires 32-bit indices"
);
Console.WriteLine($"16-bit sphere: vertices={halfVertexCount} indices={halfIndexCount} Indices16Bit={halfSphere.Indices16Bit}");
halfPositions.Dispose();
halfNormals.Dispose();
halfUVs.Dispose();
halfIndices.Dispose();

// -------------------------------------------------------------------- cube
// Without an index buffer the cube is a triangle soup: six faces of resolution^2*6 corners.
const float CubeSize = 2f;
const int CubeResolution = 1;

var cubePositions = new NativeStrideList(ByteSize.Of<float3>());
var cubeNormals = new NativeStrideList(ByteSize.Of<float3>());
var cubeSoup = new ProcGenMesh(cubePositions, null, cubeNormals);
ProcGenMeshLibrary.GenerateCube(cubeSoup, float3.Zero, CubeSize, CubeResolution);

Check(cubePositions.Count == 6 * CubeResolution * CubeResolution * 6, "unindexed cube vertex count");
Check(cubeSoup.IndexCount == 0 && cubeSoup.OutIndices == null, "unindexed cube has no index buffer");
Check(cubeNormals.Count == cubePositions.Count, "unindexed cube normal count");

var cubeCorner = CubeSize / 2f;
var corners = new HashSet<(int, int, int)>();
var onBoundary = true;
foreach (var p in cubePositions.ToSpan<float3>())
{
    onBoundary &= Near(MathF.Abs(p.X), cubeCorner, 1e-6f)
        && Near(MathF.Abs(p.Y), cubeCorner, 1e-6f)
        && Near(MathF.Abs(p.Z), cubeCorner, 1e-6f);
    corners.Add(((int)MathF.Round(p.X), (int)MathF.Round(p.Y), (int)MathF.Round(p.Z)));
}
Check(onBoundary, "every cube vertex is a corner of the cube");
Check(corners.Count == 8, "the cube soup uses all eight corners");

float3[] cubeAxes = [float3.UnitX, -float3.UnitX, float3.UnitY, -float3.UnitY, float3.UnitZ, -float3.UnitZ];
var axisHits = 0;
foreach (var axis in cubeAxes)
{
    var hits = 0;
    foreach (var n in cubeNormals.ToSpan<float3>())
        if (NearV(n, axis, 1e-6f))
            hits++;
    Check(hits == 6, $"cube normal {axis} appears once per face corner");
    axisHits += hits;
}
Check(axisHits == cubePositions.Count, "every cube normal is a unit axis");

// The same cube with an index buffer shares one vertex per grid point: (res+1)^2 vertices per face.
var cubeIndexedPositions = new NativeStrideList(ByteSize.Of<float3>());
var cubeIndexedNormals = new NativeStrideList(ByteSize.Of<float3>());
var cubeIndexedIndices = new NativeStrideList(ByteSize.Of<ushort>(), 256);
var cubeIndexed = new ProcGenMesh(cubeIndexedPositions, cubeIndexedIndices, cubeIndexedNormals);
ProcGenMeshLibrary.GenerateCube(cubeIndexed, float3.Zero, CubeSize, 2);

Check(cubeIndexedPositions.Count == 6 * 9, "indexed cube vertex count");
Check(cubeIndexedIndices.Count == 6 * 24, "indexed cube index count");
Check(cubeIndexed.Indices16Bit, "indexed cube uses the ushort index buffer");
Console.WriteLine($"cube: soup={(int)cubePositions.Count} vertices, indexed={(int)cubeIndexedPositions.Count} vertices / {(int)cubeIndexedIndices.Count} indices");
cubePositions.Dispose();
cubeNormals.Dispose();
cubeIndexedPositions.Dispose();
cubeIndexedNormals.Dispose();
cubeIndexedIndices.Dispose();

// ------------------------------------------------------- global basis fields
// GlobalRight and GlobalUp build the right/up basis for the normal-based generators. A normal
// parallel to GlobalUp switches to GlobalRight, and a GlobalRight parallel to the normal makes
// the up axis zero.
var savedGlobalRight = ProcGenMeshLibrary.GlobalRight;
var savedGlobalUp = ProcGenMeshLibrary.GlobalUp;

var basisPositions = new NativeStrideList(ByteSize.Of<float3>());
var basisNormals = new NativeStrideList(ByteSize.Of<float3>());
var basisPlane = new ProcGenMesh(basisPositions, null, basisNormals);
ProcGenMeshLibrary.GeneratePlane(basisPlane, float3.Zero, float3.UnitX, 2f, 1);
Check(
    basisPositions.ToSpan<float3>().ToArray().All(p => Near(p.X, 0f)),
    "a +X plane with the default GlobalUp spans the YZ plane"
);
Check(basisNormals.ToSpan<float3>().ToArray().All(n => NearV(n, float3.UnitX)), "a +X plane keeps its normal");

basisPositions.Dispose();
basisNormals.Dispose();
var collapsedPositions = new NativeStrideList(ByteSize.Of<float3>());
var collapsedPlane = new ProcGenMesh(collapsedPositions);
ProcGenMeshLibrary.GlobalUp = float3.UnitX;
ProcGenMeshLibrary.GeneratePlane(collapsedPlane, float3.Zero, float3.UnitX, 2f, 1);
Check(
    collapsedPositions.ToSpan<float3>().ToArray().All(p => p.Y == 0f && p.Z == 0f),
    "GlobalRight parallel to the plane normal collapses the up axis"
);
Console.WriteLine($"basis: collapsed plane vertices={(int)collapsedPositions.Count}");
collapsedPositions.Dispose();

// With a normal buffer the same basis reaches float3.Normalize(cross(up, right)) with a zero vector.
var collapsedNormals = new NativeStrideList(ByteSize.Of<float3>());
var collapsedNormalPositions = new NativeStrideList(ByteSize.Of<float3>());
var collapsedNormalPlane = new ProcGenMesh(collapsedNormalPositions, null, collapsedNormals);
Check(
    Throws<DivideByZeroException>(() => ProcGenMeshLibrary.GeneratePlane(collapsedNormalPlane, float3.Zero, float3.UnitX, 2f, 1)),
    "the collapsed basis throws when a normal buffer is present"
);
ProcGenMeshLibrary.GlobalUp = savedGlobalUp;
ProcGenMeshLibrary.GlobalRight = savedGlobalRight;
collapsedNormals.Dispose();
collapsedNormalPositions.Dispose();

// ------------------------------------------------------ world coordinate ops
var planePositions = new NativeStrideList(ByteSize.Of<float3>());
var planeNormals = new NativeStrideList(ByteSize.Of<float3>());
var plane = new ProcGenMesh(planePositions, null, planeNormals);
ProcGenMeshLibrary.GeneratePlane(plane, float3.Zero, float3.UnitZ, 2f, 1);

Check(planePositions.Count == 6, "unindexed plane of resolution 1 is two triangles");
Check(planeNormals.ToSpan<float3>().ToArray().All(n => NearV(n, float3.UnitZ)), "plane normal faces +Z");

ProcGenMeshLibrary.OffsetWorldCoords(plane, new float3(0, 0, 5));
Check(planePositions.ToSpan<float3>().ToArray().All(p => Near(p.Z, 5f)), "OffsetWorldCoords translates positions");
Check(planeNormals.ToSpan<float3>().ToArray().All(n => NearV(n, float3.UnitZ)), "OffsetWorldCoords leaves normals alone");

ProcGenMeshLibrary.ScaleWorldCoords(plane, new float3(2, 2, 2));
var scaledPos = planePositions.ToSpan<float3>();
var scaledNrm = planeNormals.ToSpan<float3>();
Check(Near(MathF.Abs(scaledPos[0].X), 2f) && Near(scaledPos[0].Z, 10f), "ScaleWorldCoords scales positions");
Check(Near(float3.Distance(scaledNrm[0], default), 2f), "ScaleWorldCoords scales normals without normalising");

ProcGenMeshLibrary.TransformWorldCoords(plane, float4x4.CreateTranslation(0, 10, 0));
Check(planePositions.ToSpan<float3>().ToArray().All(p => Near(p.Y, 12f) || Near(p.Y, 8f)), "TransformWorldCoords moves positions");
Check(planeNormals.ToSpan<float3>().ToArray().All(n => NearV(n, new float3(0, 0, 2))), "TransformWorldCoords treats normals as directions");

// XZY swizzle: offsets [0,2,1] write Y into Z and Z into Y, in place.
ProcGenMeshLibrary.SwizzleWorldCoords(plane, [0, 2, 1]);
Check(planeNormals.ToSpan<float3>().ToArray().All(n => NearV(n, new float3(0, 2, 0))), "SwizzleWorldCoords swizzles normals in place");
Check(Near(planePositions.ToSpan<float3>()[0].Y, 10f), "SwizzleWorldCoords swaps position Y and Z");
Console.WriteLine($"plane after ops: position0={planePositions.ToSpan<float3>()[0]} normal0={planeNormals.ToSpan<float3>()[0]}");
planePositions.Dispose();
planeNormals.Dispose();

// ------------------------------------------------------------------- torus
const int TorusResolutionA = 8;
const int TorusResolutionB = 4;
var torusPositions = new NativeStrideList(ByteSize.Of<float3>());
var torusNormals = new NativeStrideList(ByteSize.Of<float3>());
var torusIndices = new NativeStrideList(ByteSize.Of<uint>());
var torus = new ProcGenMesh(torusPositions, torusIndices, torusNormals);
ProcGenMeshLibrary.GenerateTorus(torus, float3.Zero, 2f, 0.5f, TorusResolutionA, TorusResolutionB);

Check(torusPositions.Count == (TorusResolutionA + 1) * (TorusResolutionB + 1), "torus vertex count");
Check(torusIndices.Count == TorusResolutionA * TorusResolutionB * 6, "torus index count");

var torusRadial = 0;
for (var i = 0; i < torusPositions.Count; i++)
{
    var p = torusPositions.ToSpan<float3>()[i];
    var n = torusNormals.ToSpan<float3>()[i];
    if (NearV(n, float3.Normalize(p), 1e-3f))
        torusRadial++;
}
// The torus normal is the direction away from the torus centre, not the tube normal.
Check(torusRadial == torusPositions.Count, "torus normals point away from the mesh centre");
Console.WriteLine($"torus: vertices={(int)torusPositions.Count} indices={(int)torusIndices.Count}");
torusPositions.Dispose();
torusNormals.Dispose();
torusIndices.Dispose();

// -------------------------------------------------------------------- disk
const int DiskResolution = 8;
var diskPositions = new NativeStrideList(ByteSize.Of<float3>());
var diskNormals = new NativeStrideList(ByteSize.Of<float3>());
var diskIndices = new NativeStrideList(ByteSize.Of<uint>());
var disk = new ProcGenMesh(diskPositions, diskIndices, diskNormals);
ProcGenMeshLibrary.GenerateDisk(disk, float3.Zero, float3.UnitY, 1.5f, DiskResolution);

Check(diskPositions.Count == DiskResolution * 3, "disk vertex count");
Check(diskIndices.Count == DiskResolution * 3, "disk index count");
Check(diskNormals.ToSpan<float3>().ToArray().All(n => n == float3.UnitY), "disk normals equal the axis");

var diskCentres = 0;
foreach (var p in diskPositions.ToSpan<float3>())
    if (p == float3.Zero)
        diskCentres++;
Check(diskCentres == DiskResolution, "one centre vertex per disk segment");
Console.WriteLine($"disk: vertices={(int)diskPositions.Count} indices={(int)diskIndices.Count}");
diskPositions.Dispose();
diskNormals.Dispose();
diskIndices.Dispose();

// -------------------------------------------------------------------- cone
const int ConeResolution = 6;
const float ConeRadius = 1f;
var conePositions = new NativeStrideList(ByteSize.Of<float3>());
var coneNormals = new NativeStrideList(ByteSize.Of<float3>());
var coneIndices = new NativeStrideList(ByteSize.Of<uint>());
var cone = new ProcGenMesh(conePositions, coneIndices, coneNormals);
ProcGenMeshLibrary.GenerateCone(cone, float3.Zero, float3.UnitY, ConeRadius, 2f, ConeResolution);

Check(conePositions.Count == ConeResolution * 6, "cone with a cap adds a disk");
Check(coneIndices.Count == ConeResolution * 6, "cone with a cap adds disk indices");

// Each side triangle gets the previous ring normal, the next ring normal, and their un-normalised
// average, so only two of every three side normals have length one.
var coneSideNormals = coneNormals.ToSpan<float3>();
var coneUnitNormals = 0;
var coneAveragedNormals = 0;
for (var i = 0; i < ConeResolution * 3; i++)
{
    if (i % 3 != 2 && Near(float3.Distance(coneSideNormals[i], default), 1f, 1e-3f))
        coneUnitNormals++;
    if (i % 3 == 2 && NearV(coneSideNormals[i], (coneSideNormals[i - 2] + coneSideNormals[i - 1]) * 0.5f))
        coneAveragedNormals++;
}
Check(coneUnitNormals == ConeResolution * 2, "cone ring normals are unit length");
Check(coneAveragedNormals == ConeResolution, "cone triangle normals are the un-normalised ring average");

var coneCapNormals = 0;
for (var i = ConeResolution * 3; i < coneNormals.Count; i++)
    if (coneNormals.ToSpan<float3>()[i] == -float3.UnitY)
        coneCapNormals++;
Check(coneCapNormals == ConeResolution * 3, "cone cap normals face -axis");
Console.WriteLine($"cone: vertices={(int)conePositions.Count} indices={(int)coneIndices.Count}");
conePositions.Dispose();
coneNormals.Dispose();
coneIndices.Dispose();

// ---------------------------------------------------------------- cylinder
const int CylinderResolution = 6;
const float CylinderRadius = 2f;
var cylinderPositions = new NativeStrideList(ByteSize.Of<float3>());
var cylinderNormals = new NativeStrideList(ByteSize.Of<float3>());
var cylinderIndices = new NativeStrideList(ByteSize.Of<uint>());
var cylinder = new ProcGenMesh(cylinderPositions, cylinderIndices, cylinderNormals);
ProcGenMeshLibrary.GenerateCylinder(cylinder, float3.Zero, float3.UnitY, CylinderRadius, 3f, CylinderResolution);

Check(cylinderPositions.Count == 3 * (CylinderResolution + 1) + 2 * CylinderResolution * 3, "cylinder vertex count");
Check(cylinderIndices.Count == CylinderResolution * 2 * 6 + 2 * CylinderResolution * 3, "cylinder index count");
Check(
    Near(float3.Distance(cylinderNormals.ToSpan<float3>()[0], default), CylinderRadius, 1e-3f),
    "cylinder side normals are scaled by the radius"
);
Check(
    cylinderNormals.ToSpan<float3>()[cylinderNormals.Count - 1] == float3.UnitY,
    "cylinder top cap normal faces +axis"
);
Console.WriteLine($"cylinder: vertices={(int)cylinderPositions.Count} indices={(int)cylinderIndices.Count}");
cylinderPositions.Dispose();
cylinderNormals.Dispose();
cylinderIndices.Dispose();

// ---------------------------------------------------------- grid topology
var gridPositions = new NativeStrideList(ByteSize.Of<float3>());
var gridUVs = new NativeStrideList(ByteSize.Of<float2>());
var gridIndices = new NativeStrideList(ByteSize.Of<uint>());
var grid = new ProcGenMesh(gridPositions, gridIndices, null, gridUVs);
ProcGenMeshLibrary.GenerateGridTopology(grid, 2, 3);

Check(gridPositions.Count == (2 + 1) * (3 + 1), "indexed grid vertex count");
Check(gridIndices.Count == 2 * 3 * 6, "indexed grid index count");
Check(gridUVs.Count == gridPositions.Count, "indexed grid uv count");
Check(
    gridIndices.ToSpan<uint>().ToArray().Take(6).SequenceEqual(new uint[] { 0, 1, 4, 0, 4, 3 }),
    "indexed grid winding"
);
Check(gridUVs.ToSpan<float2>()[2] == new float2(1, 0), "grid uv equals the normalised vertex position");
Check(
    Near(gridUVs.ToSpan<float2>()[^1].X, 1f, 1e-6f) && Near(gridUVs.ToSpan<float2>()[^1].Y, 1f, 1e-6f),
    "last grid uv is the far corner"
);
Console.WriteLine($"grid 2x3 indexed: vertices={(int)gridPositions.Count} indices={(int)gridIndices.Count}");

var soupGridPositions = new NativeStrideList(ByteSize.Of<float3>());
var soupGrid = new ProcGenMesh(soupGridPositions);
ProcGenMeshLibrary.GenerateGridTopology(soupGrid, 2, 3);
Check(soupGridPositions.Count == 2 * 3 * 6, "unindexed grid is a triangle soup");
Check(soupGrid.IndexCount == 0, "unindexed grid has no indices");
Console.WriteLine($"grid 2x3 soup: vertices={(int)soupGridPositions.Count}");

// AddGridIndices writes the same list as the indexed grid, and flip reverses the winding.
var manualIndices = new NativeStrideList(ByteSize.Of<uint>());
ProcGenMeshLibrary.AddGridIndices(manualIndices, 0, 2, 3);
Check(manualIndices.Count == 36, "AddGridIndices writes resolutionX*resolutionY*6 indices");
Check(
    manualIndices.ToSpan<uint>().ToArray().SequenceEqual(gridIndices.ToSpan<uint>().ToArray()),
    "AddGridIndices matches GenerateGridTopology"
);
var flippedIndices = new NativeStrideList(ByteSize.Of<uint>());
ProcGenMeshLibrary.AddGridIndices(flippedIndices, 0, 2, 3, true);
Check(
    flippedIndices.ToSpan<uint>().ToArray().Take(6).SequenceEqual(new uint[] { 1, 0, 3, 1, 3, 4 }),
    "AddGridIndices flip reverses the winding"
);

// AddOrderedIndices honours the index stride and ignores a null buffer.
var orderedIndices = new NativeStrideList(ByteSize.Of<ushort>());
ProcGenMeshLibrary.AddOrderedIndices(orderedIndices, 5, 3);
Check(orderedIndices.ToSpan<ushort>().ToArray().SequenceEqual(new ushort[] { 5, 6, 7 }), "AddOrderedIndices writes consecutive values");
ProcGenMeshLibrary.AddOrderedIndices(null, 0, 3);
Check(orderedIndices.Count == 3, "AddOrderedIndices ignores a null buffer");
Console.WriteLine($"grid indices: manual={(int)manualIndices.Count} flipped={(int)flippedIndices.Count} ordered={(int)orderedIndices.Count}");
gridPositions.Dispose();
gridUVs.Dispose();
gridIndices.Dispose();
soupGridPositions.Dispose();
manualIndices.Dispose();
flippedIndices.Dispose();
orderedIndices.Dispose();

// -------------------------------------------------------- triangles and quads
var soupPositions = new NativeStrideList(ByteSize.Of<float3>());
var soupNormals = new NativeStrideList(ByteSize.Of<float3>());
var soupUVs = new NativeStrideList(ByteSize.Of<float2>());
var soupMesh = new ProcGenMesh(soupPositions, null, soupNormals, soupUVs);

ProcGenMeshLibrary.AddTriangle(soupMesh, float3.Zero, float3.UnitX, float3.UnitY);
Check(soupPositions.Count == 3, "AddTriangle appends three vertices");
Check(soupNormals.ToSpan<float3>().ToArray().All(n => NearV(n, float3.UnitZ)), "AddTriangle derives the face normal");
Check(soupUVs.ToSpan<float2>().ToArray().All(uv => uv == float2.Zero), "AddTriangle writes zero uvs");

ProcGenMeshLibrary.AddQuad(
    soupMesh,
    new float3(0, 0, 1),
    new float3(1, 0, 1),
    new float3(1, 1, 1),
    new float3(0, 1, 1)
);
Check(soupPositions.Count == 9, "AddQuad without indices appends six vertices");
Check(soupNormals.Count == 9, "AddQuad without indices appends six normals");
Check(soupUVs.Count == 9, "AddQuad without indices appends six uvs");
Console.WriteLine($"soup: vertices={(int)soupPositions.Count}");
soupPositions.Dispose();
soupNormals.Dispose();
soupUVs.Dispose();

var quadPositions = new NativeStrideList(ByteSize.Of<float3>());
var quadNormals = new NativeStrideList(ByteSize.Of<float3>());
var quadUVs = new NativeStrideList(ByteSize.Of<float2>());
var quadIndices = new NativeStrideList(ByteSize.Of<uint>());
var quadMesh = new ProcGenMesh(quadPositions, quadIndices, quadNormals, quadUVs);
ProcGenMeshLibrary.AddQuad(
    quadMesh,
    float3.Zero,
    float3.UnitX,
    new float3(1, 1, 0),
    float3.UnitY
);
Check(quadPositions.Count == 4, "AddQuad with indices appends four vertices");
// The indexed overload routes through AddGridIndices(2, 2): 24 indices that address vertices 0..8
// while only four vertices were appended.
Check(quadIndices.Count == 24, "AddQuad with indices emits a 2x2 grid index list");
Check(quadIndices.ToSpan<uint>().ToArray().Max() == 8u, "AddQuad indices address vertices past the quad");
Check(quadUVs.ToSpan<float2>()[0] == float2.Zero && quadUVs.ToSpan<float2>().ToArray().Contains(new float2(1, 1)), "AddQuad writes normalised uvs");
Console.WriteLine($"indexed quad: vertices={(int)quadPositions.Count} indices={(int)quadIndices.Count}");
quadPositions.Dispose();
quadNormals.Dispose();
quadUVs.Dispose();
quadIndices.Dispose();

// ------------------------------------------------------------ mesh storage
using var mesh = new Mesh<Channel>();
mesh.VertexCount = 3;

float3[] channelPositions = [float3.Zero, float3.UnitX, float3.UnitY];
unsafe
{
    fixed (float3* channelData = channelPositions)
    {
        var channelSpan = new NativeStrideSpan(channelData, channelPositions.Length, ByteSize.Of<float3>());
        mesh.SetVerticesFromData(Channel.Position, channelSpan);
    }
}

Check(mesh.ContainsKey(Channel.Position), "SetVerticesFromData adds the channel");
Check(!mesh.ContainsKey(Channel.Normal), "a channel that was never set is absent");
Check(mesh.VertexBufferMap.Count == 1, "VertexBufferMap holds one channel");
Check(mesh.VertexCount == 3, "Mesh.VertexCount is stored, not derived from the buffers");
Check(mesh.GetVertexSpan<float3>(Channel.Position).Length == 3, "GetVertexSpan returns the channel");
Check(mesh.GetVertexSpan<float3>(Channel.Normal).Length == 0, "GetVertexSpan of a missing channel is empty");
Check(!mesh.TryGetVertexList(Channel.Normal, out _), "TryGetVertexList reports a missing channel");
Check(Throws<Exception>(() => mesh.GetVertexList(Channel.Normal)), "GetVertexList throws for a missing channel");
Check(mesh.TryGetVertexSpan(Channel.Position, out Span<float3> positionSpan) && positionSpan.Length == 3, "TryGetVertexSpan succeeds");
Check(!mesh.TryGetVertexSpan(Channel.Normal, out Span<float3> missingSpan) && missingSpan.Length == 0, "TryGetVertexSpan reports a missing channel");
Check(mesh.GetVertexKeys().Count() == 1, "GetVertexKeys lists the channels");

float3[] extraVertex = [new float3(1, 1, 0)];
unsafe
{
    fixed (float3* extraData = extraVertex)
    {
        var extraSpan = new NativeStrideSpan(extraData, extraVertex.Length, ByteSize.Of<float3>());
        mesh.AddVerticesFromData(Channel.Position, extraSpan);
    }
}
Check(mesh.GetVertexList(Channel.Position).Count == 4, "AddVerticesFromData appends to the channel");

// EnsureVertexBuffer keeps the existing buffer when the stride matches and grows its count.
var positionBuffer = mesh.GetVertexList(Channel.Position);
var ensured = mesh.EnsureVertexBuffer(Channel.Position, 6, ByteSize.Of<float3>());
Check(ReferenceEquals(positionBuffer, ensured), "EnsureVertexBuffer reuses a buffer of the same stride");
Check(ensured.Count == 6, "EnsureVertexBuffer sets the element count");

var oldBuffer = ensured;
var converted = mesh.EnsureVertexBuffer(Channel.Position, 2, ByteSize.Of<float2>());
Check(!ReferenceEquals(oldBuffer, converted), "EnsureVertexBuffer replaces a buffer of a different stride");
Check(converted.Stride == ByteSize.Of<float2>() && converted.Count == 2, "EnsureVertexBuffer applies the new stride");
Check(!oldBuffer.IsNull(), "EnsureVertexBuffer does not release the replaced buffer");

// Index buffers.
var indexBuffer = mesh.EnsureIndexBuffer(6, ByteSize.Of<ushort>());
Check(mesh.IndexCount == 6, "EnsureIndexBuffer sets the index count");
Check(indexBuffer.Stride == ByteSize.Of<ushort>(), "EnsureIndexBuffer applies the requested stride");
Check(ReferenceEquals(mesh.EnsureIndexBuffer(6, ByteSize.Of<ushort>()), indexBuffer), "EnsureIndexBuffer reuses a buffer of the same stride");

var wideIndices = mesh.EnsureIndexBuffer(6, ByteSize.Of<uint>());
Check(wideIndices.Stride == ByteSize.Of<uint>(), "EnsureIndexBuffer replaces the index buffer for a new stride");
Check(indexBuffer.IsNull(), "the replaced index buffer is released");

Check(mesh.TryGetIndexSpan(out Span<uint> indexSpan) && indexSpan.Length == 6, "TryGetIndexSpan returns the index buffer");

// SetIndexBuffer releases the buffer it replaces, SetVertexList does not.
var firstIndices = new NativeStrideList(ByteSize.Of<uint>(), 8);
mesh.SetIndexBuffer(firstIndices);
var secondIndices = new NativeStrideList(ByteSize.Of<uint>(), 8);
mesh.SetIndexBuffer(secondIndices);
Check(firstIndices.IsNull(), "SetIndexBuffer releases the replaced index buffer");
Check(!secondIndices.IsNull(), "SetIndexBuffer keeps the new index buffer");

var replacedChannel = new NativeStrideList(ByteSize.Of<float3>(), 2);
mesh.SetVertexList(Channel.Normal, replacedChannel);
var replacementChannel = new NativeStrideList(ByteSize.Of<float3>(), 2);
mesh.SetVertexList(Channel.Normal, replacementChannel);
Check(!replacedChannel.IsNull(), "SetVertexList does not release the replaced vertex buffer");
Check(ReferenceEquals(mesh.GetVertexList(Channel.Normal), replacementChannel), "SetVertexList stores the new vertex buffer");

Check(
    Throws<Exception>(() => AllocateElementsOfWrongStride(mesh.GetVertexList(Channel.Normal))),
    "AllocateAtEnd rejects a stride mismatch"
);

Check(mesh.RemoveVertexList(Channel.Normal), "RemoveVertexList removes a channel");
Check(replacementChannel.IsNull(), "RemoveVertexList releases the channel");
Check(!mesh.RemoveVertexList(Channel.Normal), "RemoveVertexList reports a missing channel");

// Clear keeps the capacity and the channel keys, Release frees everything.
var cleared = mesh.GetVertexList(Channel.Position);
mesh.Clear();
Check(mesh.VertexCount == 0, "Clear resets VertexCount");
Check(cleared.Count == 0 && cleared.Capacity >= 6, "Clear keeps the capacity");
Check(mesh.IndexCount == 0, "Clear empties the index buffer");
Check(mesh.ContainsKey(Channel.Position), "Clear keeps the channel keys");

mesh.Release();
Check(mesh.VertexBufferMap.Count == 0, "Release drops every channel");
Check(mesh.IndexBuffer == null && mesh.IndexCount == 0, "Release drops the index buffer");
mesh.Release();
Check(true, "Release is safe to call twice");

// ----------------------------------------- handing generated lists to a Mesh
using var generated = new Mesh<Channel>();
generated.VertexCount = sphereVertexCount;
generated.SetVertexList(Channel.Position, spherePositions);
generated.SetVertexList(Channel.Normal, sphereNormals);
generated.SetVertexList(Channel.TexCoord, sphereUVs);
generated.SetIndexBuffer(sphereIndices);

Check(generated.IndexCount == sphereIndexCount, "Mesh keeps the generated index count");
Check(generated.GetVertexList(Channel.Position).Count == sphereVertexCount, "Mesh keeps the generated vertex count");
generated.Dispose();
Check(spherePositions.IsNull() && sphereNormals.IsNull() && sphereUVs.IsNull(), "Mesh.Dispose releases the vertex buffers it was given");
Check(sphereIndices.IsNull(), "Mesh.Dispose releases the index buffer it was given");
generated.Dispose();
Check(true, "Mesh.Dispose is safe to call twice");


Console.WriteLine("All assertions passed.");

static bool Near(float a, float b, float tolerance = 1e-4f) => MathF.Abs(a - b) <= tolerance;

static unsafe void AllocateElementsOfWrongStride(NativeStrideList list) =>
    ProcGenMeshLibrary.AllocateAtEnd<float2>(list, 1);

static bool NearV(float3 a, float3 b, float tolerance = 1e-4f) => float3.Distance(a, b) <= tolerance;

static void Check(bool condition, string name)
{
    if (!condition)
        throw new InvalidOperationException($"Assertion failed: {name}");
    Console.WriteLine($"PASS {name}");
}

static bool Throws<T>(Action action)
    where T : Exception
{
    try
    {
        action();
        return false;
    }
    catch (T)
    {
        return true;
    }
}

enum Channel
{
    Position,
    Normal,
    TexCoord,
}
