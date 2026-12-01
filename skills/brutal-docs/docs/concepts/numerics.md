# Numerics

**Subsystem:** `numerics`
**Libraries:** `Brutal.Numerics` (`Brutal.Numerics`), `Brutal.Maths` (`Brutal.Maths`)
**Sample:** [`samples/Docs/DocsNumerics.cs`](../../samples/Docs/DocsNumerics.cs) pinned to `Ahwoo.Brutal.Numerics@2026.10.2` and `Ahwoo.Brutal.Maths@2026.10.3`

**Package differences:** Pinned `Ahwoo.Brutal.Numerics@2026.10.2` and `Ahwoo.Brutal.Maths@2026.10.3`: none found.

**Verification scope:** both (source and `Ahwoo.Brutal.Numerics@2026.10.2 and Ahwoo.Brutal.Maths@2026.10.3`). Behavior confirmed by running the sample is verified against the pinned package, not against this checkout.

## Purpose

`Brutal.Numerics` supplies the value types other libraries use for positions, extents, colours, rotations and matrices. A vector is a struct of two, three or four components with the arithmetic operators, the reduction methods and the BCL numeric interfaces already implemented. **Verified** (`Brutal.Numerics/Vector/float3/float3.gen.cs`, `float3` implements `IVector3<float3, float>`, `Brutal.Numerics/Vector/float3/float3.numerics.gen.cs`, `public partial struct float3 : INumberBase<float3>`, `samples/Docs/DocsNumerics.cs` printed `a=<1, 2, 3>` and `Dot(a,b)=32`).

The surface repeats over eleven element types and three widths, so the same call shape works for `int3` as for `float3`. `int3.Dot` returns `int` and `float3.Dot` returns `float`, and both are named `Dot`. **Verified** (`Brutal.Numerics/Vector/int3/int3.math-metric.gen.cs`, `Dot`, `Brutal.Numerics/Vector/float3/float3.math-metric.gen.cs`, `Dot`, `samples/Docs/DocsNumerics.cs` printed `int3 Dot((1,2,3),(4,5,6))=32` and `Dot(a,b)=32`).

The library also carries the conversion layer between those types. `byte3.Pack(float3, Pack.Float.Normalize)` maps a 0..1 colour onto 0..255, and `float3.Unpack(byte3, Unpack.Float.Normalize)` goes back. The opposite direction is lossy because the two sides divide and multiply by different constants. **Verified** (`Brutal.Numerics/Vector/byte3/byte3.pack.gen.cs`, `Pack(in float3, Pack.Float)`, `Brutal.Numerics/Vector/float3/float3.pack.gen.cs`, `Unpack(in byte3, Unpack.Float)`, `samples/Docs/DocsNumerics.cs` printed `Pack(<0, 0.5, 1>, Normalize)=<0, 128, 255> Unpack=<0, 0.5019608, 1>`).

`Brutal.Maths` adds random generators for those shapes. `RandomExtensions` turns a `System.Random` into sources of bounded scalars, points inside a shape, and unit vectors. **Verified** (`Brutal.Maths/RandomExtensions.cs`, `RandomExtensions`, `samples/Docs/DocsNumerics.cs` printed `NextSingle(4)=0.4900511 NextSingle(2,3)=2.3506203 PointInCircle(2)=<-1.0924561, -0.26381555>`).

## Key types

| Type | Namespace | Role | Evidence |
| --- | --- | --- | --- |
| `float2`, `float3`, `float4` | `Brutal.Numerics` | Floating-point vectors, the types most libraries pass around. | **Verified** (`Brutal.Numerics/Vector/float3/float3.gen.cs`, `Brutal.Numerics/Vector/float3/float3.math.gen.cs`, `Cross`, `samples/Docs/DocsNumerics.cs` passed the arithmetic and cross checks) |
| `double2`, `double3`, `double4` | `Brutal.Numerics` | Double-precision vectors with the same member set. | **Verified** (`Brutal.Numerics/Vector/double3/double3.gen.cs`, `Brutal.Numerics/Vector/double3/double3.math-metric.gen.cs`) |
| `int2`, `int3`, `int4`, `uint2` to `uint4`, `long2` to `ulong4`, `short2` to `ushort4`, `sbyte2` to `byte4` | `Brutal.Numerics` | Integer vectors for extents, handles and counts. `long` and `ulong` vectors have no `Pack` overloads. | **Verified** (`Brutal.Numerics/Vector/int3/int3.gen.cs`, `Brutal.Numerics/Vector/` has no `long*.pack.gen.cs`) |
| `bool2`, `bool3`, `bool4` | `Brutal.Numerics` | Comparison masks returned by the relational operators, reduced with `Any` and `All`. | **Verified** (`Brutal.Numerics/Vector/bool3/bool3.math.gen.cs`, `Any`, `All`, `samples/Docs/DocsNumerics.cs` printed `a<b = <True, True, True> All=True Any=True`) |
| `float4x4`, `double4x4` | `Brutal.Numerics` | 4x4 matrices with the BCL factory set, `Invert`, `Transpose` and `Decompose`. Translation sits in the fourth row. | **Verified** (`Brutal.Numerics/Matrix/float4x4/float4x4.numerics.gen.cs`, `CreateTranslation`, `Translation`, `samples/Docs/DocsNumerics.cs` printed `Translation=<1, 2, 3>`) |
| `float3x2`, `double3x2` | `Brutal.Numerics` | 2D affine matrices, three rows of two. | **Verified** (`Brutal.Numerics/Matrix/float3x2/float3x2.gen.cs`, `RowCount` returns 3, `ColumnCount` returns 2, `samples/Docs/DocsNumerics.cs` printed `RowCount=3 ColumnCount=2`) |
| `float2x2` to `double4x3` (14 structs) | `Brutal.Numerics` | Placeholder matrix structs with fields and, on `2x2` and `3x3`, an `Identity`. No interface and no operations. | **Verified** (`Brutal.Numerics/Matrix/Unsupported.float.cs`, `Brutal.Numerics/Matrix/Unsupported.double.cs`) |
| `floatQuat`, `doubleQuat` | `Brutal.Numerics` | Rotations as `X`, `Y`, `Z` vector part plus `W` scalar part, with axis-angle and matrix factories. | **Verified** (`Brutal.Numerics/Quaternion/floatQuat/floatQuat.math.gen.cs`, `CreateFromAxisAngle`, `samples/Docs/DocsNumerics.cs` printed `Quat(UnitZ, pi/2) * UnitX = <0, 0.99999994, 0>`) |
| `floatPlane`, `doublePlane` | `Brutal.Numerics` | Normal plus distance, with `DotCoordinate` and `Transform`. | **Verified** (`Brutal.Numerics/Plane/floatPlane/floatPlane.gen.cs`, `floatPlane`, `Brutal.Numerics/Plane/floatPlane/floatPlane.numerics.gen.cs`, `DotCoordinate`) |
| `floatRect`, `doubleRect` | `Brutal.Numerics` | Two corners with derived `Center` and `Extent`. | **Verified** (`Brutal.Numerics/Rect/floatRect/floatRect.gen.cs`, every member) |
| `Color`, `Color.Preset` | `Brutal.Numerics` | Named colours in an overlapping-layout struct that converts to byte, ushort and float vectors. | **Verified** (`Brutal.Numerics/Color/Color.cs`, `Brutal.Numerics/Color/Color.Preset.cs`, `samples/Docs/DocsNumerics.cs` printed `Color.Red => byte3=<255, 0, 0> hex=0xFF0000 float4=<1, 0, 0, 1>`) |
| `Pack`, `Unpack`, `PackModes`, `PackUtils` | `Brutal.Numerics` | Conversion policies and the per-source-type conversion table behind `Pack` and `Unpack`. | **Verified** (`Brutal.Numerics/Packing/PackUtils.cs`, all four types, `samples/Docs/DocsNumerics.cs` printed `PackUtils.Float.ToByte(0.5, Normalize)=128`) |
| `VectorPack`, `MatrixPack`, `QuaternionPack` | `Brutal.Numerics` | Span and single-value converters driven by a per-element delegate. | **Verified** (`Brutal.Numerics/Packing/VectorPack.cs`, both `Pack` methods, `samples/Docs/DocsNumerics.cs` printed `VectorPack.Pack span -> <0, 0, 0> <255, 255, 255> single -> <0, 0.5, 1>`) |
| `IVector`, `IVector2/3/4`, `INumericVector`, `IIntegerVector`, `IFloatingVector`, `IComponentwiseComparison`, `IDotProduct`, `IMagnitude`, `IDistance`, `ICrossProduct` | `Brutal.Numerics` | Static-abstract contracts that let generic code work over any vector family. | **Verified** (`Brutal.Numerics/Vector/IVector.cs`, every declaration) |
| `IMatrix`, `IFloatingMatrix3x2`, `IFloatingMatrix4x4` | `Brutal.Numerics` | Matrix shape, factories and operators. | **Verified** (`Brutal.Numerics/Matrix/IMatrix.cs`, all three declarations) |
| `IQuaternion`, `IQuaternionFactories`, `IPlane` | `Brutal.Numerics` | Rotation and plane contracts. | **Verified** (`Brutal.Numerics/Quaternion/IQuaternion.cs`, `Brutal.Numerics/Plane/IPlane.cs`) |
| `RandomExtensions` | `Brutal.Maths` | `Random` extensions for bounded scalars, shape points and unit vectors. | **Verified** (`Brutal.Maths/RandomExtensions.cs`, every method, `samples/Docs/DocsNumerics.cs` passed the six `RandomExtensions` checks) |

## Lifecycle

1. Construct. A vector takes one scalar per component, one scalar broadcast, a narrower vector plus a scalar, or a `ReadOnlySpan<T>`. Statics supply `Zero`, `One`, `UnitX` and the other basis vectors, and `Create(ReadOnlySpan<T>)` serves generic code. **Verified** (`Brutal.Numerics/Vector/float3/float3.gen.cs`, all four constructors and the three `Unit*` properties, `Brutal.Numerics/Vector/float3/float3.numerics.gen.cs`, `Zero`, `One`).
2. Compute. `+`, `-`, `*`, `/`, `%` and unary `-` work componentwise. The scalar forms of `*` and `/` take a scalar on either side. Named twins such as `Add` and `Multiply` do the same work for generic callers. **Verified** (`Brutal.Numerics/Vector/float3/float3.numerics.gen.cs`, the operator block, `samples/Docs/DocsNumerics.cs` passed seven `float3` operator checks).
3. Compare as a mask. `<`, `<=`, `>` and `>=` return the boolean vector of the same width, and `All` and `Any` reduce it to one `bool`. The scalar total order that `INumber<T>` requires throws `NotSupportedException`. **Verified** (`Brutal.Numerics/Vector/float3/float3.numerics.gen.cs`, the four mask operators and the four explicit `IComparisonOperators` bodies, `samples/Docs/DocsNumerics.cs` passed the mask check and the total-order throw check).
4. Reduce. `Dot`, `Length`, `LengthSquared`, `Distance` and `DistanceSquared` collapse the lanes. `Normalize` divides by the length and throws on a zero vector while `NormalizeOrZero` returns zero. **Verified** (`Brutal.Numerics/Vector/float3/float3.math-metric.gen.cs`, `Dot`, `Length`, `Normalize`, `NormalizeOrZero`, `samples/Docs/DocsNumerics.cs` printed `Normalize(3,4,0)=<0.6, 0.8, 0> length=1` and caught the zero-vector throw).
5. Position in space. `float4x4.CreateTranslation` and its siblings build a matrix, and `float3.Transform(point, matrix)` applies it as a row-vector product. `floatQuat.CreateFromAxisAngle` builds a rotation and `float3.Transform(point, quat)` applies it. **Verified** (`Brutal.Numerics/Matrix/float4x4/float4x4.numerics.gen.cs`, `CreateTranslation`, `Brutal.Numerics/Vector/float3/float3.math.gen.cs`, `Transform`, `samples/Docs/DocsNumerics.cs` printed `CreateTranslation(1,2,3) * (0,0,0) = <1, 2, 3>` and `Quat(UnitZ, pi/2) * UnitX = <0, 0.99999994, 0>`).
6. Convert. `Type.Pack(other, mode)` and `Type.Unpack(other, mode)` move between element types, and `VectorPack`, `MatrixPack` and `QuaternionPack` do the same over spans or single values with a delegate. `Color.Preset` holds the same colour as float, ushort and byte at once. **Verified** (`Brutal.Numerics/Vector/byte3/byte3.pack.gen.cs`, `Pack`, `Brutal.Numerics/Packing/VectorPack.cs`, `Brutal.Numerics/Color/Color.Preset.cs`, `Preset`, `samples/Docs/DocsNumerics.cs` passed the pack, unpack, `VectorPack` and `Color` checks).
7. Discard. Every vector, matrix, quaternion, plane and rect is a struct with no `IDisposable` and no finalizer, and `Color.Preset` is a readonly struct. No type here owns memory, so there is nothing to release. An `AsSpan` view is valid only while the value it views is alive. **Verified** (`Brutal.Numerics/Vector/float3/float3.gen.cs`, `public partial struct float3`, `Brutal.Numerics/Color/Color.Preset.cs`, `public readonly struct Preset`, `Brutal.Numerics/Packing/PackUtils.cs`, `public static class PackUtils`, `Brutal.Numerics/Vector/float3/float3.gen.cs`, `AsSpan` returns a span over `this`).

## Interactions

| Direction | Detail | Source |
| --- | --- | --- |
| Consumed by | `Brutal.Maths` imports `Brutal.Numerics` and returns `float2`, `float3`, `double2` and `double3` from its extensions. | **Verified** (`Brutal.Maths/RandomExtensions.cs`, `using Brutal.Numerics`, `NextSinglePointInCircle`) |
| Consumed by | `Brutal.Gli` passes an `int3` extent to texture creation. | **Verified** (`Brutal.Gli/Gli.cs`, `int3 extent`, `using Brutal.Numerics`) |
| Consumed by | `Brutal.OpenGl` takes and returns `float4` and `float2` values in its clear and vertex-attribute methods. | **Verified** (`Brutal.OpenGl/OpenGl.cs`, `ClearColor(float4)`, `VertexAttributeFloat(uint, float2)`) |
| Consumed by | `Brutal.Box2D` stores a `float2` position in its transform struct. The rotation in that struct is a pair of scalars, not a vector. | **Verified** (`Brutal.Box2D/Structs.cs`, `B2Transform(float2 p, B2Rot q)`, `B2Rot(float sine, float cosine)`) |
| Consumes | Nothing. No file in `Brutal.Numerics/` has a `using Brutal.*` directive. | **Verified** (`grep -rn '^using Brutal' Brutal.Numerics` returns no matches, `Brutal.Numerics/GlobalUsings.cs` lists only `System.*` namespaces) |

`Brutal.Maths` has one public type, so `RandomExtensions` is documented in the [numerics API page](../api/numerics.md). The pages for the consuming subsystems are not written yet, except [core](core.md), which sits below both libraries.

## Related pages

- [numerics API](../api/numerics.md)
- [Core](core.md)

## Constraints and gotchas

- Translation lives in the fourth row of `float4x4`. `vector * matrix` applies it and `matrix * vector` does not, so use `float3.Transform(point, matrix)` or the row-vector form for points. **Verified** (`Brutal.Numerics/Matrix/IMatrix.cs`, the `operator *(TSelf, TVector4)` doc comment, `samples/Docs/DocsNumerics.cs` printed `translation * (0,0,0,1) = <0, 0, 0, 1>` for the column product and `CreateTranslation(1,2,3) * (0,0,0) = <1, 2, 3>` for the point transform).
- Matrix multiplication applies the left operand first. `quarterTurn * translation` rotates and then translates. **Verified** (`Brutal.Numerics/Matrix/float4x4/float4x4.operators.gen.cs`, `operator *(float4x4, float4x4)`, `samples/Docs/DocsNumerics.cs` printed `rotation*translation of UnitX = <0.99999994, 3, 3>` and passed the composition check).
- `float3.Normalize` throws `DivideByZeroException` for a zero vector. Use `NormalizeOrZero` when a zero input is possible. **Verified** (`Brutal.Numerics/Vector/float3/float3.math-metric.gen.cs`, `Normalize`, `NormalizeOrZero`, `samples/Docs/DocsNumerics.cs` caught the throw).
- The relational operators return masks, not `bool`. `float3 < float3` is `bool3`, so a plain `if` needs `.All` or `.Any`. **Verified** (`Brutal.Numerics/Vector/float3/float3.numerics.gen.cs`, `operator <`, `Brutal.Numerics/Vector/bool3/bool3.math.gen.cs`, `All`, `Any`).
- A generic constraint on `IComparisonOperators<T, T, bool>` reaches the explicit scalar operators, which throw `NotSupportedException` with the message `has no total order`. **Verified** (`Brutal.Numerics/Vector/float3/float3.numerics.gen.cs`, the four explicit bodies, `samples/Docs/DocsNumerics.cs` passed the throw check).
- The default `Pack` mode is `Truncate`, so `byte3.Pack(new float3(0.5f, 0, 0))` stores `0` and loses the value. Pass `Pack.Float.Normalize` for 0..1 data. **Verified** (`Brutal.Numerics/Vector/byte3/byte3.pack.gen.cs`, the `Pack.Float mode = Numerics.Pack.Float.Truncate` default, `samples/Docs/DocsNumerics.cs` passed the `Truncate` check and printed `Pack(<0, 0.5, 1>, Normalize)=<0, 128, 255>`).
- `PackUtils.Float` with `Normalize` clamps to 0..1, scales by `maxValue + 1` and floors, then caps at `maxValue`; `Unpack` with `Normalize` divides by `maxValue`. `0.5f` becomes `128`, and `128` becomes `0.5019608`. `PackUtils.Double` omits both the clamp and the `+1`, so `0.5` becomes `127` for `byte`, `2.0` becomes `-2` for `sbyte`, and `Unpack.Float.Normalize` from `uint` divides by `int.MaxValue`, so `uint.MaxValue` becomes `2f`. **Verified** (`Brutal.Numerics/Packing/PackUtils.cs`, `Float.ToByte(Pack.Float.Normalize)`, `Double.ToByte(Pack.Float.Normalize)`, `UInt.ToFloat(Unpack.Float.Normalize)`, `Byte.ToFloat(Unpack.Float.Normalize)`, `samples/Docs/DocsNumerics.cs` printed the round-trip values and passed the `Double.Normalize` and `Unpack.Float` checks).
- The `Normalize` doc comment says signed values should be in `-1..1`, but `PackUtils.Float.Normalize` clamps every input to 0..1 before scaling, so a negative signed float packs as `0`; only `Unpack` reconstructs a signed range. **Verified** (`Brutal.Numerics/Packing/PackUtils.cs`, `Float.ToSByte(Pack.Float.Normalize)` uses `float.Clamp(input, 0, 1)`, `SByte.ToFloat(Unpack.Float.Normalize)` divides `-128` by `-128`, `samples/Docs/DocsNumerics.cs` passed the `Pack.Float.Normalize` check).
- `PackUtils.Double.ToFloat(double, Pack.Float)` returns `double` while `PackUtils.Double.ToFloat(Pack.Float)` returns `Func<double, float>`. An assignment to `float` from the direct call needs a cast. **Verified** (`Brutal.Numerics/Packing/PackUtils.cs`, both members, `samples/Docs/DocsNumerics.cs` printed `declared return type=System.Double`).
- `PackUtils.SByte.ToShort(Cast)` converts through `byte`, so `-1` becomes `255` rather than `-1`. **Verified** (`Brutal.Numerics/Packing/PackUtils.cs`, `SByte.ToShort(Unpack.Integer)`, `samples/Docs/DocsNumerics.cs` printed `PackUtils.SByte.ToShort(-1, Cast)=255`).
- `floatQuat.CreateFromAxisAngle` does not normalize the axis. A non-unit axis produces a non-unit rotation. **Verified** (`Brutal.Numerics/Quaternion/floatQuat/floatQuat.math.gen.cs`, `CreateFromAxisAngle`, which multiplies the raw axis components by `sin(halfAngle)`).
- `long2` to `ulong4` have no `Pack` or `Unpack` overloads, so a `long3` cannot be converted to `float3` through the vector API. **Verified** (`Brutal.Numerics/Vector/long3/` and `Brutal.Numerics/Vector/ulong3/` contain no `*.pack.gen.cs`).
- `byte3.HexColor` and `byte4.HexColor` take either a `uint` or a string of exactly eight characters, `0x` plus six hex digits. The longer `0xRRGGBBAA` form named by their doc comment throws `FormatException`. **Verified** (`Brutal.Numerics/Vector/byte3/byte3.color.gen.cs`, `Hex(ReadOnlySpan<char>)`, the length check, `samples/Docs/DocsNumerics.cs` passed the eight-character and ten-character checks).
- `floatRect.AsSpan` is not a readonly member, so calling it on a readonly field or an `in` parameter returns a span over a copy and writes there are lost. `AsReadOnlySpan` is the safe view. **Verified** (`Brutal.Numerics/Rect/floatRect/floatRect.gen.cs`, the remark on `AsSpan`).
- The fourteen stub matrices keep only their rows. They expose no indexer, no operators and no `IMatrix` implementation, so they cannot be transformed or multiplied. **Verified** (`Brutal.Numerics/Matrix/Unsupported.float.cs`, every declaration, `Brutal.Numerics/Matrix/IMatrix.cs`, `IMatrix<TSelf, T>`).
- `RandomExtensions` bounds are half-open. `NextSingle(4f)` returns a value below 4, and the shape generators are anchored at the origin, so a caller that wants a centred square must add the centre. **Verified** (`Brutal.Maths/RandomExtensions.cs`, `NextSingle(float)`, `NextSinglePointInRectangle`, `samples/Docs/DocsNumerics.cs` passed the range checks).

## Minimal example

```csharp
var a = new float3(1, 2, 3);
var b = new float3(4, 5, 6);

Check(Near3(a + b, new float3(5, 7, 9)), "float3 operator + adds componentwise");
Check(Near(float3.Dot(a, b), 32f), "float3.Dot multiplies and sums the components");
Check(Near3(float3.Cross(float3.UnitX, float3.UnitY), float3.UnitZ), "float3.Cross(UnitX, UnitY) is UnitZ");
Check(Near3(float3.Normalize(new float3(3, 4, 0)), new float3(0.6f, 0.8f, 0)), "float3.Normalize divides by the length");

var translation = float4x4.CreateTranslation(1, 2, 3);
Check(Near3(float3.Transform(float3.Zero, translation), new float3(1, 2, 3)),
    "float4x4.CreateTranslation moves a point through float3.Transform");

var quarterTurn = floatQuat.CreateFromAxisAngle(float3.UnitZ, float.Pi / 2);
Check(Near3(float3.Transform(float3.UnitX, quarterTurn), float3.UnitY),
    "float3.Transform applies floatQuat.CreateFromAxisAngle");

var packed = byte3.Pack(new float3(0f, 0.5f, 1f), Pack.Float.Normalize);
Check(packed.Equals(new byte3(0, 128, 255)), "byte3.Pack(Normalize) scales 0..1 onto 0..255 with floor");

Check(new Random(20261027).NextSingle(4f) is >= 0f and < 4f,
    "RandomExtensions.NextSingle(max) stays below the maximum");
```

This is an excerpt from the compiled sample, which also covers the mask comparisons, the total-order throw, the reduction methods, all four matrix families, the `PackUtils` conversions, the `Color` conversions and the random shape generators: [`samples/Docs/DocsNumerics.cs`](../../samples/Docs/DocsNumerics.cs). It built with `dotnet build samples/Docs/DocsNumerics.cs` and ran with `dotnet run samples/Docs/DocsNumerics.cs`. **Verified** (run printed `all numerics checks passed (84 checks)` and exited 0).

## Inferences

None.
