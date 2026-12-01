# Brutal.Numerics API

**Namespace:** `Brutal.Numerics`, `Brutal.Maths`
**Library:** `Brutal.Numerics`, `Brutal.Maths`
**Package version:** `2026.10.2` (sample only)

**Package differences:** Pinned `Ahwoo.Brutal.Numerics@2026.10.2` and `Ahwoo.Brutal.Maths@2026.10.3`: none found.

**Verification scope:** both (source and `Ahwoo.Brutal.Numerics@2026.10.2 and Ahwoo.Brutal.Maths@2026.10.3`). Behavior confirmed by running the sample is verified against the pinned package, not against this checkout.

## Source layout

`Brutal.Numerics/` holds 381 `.cs` files. 365 of them are `*.gen.cs`, and 16 are hand-written. **Verified** (`find Brutal.Numerics -name '*.cs'` returns 381, `find Brutal.Numerics -name '*.gen.cs'` returns 365).

The hand-written files are `Color/Color.cs`, `Color/Color.Preset.cs`, `Matrix/IMatrix.cs`, `Matrix/Unsupported.double.cs`, `Matrix/Unsupported.float.cs`, `Packing/MatrixPack.cs`, `Packing/PackUtils.cs`, `Packing/QuaternionPack.cs`, `Packing/VectorPack.cs`, `Plane/IPlane.cs`, `Quaternion/IQuaternion.cs`, `StringHelpers.cs`, `Vector/IVector.cs`, `Vector/NumberConversion.cs`, `VectorShuffle2.cs`, and `GlobalUsings.cs`. **Verified** (directory listing of `Brutal.Numerics/**`).

Three of those files declare `internal` types, so the generated index does not list them: `StringHelpers`, `NumberConversion`, and `VectorShuffle2`. **Verified** (`Brutal.Numerics/StringHelpers.cs`, `internal static class StringHelpers`, `Brutal.Numerics/Vector/NumberConversion.cs`, `internal static class NumberConversion`, `Brutal.Numerics/VectorShuffle2.cs`, `internal static class VectorShuffle2`).

`Brutal.Maths/` holds one file, `RandomExtensions.cs`, which declares the public static class `RandomExtensions`. **Verified** (`Brutal.Maths/` listing).

`Ahwoo.Brutal.Maths@2026.10.3` restores and declares a dependency on `Ahwoo.BRUTAL.Numerics` version `2026.10.2`. `Ahwoo.Brutal.Numerics@2026.10.2` declares dependencies on `Ahwoo.BRUTAL.Core`, `CommunityToolkit.HighPerformance` and `Microsoft.Extensions.Logging`. **Verified** (restored `ahwoo.brutal.maths.2026.10.3.nuspec`, restored `ahwoo.brutal.numerics.2026.10.2.nuspec`, `dotnet build samples/Docs/DocsNumerics.cs` restored both packages).

## Family rule

The library repeats the same generated surface across scalar element types and widths, so this page documents each family once instead of documenting every struct.

| Unit | Members | Why grouped |
| --- | --- | --- |
| Vector family | The three structs of one element type, for example `float2`, `float3`, `float4` | All three share one generated member set. The width is what differs. |
| Matrix family | One struct, for example `float4x4` or `float3x2` | Each pair of dimensions has its own factory set. |
| Quaternion, plane, rect family | The float struct and its double counterpart | The double struct is the float struct with the component type substituted. |

Eleven vector families cover 33 structs. One table below lists the members that all of them share, and each family entry states only what differs. Four matrix structs are complete (`float4x4`, `float3x2`, `double4x4`, `double3x2`) and the other fourteen dimension pairs are hand-written stubs. The generated index carries the complete list of 106 type declarations, and the enum appendix carries every enum member.

## Hand-written types

### Namespace `Brutal.Numerics`

#### `Color`

```csharp
public static partial class Color
{
    public static readonly Preset Black;
    public static readonly Preset White;
    public static readonly Preset Gray;
    public static readonly Preset Clear;
    public static readonly Preset Red;
    public static readonly Preset Green;
    public static readonly Preset Blue;
    public static readonly Preset Cyan;
    public static readonly Preset Magenta;
    public static readonly Preset Yellow;
}
```

- **Returns:** each field is a `Color.Preset`, not a vector. A field converts implicitly to `byte3`, `byte4`, `ushort3`, `ushort4`, `float3` or `float4`.
- **Behavior:** `Red` is `byte3.HexColor(0xFF0000)`, `Gray` is `float3.Grayscale(0.5f)`, and `Clear` is `byte4.HexColor(0x000000000)`. The class is split across two files, and it declares nothing but these ten fields. **Verified** (`Brutal.Numerics/Color/Color.cs`, `Color`, `samples/Docs/DocsNumerics.cs` printed `Color.Red => byte3=<255, 0, 0> hex=0xFF0000 float4=<1, 0, 0, 1>` and `Color.Gray => byte4=<128, 128, 128, 255> float4=<0.5, 0.5, 0.5, 1>`).
- **Verified** (`Brutal.Numerics/Color/Color.cs`, `Color.Red`, `Color.Gray`, `Color.Clear`).

#### `Color.Preset`

```csharp
[StructLayout(LayoutKind.Explicit)]
public readonly struct Preset
{
    public Preset(float4 color);

    [FieldOffset(0)] public readonly float4 AsFloat4;
    [FieldOffset(0)] public readonly float3 AsFloat3;
    [FieldOffset(16)] public readonly ushort4 AsUShort4;
    [FieldOffset(16)] public readonly ushort3 AsUShort3;
    [FieldOffset(24)] public readonly byte4 AsByte4;
    [FieldOffset(24)] public readonly byte3 AsByte3;

    public static implicit operator byte3(in Preset preset);
    public static implicit operator byte4(in Preset preset);
    public static implicit operator ushort3(in Preset preset);
    public static implicit operator ushort4(in Preset preset);
    public static implicit operator float3(in Preset preset);
    public static implicit operator float4(in Preset preset);
    public static implicit operator Preset(in float4 vector);
    public static implicit operator Preset(in float3 vector);
    public static implicit operator Preset(in byte3 vector);
    public static implicit operator Preset(in byte4 vector);
    public static implicit operator Preset(in ushort3 vector);
    public static implicit operator Preset(in ushort4 vector);
}
```

- **Parameters:** the constructor takes a `float4` in the 0..1 range. It stores that value and derives the 16-bit and 8-bit forms with `Pack.Float.Normalize`.
- **Returns:** every conversion returns the stored view for that layout. `float3` and `byte3` and `ushort3` read the first three channels, so alpha is dropped.
- **Behavior:** explicit layout over 28 bytes: 16 bytes of `float`, 8 bytes of `ushort`, then 4 bytes of `byte`. The 3-wide views start at the same offsets as the 4-wide views, so a conversion to `float3`, `byte3` or `ushort3` reads the first three channels and drops the fourth. A `byte3` converts alpha `255` on the way in, and a `float3` converts alpha `1`. **Verified** (`Brutal.Numerics/Color/Color.Preset.cs`, `Preset`, `samples/Docs/DocsNumerics.cs` printed `Unsafe.SizeOf<Color.Preset>() == 28` and the two `Color` conversions).
- **Threading or ordering:** none. The struct is immutable and readonly.
- **Verified** (`Brutal.Numerics/Color/Color.Preset.cs`, `Preset(float4)`, the twelve conversion operators).

#### `IComponentTuple`, `IComponentTuple<T>`, `IComponentTuple<TSelf, T>`

```csharp
public interface IComponentTuple
{
    static abstract int ComponentSize { get; }
    static abstract int ComponentCount { get; }
}

public interface IComponentTuple<T> : IComponentTuple
{
    T this[int index] { get; set; }
    Span<T> AsSpan();
    ReadOnlySpan<T> AsReadOnlySpan();
    void CopyTo(Span<T> destination);
    bool TryCopyTo(Span<T> destination);
}

public interface IComponentTuple<TSelf, T> : IComponentTuple<T>, IEquatable<TSelf>, IFormattable
    where TSelf : IComponentTuple<TSelf, T>
{
    static abstract TSelf Create(ReadOnlySpan<T> span);
}
```

- **Returns:** `AsSpan` returns a writable view over the components. `AsReadOnlySpan` returns a read-only view.
- **Behavior:** three rungs of one contract. The non-generic rung answers shape without naming a component type. The second adds indexing, spans and copying. The third adds construction from a span, equality and formatting. The index lists the type once per arity. **Verified** (`Brutal.Numerics/Vector/IVector.cs`, all three declarations).
- **Exceptions:** the indexer throws `ArgumentOutOfRangeException` outside `0..ComponentCount-1`, `CopyTo` throws `ArgumentException` when the destination is too short. Both are declared by the interface, and the generated structs implement the indexer. **Verified** (`Brutal.Numerics/Vector/IVector.cs`, `IComponentTuple<T>`, `Brutal.Numerics/Vector/float3/float3.gen.cs`, `this[int]`).

#### `IVector`, `IVector2`, `IVector3`, `IVector4`

```csharp
public interface IVector<TSelf, T> : IComponentTuple<TSelf, T>, IEqualityOperators<TSelf, TSelf, bool>
    where TSelf : IVector<TSelf, T>
{
    static abstract TSelf Zero { get; }
    static abstract TSelf One { get; }
    static abstract bool operator ==(TSelf left, TSelf right);
    static abstract bool operator !=(TSelf left, TSelf right);
}

public interface IVector2<TSelf, T> : IVector<TSelf, T> where TSelf : IVector2<TSelf, T>
{
    static abstract TSelf UnitX { get; }
    static abstract TSelf UnitY { get; }
}

public interface IVector3<TSelf, T> : IVector<TSelf, T> where TSelf : IVector3<TSelf, T>
{
    static abstract TSelf UnitX { get; }
    static abstract TSelf UnitY { get; }
    static abstract TSelf UnitZ { get; }
}

public interface IVector4<TSelf, T> : IVector<TSelf, T> where TSelf : IVector4<TSelf, T>
{
    static abstract TSelf UnitX { get; }
    static abstract TSelf UnitY { get; }
    static abstract TSelf UnitZ { get; }
    static abstract TSelf UnitW { get; }
}
```

- **Behavior:** `IVector` adds the zero and one vectors and the equality pair to the component-tuple shape. The width interfaces add the basis vectors. A concrete vector declares the width interface and inherits the rest.
- **Verified** (`Brutal.Numerics/Vector/IVector.cs`, the four declarations, `Brutal.Numerics/Vector/float3/float3.gen.cs`, `public partial struct float3 : IVector3<float3, float>`).

#### `INumericVector`, `IBooleanVector`, `IIntegerVector`, `ISignedIntegerVector`, `IFloatingVector`

```csharp
public interface INumericVector<TSelf, in T>
{
    static abstract TSelf operator +(TSelf left, TSelf right);
    static abstract TSelf operator -(TSelf left, TSelf right);
    static abstract TSelf operator *(TSelf left, TSelf right);
    static abstract TSelf operator /(TSelf left, TSelf right);
    static abstract TSelf operator *(TSelf left, T right);
    static abstract TSelf operator /(TSelf value1, T value2);
    static abstract TSelf operator *(T left, TSelf right);
    static abstract TSelf operator -(TSelf value);
}

public interface IBooleanVector<TSelf, T> : IVector<TSelf, T> where TSelf : IBooleanVector<TSelf, T>
{
    static abstract TSelf operator |(TSelf a, TSelf b);
    static abstract TSelf operator &(TSelf a, TSelf b);
    bool Any { get; }
    bool All { get; }
}

public interface IIntegerVector<TSelf, T, TResult, TRoot>
    : INumericVector<TSelf, T>, IDotProduct<TSelf, TResult>, IMagnitude<TSelf, TRoot>, IDistance<TSelf, TResult, TRoot>
{
    static abstract TSelf PopCount(TSelf value);
    static abstract TSelf LeadingZeroCount(TSelf value);
    static abstract TSelf TrailingZeroCount(TSelf value);
    static abstract TSelf RotateLeft(TSelf value, int rotateAmount);
    static abstract TSelf RotateRight(TSelf value, int rotateAmount);
}

public interface ISignedIntegerVector<TSelf, T, TResult, TRoot> : IIntegerVector<TSelf, T, TResult, TRoot>
{
    static abstract TSelf Abs(TSelf value);
}

public interface IFloatingVector<TSelf, T> : INumericVector<TSelf, T>
{
    static abstract TSelf Reflect(TSelf vector, TSelf normal);
    static abstract TSelf Normalize(TSelf value);
    static abstract TSelf NormalizeOrZero(TSelf value);
    static abstract TSelf Min(TSelf a, TSelf b);
    static abstract TSelf Max(TSelf a, TSelf b);
    static abstract TSelf Clamp(TSelf value, TSelf min, TSelf max);
    static abstract TSelf Lerp(TSelf a, TSelf b, T t);
    static abstract TSelf Abs(TSelf value);
    static abstract TSelf SquareRoot(TSelf value);
    static abstract TSelf Add(TSelf left, TSelf right);
    static abstract TSelf Subtract(TSelf left, TSelf right);
    static abstract TSelf Multiply(TSelf left, TSelf right);
    static abstract TSelf Multiply(TSelf left, T right);
    static abstract TSelf Multiply(T left, TSelf right);
    static abstract TSelf Divide(TSelf left, TSelf right);
    static abstract TSelf Divide(TSelf left, T divisor);
    static abstract TSelf Negate(TSelf value);
}
```

- **Behavior:** the arithmetic contracts are split by what the element type can do, not by width. The `TResult` and `TRoot` parameters carry reductions that widen, so `int3.LengthSquared()` returns `int` while `int3.Length()` returns `float`. **Verified** (`Brutal.Numerics/Vector/IVector.cs`, `IIntegerVector<TSelf, T, TResult, TRoot>`, `Brutal.Numerics/Vector/int3/int3.math-metric.gen.cs`, `Length`, `LengthSquared`).
- **Verified** (`Brutal.Numerics/Vector/IVector.cs`, all five declarations).

#### `IFloatingVector2`, `IFloatingVector3`, `IFloatingVector4`

```csharp
public interface IFloatingVector2<TSelf, TComponent, TQuaternion, TMatrix3x2, TMatrix4x4>
    : IFloatingVector<TSelf, TComponent>
{ /* Transform and TransformNormal overloads */ }

public interface IFloatingVector3<TSelf, TComponent, TVector2, TQuaternion, TMatrix3x2, TMatrix4x4>
    : IFloatingVector<TSelf, TComponent>
{ /* Multiply(vector, matrix3x2), Transform and TransformNormal */ }

public interface IFloatingVector4<TSelf, TComponent, TVector2, TVector3, TQuaternion, TMatrix4x4>
    : IFloatingVector<TSelf, TComponent>
{ /* Multiply and Transform overloads for float, float2 and float3 inputs */ }
```

- **Behavior:** the cross-type axis. Each width names the matrix and quaternion types it transforms with, so generic code can transform without naming the concrete matrix. **Verified** (`Brutal.Numerics/Vector/IVector.cs`, the three declarations, `Brutal.Numerics/Vector/float4/float4.math.gen.cs`, the `Transform` overloads).

#### `IDotProduct`, `IMagnitude`, `IDistance`, `ICrossProduct`, `IComponentwiseComparison`

```csharp
public interface IDotProduct<TSelf, TResult> where TSelf : IDotProduct<TSelf, TResult>
{
    static abstract TResult Dot(TSelf a, TSelf b);
    TResult LengthSquared();
}

public interface IMagnitude<TSelf, TRoot> where TSelf : IMagnitude<TSelf, TRoot>
{
    TRoot Length();
}

public interface IDistance<TSelf, TSquared, TRoot> where TSelf : IDistance<TSelf, TSquared, TRoot>
{
    static abstract TRoot Distance(TSelf a, TSelf b);
    static abstract TSquared DistanceSquared(TSelf a, TSelf b);
}

public interface ICrossProduct<TSelf>
{
    static abstract TSelf Cross(TSelf left, TSelf right);
}

public interface IComponentwiseComparison<TSelf, TMask> : IComparisonOperators<TSelf, TSelf, bool>
    where TSelf : IComponentwiseComparison<TSelf, TMask>
{
    static abstract TMask operator <(TSelf a, TSelf b);
    static abstract TMask operator <=(TSelf a, TSelf b);
    static abstract TMask operator >(TSelf a, TSelf b);
    static abstract TMask operator >=(TSelf a, TSelf b);
}
```

- **Behavior:** reductions are separate interfaces because their presence differs by family. A quaternion has `Dot` and `Length` and deliberately has no `Distance`. `IComponentwiseComparison` returns a mask from each relational operator, and it inherits `IComparisonOperators` so its mask operators hide the scalar pair. The scalar pair that `INumber<T>` requires is an explicit implementation that throws. **Verified** (`Brutal.Numerics/Vector/IVector.cs`, all five declarations, `Brutal.Numerics/Quaternion/IQuaternion.cs`, `IQuaternion<TSelf, T>` has no `IDistance`, `Brutal.Numerics/Vector/float3/float3.numerics.gen.cs`, the four `IComparisonOperators<float3, float3, bool>` bodies).
- **Exceptions:** the explicit total-order operators throw `NotSupportedException`. **Verified** (`Brutal.Numerics/Vector/float3/float3.numerics.gen.cs`, `IComparisonOperators<float3, float3, bool>.operator <`, `samples/Docs/DocsNumerics.cs` printed `ok: the IComparisonOperators total order throws NotSupportedException for float3`).

#### `IMatrix`, `IFloatingMatrix3x2`, `IFloatingMatrix4x4`

```csharp
public interface IMatrix<TSelf, T> : IEquatable<TSelf>, IFormattable
    where TSelf : IMatrix<TSelf, T>
{
    static abstract int ComponentSize { get; }
    static abstract int RowCount { get; }
    static abstract int ColumnCount { get; }
    T this[int row, int column] { get; set; }
    static abstract TSelf Identity { get; }
    bool IsIdentity { get; }
    static abstract TSelf Create(ReadOnlySpan<T> span);
    Span<T> AsSpan();
    ReadOnlySpan<T> AsReadOnlySpan();
}

public interface IFloatingMatrix3x2<TSelf, TComponent, TVector2, TVector3>
    : IMatrix<TSelf, TComponent>, IMultiplyOperators<TSelf, TVector2, TVector3>
{
    static abstract TVector3 Multiply(TSelf matrix, TVector2 vector);
    TVector2 Translation { get; }
    TComponent GetDeterminant();
    static abstract bool Invert(TSelf matrix, out TSelf result);
    static abstract TSelf CreateRotation(TComponent radians);
    static abstract TSelf CreateSkew(TComponent radiansX, TComponent radiansY);
    static abstract TSelf CreateSkew(TComponent radiansX, TComponent radiansY, TVector2 centerPoint);
}

public interface IFloatingMatrix4x4<TSelf, TComponent, TVector3, TVector4, TQuaternion>
    : IMatrix<TSelf, TComponent>
{ /* Translation, the operators, Lerp, Transpose, Transform, Invert, Decompose, and the Create* factories */ }
```

- **Behavior:** `IMatrix` is shape and element access. `IFloatingMatrix3x2` adds the 2D affine factories. `IFloatingMatrix4x4` adds the full 4x4 factory set and the operators. `CreateReflection` and `CreateShadow` are absent from the 4x4 interface because they take a plane and no plane interface is wired into it. **Verified** (`Brutal.Numerics/Matrix/IMatrix.cs`, all three declarations and the doc comment on `IFloatingMatrix4x4`).
- **Returns:** `matrix * vector` multiplies each row by the column vector, so the W-row translation is not applied. Transform points with `vector * matrix`, which is the row-vector product. **Verified** (`Brutal.Numerics/Matrix/IMatrix.cs`, the doc comment on `operator *(TSelf, TVector4)`, `Brutal.Numerics/Matrix/float4x4/float4x4.numerics.gen.cs`, `Multiply(float4x4, float4)`, `samples/Docs/DocsNumerics.cs` printed `translation * (0,0,0,1) = <0, 0, 0, 1>` and `CreateTranslation(1,2,3) * (0,0,0,0)` transformed to `<1, 2, 3>` through `float3.Transform`).

#### `IQuaternion`, `IQuaternionFactories`

```csharp
public interface IQuaternion<TSelf, T> : IComponentTuple<TSelf, T>, IDotProduct<TSelf, T>, IMagnitude<TSelf, T>
    where TSelf : IQuaternion<TSelf, T>
{
    static abstract TSelf Zero { get; }
    static abstract TSelf Identity { get; }
    bool IsIdentity { get; }
    static abstract TSelf Add(TSelf left, TSelf right);
    static abstract TSelf Subtract(TSelf left, TSelf right);
    static abstract TSelf Multiply(TSelf left, TSelf right);
    static abstract TSelf Multiply(TSelf left, T right);
    static abstract TSelf Negate(TSelf value);
    static abstract TSelf Concatenate(TSelf first, TSelf second);
    static abstract TSelf Conjugate(TSelf value);
    static abstract TSelf Inverse(TSelf value);
    static abstract TSelf Normalize(TSelf value);
    static abstract TSelf NormalizeOrZero(TSelf value);
    static abstract TSelf Lerp(TSelf a, TSelf b, T t);
    static abstract TSelf Slerp(TSelf a, TSelf b, T t);
}

public interface IQuaternionFactories<TSelf, T, TVector3, TMatrix4x4>
    where TSelf : IQuaternionFactories<TSelf, T, TVector3, TMatrix4x4>
{
    static abstract TSelf CreateFromAxisAngle(TVector3 axis, T angle);
    static abstract TSelf CreateFromYawPitchRoll(T yaw, T pitch, T roll);
    static abstract TSelf CreateFromRotationMatrix(TMatrix4x4 matrix);
}
```

- **Behavior:** `IQuaternion` is the algebra and deliberately omits `IDistance`. The three named constructors are split into `IQuaternionFactories` so callers that only need the algebra do not name the axis and matrix types. **Verified** (`Brutal.Numerics/Quaternion/IQuaternion.cs`, both declarations and the file comments).

#### `IPlane`

```csharp
public interface IPlane<TSelf, TVectorType, T> : IEquatable<TSelf>, IFormattable
    where TSelf : IPlane<TSelf, TVectorType, T>
{
    TVectorType Normal { get; }
    T D { get; }
    static abstract TSelf Create(ReadOnlySpan<T> span);
}
```

- **Behavior:** normal and distance, plus construction from a four-element span ordered `x, y, z, d`. **Verified** (`Brutal.Numerics/Plane/IPlane.cs`, `IPlane<TSelf, TVectorType, T>`, `Brutal.Numerics/Plane/floatPlane/floatPlane.gen.cs`, `floatPlane(ReadOnlySpan<float>)`).

#### `Pack`, `Unpack`, `PackModes`

```csharp
public static class PackModes
{
    public const int Cast = 0;
    public const int Clamp = 1;
    public const int Normalize = 2;
    public const int Round = 3;
    public const int Floor = 4;
}

public static class Pack
{
    public enum Float { Truncate, Clamp, Normalize, Round, Floor }
    public enum Integer { Cast, Clamp, Scale }
    public enum IntegerMixed { Cast, Clamp }
}

public static class Unpack
{
    public enum Float { Cast, Normalize }
    public enum Integer { Cast, Scale }
    public enum IntegerMixed { Cast }
}
```

- **Parameters:** each enum member aliases one `PackModes` constant, so the values are `0`, `1`, `2`, `3` and `4` in the order the appendix lists them.
- **Returns:** `Unpack.Float` selects integer-to-float or integer-to-double; `Unpack.Integer` and `Unpack.IntegerMixed` select integer-to-integer. `Pack.Float` selects float-to-integer, double-to-integer, and the single double-to-float conversion; `Pack.Integer` and `Pack.IntegerMixed` select integer-to-integer.
- **Behavior:** every enum member is a value alias for one `PackModes` constant, and the generated `Pack`/`Unpack` overloads pass that integer to `PackUtils`. The conversion that actually runs is therefore fixed by the value, not by the enum name.

| Value | Members across `Pack`/`Unpack` | Conversion actually performed | Sample assertion |
| --- | --- | --- | --- |
| `0` | `Pack.Float.Truncate`, `Pack.Integer.Cast`, `Pack.IntegerMixed.Cast`, `Unpack.Float.Cast`, `Unpack.Integer.Cast`, `Unpack.IntegerMixed.Cast` | C# cast only, with no range check, so out-of-range values wrap modulo the target width. `Float.ToByte(257f)` is `1`, `Float.ToByte(-1f)` is `255`, `Float.ToSByte(255f)` is `-1`, `UShort.ToShort(65535, Cast)` is `-1`. Floating targets (`Unpack.Float.Cast`) are the identity. | `Cast/Truncate wraps modulo the target width instead of clamping` |
| `1` | `Pack.Float.Clamp`, `Pack.Integer.Clamp`, `Pack.IntegerMixed.Clamp` | Saturates at the target type's `MinValue`/`MaxValue` before the cast. `Float.ToByte(300f)` is `255`, `Float.ToByte(-5f)` is `0`, `Float.ToSByte(300f)` is `127`, `UShort.ToSByte(200)` is `127`. | `Clamp saturates at the target minimum and maximum` |
| `2` | `Pack.Float.Normalize`, `Pack.Integer.Scale`, `Unpack.Float.Normalize`, `Unpack.Integer.Scale` | `Pack.Float.Normalize` clamps to 0..1, multiplies by `maxValue + 1` and floors, then caps at `maxValue`: `0.5f` becomes `128` for `byte`, `32768` for `ushort`, `2147483648` for `uint`, and `1f` becomes `255` for `byte`, `32768` for `ushort` and `127` for `sbyte`. `PackUtils.Double` multiplies by `maxValue` with no clamp and no `+1` (`0.5` becomes `127` for `byte`, `1073741823` for `int`); its only floating target, `Double.ToFloat`, treats `Truncate` and `Normalize` as a plain cast. `Pack.Integer.Scale` maps the source range onto the target range with `float.Round` (banker's rounding): `Int.ToByte(int.MaxValue)` is `255`, `UInt.ToUShort(uint.MaxValue)` is `65535`. `Unpack` divides by the source maximum: `Byte.ToFloat(255)` is `1`, `Short.ToFloat(32767)` is `1`, `Int.ToDouble(int.MaxValue)` is `1`, while `UInt.ToFloat(uint.MaxValue)` is `2` because it divides by `int.MaxValue`. | `Pack.Float.Normalize ...`, `Double.Normalize ...`, `Pack.Integer.Scale ...`, `Unpack.Float ...`, `Unpack.Integer.Scale ...` |
| `3` | `Pack.Float.Round` | `float.Round` (or `double.Round`) of the value clamped to the target range, then the cast. Halfway values use banker's rounding: `2.5f` becomes `2`, `3.5f` becomes `4`, `-2.5f` becomes `-2`. | `Round matches MathF.Round before the cast, including banker's rounding` |
| `4` | `Pack.Float.Floor` | `float.Floor` (or `double.Floor`) of the value clamped to the target range, then the cast: `2.9f` becomes `2`, `-2.1f` becomes `-3`. | `Floor matches MathF.Floor before the cast` |

Which mode a `PackUtils` method accepts is fixed per source and target class; only the listed methods exist, and an unlisted mode throws `ArgumentOutOfRangeException`.

| Source class | `Pack.Float` methods | `Pack.Integer` methods | `Pack.IntegerMixed` methods | `Unpack.Float` methods | `Unpack.Integer` methods | `Unpack.IntegerMixed` methods |
| --- | --- | --- | --- | --- | --- | --- |
| `SByte` | none | none | none | `ToFloat`, `ToDouble` (`Cast`, `Normalize`) | `ToShort`, `ToInt` (`Cast`, `Scale`) | `ToByte`, `ToUShort`, `ToUInt` (`Cast`) |
| `Byte` | none | none | `ToSByte` (`Cast`, `Clamp`) | `ToFloat`, `ToDouble` (`Cast`, `Normalize`) | `ToUShort`, `ToUInt` (`Cast`, `Scale`) | `ToShort`, `ToInt` (`Cast`) |
| `Short` | none | `ToSByte` (`Cast`, `Clamp`, `Scale`) | `ToByte` (`Cast`, `Clamp`) | `ToFloat`, `ToDouble` (`Cast`, `Normalize`) | `ToInt` (`Cast`, `Scale`) | `ToUShort`, `ToUInt` (`Cast`) |
| `UShort` | none | `ToByte` (`Cast`, `Clamp`, `Scale`) | `ToSByte`, `ToShort` (`Cast`, `Clamp`) | `ToFloat`, `ToDouble` (`Cast`, `Normalize`) | `ToUInt` (`Cast`, `Scale`) | `ToInt` (`Cast`) |
| `Int` | none | `ToSByte`, `ToShort` (`Cast`, `Clamp`, `Scale`) | `ToByte`, `ToUShort` (`Cast`, `Clamp`) | `ToFloat`, `ToDouble` (`Cast`, `Normalize`) | none | `ToUInt` (`Cast`) |
| `UInt` | none | `ToByte`, `ToUShort` (`Cast`, `Clamp`, `Scale`) | `ToSByte`, `ToShort`, `ToInt` (`Cast`, `Clamp`) | `ToFloat`, `ToDouble` (`Cast`, `Normalize`) | none | none |
| `Float` | `ToSByte`, `ToByte`, `ToShort`, `ToUShort`, `ToInt`, `ToUInt` (`Truncate`, `Clamp`, `Normalize`, `Round`, `Floor`) | none | none | `ToDouble` (`Cast`) | none | none |
| `Double` | `ToSByte`, `ToByte`, `ToShort`, `ToUShort`, `ToInt`, `ToUInt` (`Truncate`, `Clamp`, `Normalize`, `Round`, `Floor`), `ToFloat` (same five, returns `double`) | none | none | none | none | none |

`Pack.IntegerMixed` and `Unpack.IntegerMixed` cover the conversions that change signedness or cross a width where only `Cast`/`Clamp` are meaningful; they never offer `Scale`/`Normalize`. **Verified** (`Brutal.Numerics/Packing/PackUtils.cs`, all eight nested classes and every mode switch, `samples/Docs/DocsNumerics.cs` passed the seventeen mode-table checks and printed `Cast wrap: ...`, `Clamp: ...`, `Round: ...`, `Floor: ...`, `Normalize pack: ...`, `Unpack float: ...` and `Unpack mixed Cast: ...`).

- **Known discrepancy:** the `Normalize`/`Scale` formulas for an `int` target multiply by `(long)int.MaxValue + 1` or by `int.MaxValue` in `float`, so a maximal source produces `2147483648f`. The `float.Min(int.MaxValue, ...)` cap also evaluates to `2147483648f`, so the final `(int)` cast is out of range instead of landing on `int.MaxValue`. The `byte`, `ushort`, `sbyte` and `short` targets stay in range. The sample asserts the in-range targets and deliberately does not assert the `int` boundary. **Verified** (`Brutal.Numerics/Packing/PackUtils.cs`, `Float.ToInt` uses `(long)int.MaxValue + 1` and `(int)float.Min(int.MaxValue, ...)`, `Short.ToInt` uses `int.MaxValue`, `Int.ToSByte` uses a representable `sbyte` range).
- **Verified** (`Brutal.Numerics/Packing/PackUtils.cs`, the three declarations, `docs/api/numerics.enums.md` for every member and value).

#### `PackUtils`

```csharp
public static class PackUtils
{
    public static class SByte { /* ToByte, ToShort, ToUShort, ToInt, ToUInt, ToFloat, ToDouble */ }
    public static class Byte { /* ToSByte, ToShort, ToUShort, ToInt, ToUInt, ToFloat, ToDouble */ }
    public static class Short { /* ToSByte, ToByte, ToUShort, ToInt, ToUInt, ToFloat, ToDouble */ }
    public static class UShort { /* ToSByte, ToByte, ToShort, ToInt, ToUInt, ToFloat, ToDouble */ }
    public static class Int { /* ToSByte, ToByte, ToShort, ToUShort, ToUInt, ToFloat, ToDouble */ }
    public static class UInt { /* ToSByte, ToByte, ToShort, ToUShort, ToInt, ToFloat, ToDouble */ }
    public static class Float { /* ToSByte, ToByte, ToShort, ToUShort, ToInt, ToUInt, ToDouble */ }
    public static class Double { /* ToSByte, ToByte, ToShort, ToUShort, ToInt, ToUInt, ToFloat */ }
}
```

- **Parameters:** each target pair is a factory `Func<TSource, TTarget> ToX(mode)` and a direct call `TTarget ToX(TSource value, mode)`. The factory selects the conversion once, the direct call runs it once.
- **Returns:** the direct call returns the converted value. The factory returns a delegate that does the same conversion.
- **Behavior:** eight nested classes, one per source type, each with one method per other numeric type. Every method switches on the mode value and throws `ArgumentOutOfRangeException` for a mode it does not implement. The `Float` and `Double` classes implement `Normalize` differently: the `Float` methods clamp the input to 0..1 before scaling, the `Double` methods multiply without the clamp. **Verified** (`Brutal.Numerics/Packing/PackUtils.cs`, `Float.ToSByte(Pack.Float)`, `Double.ToSByte(Pack.Float)`, `samples/Docs/DocsNumerics.cs` printed `Float.ToSByte(2, Normalize)=127 Double.ToSByte(2, Normalize)=-2`).
- **Exceptions:** `ArgumentOutOfRangeException` for an unsupported mode. **Verified** (`Brutal.Numerics/Packing/PackUtils.cs`, the default arms, for example `SByte.ToByte(Unpack.IntegerMixed)`).
- **Known discrepancy:** the direct call `Double.ToFloat(double value, Pack.Float mode)` declares a return type of `double`, while its factory returns `Func<double, float>`. The value is unchanged, but an assignment to a `float` from the direct call needs a cast. **Verified** (`Brutal.Numerics/Packing/PackUtils.cs`, `Double.ToFloat(double, Pack.Float)` and `Double.ToFloat(Pack.Float)`, `samples/Docs/DocsNumerics.cs` printed `Double.ToFloat(0.25, Normalize)=0.25 declared return type=System.Double`).

#### `VectorPack`, `MatrixPack`, `QuaternionPack`

```csharp
public static class VectorPack
{
    public static void Pack<TSourceType, TSourceVector, TDestinationElement, TDestinationVector>(
        ReadOnlySpan<TSourceVector> source,
        Span<TDestinationVector> destination,
        Func<TSourceType, TDestinationElement> elementConverter)
        where TSourceVector : unmanaged, IVector<TSourceVector, TSourceType>
        where TDestinationVector : unmanaged, IVector<TDestinationVector, TDestinationElement>;

    public static void Pack<TSourceType, TSourceVector, TDestinationType, TDestinationVector>(
        in TSourceVector source,
        out TDestinationVector destination,
        Func<TSourceType, TDestinationType> elementConverter);
}

public static class MatrixPack
{
    // The same two shapes over IMatrix<TSelf, T>, checking RowCount and ColumnCount.
}

public static class QuaternionPack
{
    // The same two shapes over IQuaternion<TSelf, T>, checking ComponentCount.
}
```

- **Parameters:** the span overload takes a source span, a destination span and a per-element delegate. The value overload takes a source value, an `out` destination and the same delegate.
- **Returns:** the span overload writes into `destination`. The value overload constructs the destination with `TDestinationVector.Create` from a stack buffer.
- **Behavior:** the three classes are structural copies of one pattern over the vector, matrix and quaternion interfaces. `VectorPack` rejects a destination span that is shorter than the source and a component-count mismatch. `MatrixPack` rejects a row or column count mismatch. `QuaternionPack` rejects a smaller destination component count. The span casts come from `CommunityToolkit.HighPerformance`. **Verified** (`Brutal.Numerics/Packing/VectorPack.cs`, both `Pack` methods, `Brutal.Numerics/Packing/MatrixPack.cs`, both `Pack` methods, `Brutal.Numerics/Packing/QuaternionPack.cs`, both `Pack` methods).
- **Exceptions:** `ArgumentException` for each of the three checks above. **Verified** (`Brutal.Numerics/Packing/VectorPack.cs`, `Pack`, `Brutal.Numerics/Packing/MatrixPack.cs`, `Pack`, `Brutal.Numerics/Packing/QuaternionPack.cs`, `Pack`).
- **Verified** (`samples/Docs/DocsNumerics.cs` printed `VectorPack.Pack span -> <0, 0, 0> <255, 255, 255> single -> <0, 0.5, 1>` and both `VectorPack` checks passed).

#### `float2x2` to `double4x3` (unsupported matrix stubs)

```csharp
public struct float2x2(float2 x, float2 y) { public static readonly float2x2 Identity; public float2 X; public float2 Y; }
public struct float3x3(float3 x, float3 y, float3 z) { public static readonly float3x3 Identity; public float3 X; public float3 Y; public float3 Z; }
public struct float2x3(float2 x, float2 y, float2 z) { public float2 X; public float2 Y; public float2 Z; }
public struct float2x4(float4 x, float4 y) { public float4 X; public float4 Y; }
public struct float4x2(float2 x, float2 y, float2 z, float2 w) { public float2 X; public float2 Y; public float2 Z; public float2 W; }
public struct float3x4(float4 x, float4 y, float4 z) { public float4 X; public float4 Y; public float4 Z; }
public struct float4x3(float3 x, float3 y, float3 z, float3 w) { public float3 X; public float3 Y; public float3 Z; public float3 W; }
```

- **Behavior:** fourteen structs in two files, seven `float` and seven `double`. Each holds one row per `X`, `Y`, `Z` and `W` field and nothing else. Only `2x2` and `3x3` carry an `Identity` field. None of them implements `IMatrix` and none exposes indexing, arithmetic, equality or formatting, so no `Multiply`, `Invert` or `Transform` overload accepts them. The source comment states that they are incomplete. **Verified** (`Brutal.Numerics/Matrix/Unsupported.float.cs`, all seven declarations, `Brutal.Numerics/Matrix/Unsupported.double.cs`, all seven declarations).

| Type | Rows | Identity |
| --- | --- | --- |
| `float2x2` | `float2 X`, `float2 Y` | yes |
| `float3x3` | `float3 X`, `float3 Y`, `float3 Z` | yes |
| `float2x3` | three `float2` rows | no |
| `float2x4` | two `float4` rows | no |
| `float4x2` | four `float2` rows | no |
| `float3x4` | three `float4` rows | no |
| `float4x3` | four `float3` rows | no |
| `double2x2` | `double2 X`, `double2 Y` | yes |
| `double3x3` | `double3 X`, `double3 Y`, `double3 Z` | yes |
| `double2x3` | three `double2` rows | no |
| `double2x4` | two `double4` rows | no |
| `double4x2` | four `double2` rows | no |
| `double3x4` | three `double4` rows | no |
| `double4x3` | four `double3` rows | no |

Every one of the fourteen is **Verified** (`Brutal.Numerics/Matrix/Unsupported.float.cs` for the seven `float` types, `Brutal.Numerics/Matrix/Unsupported.double.cs` for the seven `double` types).
- **Verified** (`Brutal.Numerics/Matrix/Unsupported.float.cs`, the file comment, `Brutal.Numerics/Matrix/IMatrix.cs`, `IMatrix<TSelf, T>` is implemented by `float4x4`, `float3x2`, `double4x4` and `double3x2` only).

### Namespace `Brutal.Maths`

#### `RandomExtensions`

```csharp
public static class RandomExtensions
{
    public static float NextSingle(this Random random, float maxValue);
    public static double NextDouble(this Random random, double maxValue);
    public static float NextSingle(this Random random, float minValue, float maxValue);
    public static double NextDouble(this Random random, double minValue, double maxValue);
    public static float2 NextSinglePointInSquare(this Random random, float xySize = 1);
    public static double2 NextDoublePointInSquare(this Random random, double xySize = 1);
    public static float2 NextSinglePointInRectangle(this Random random, float xSize, float ySize);
    public static double2 NextDoublePointInRectangle(this Random random, double xSize, double ySize);
    public static float3 NextSinglePointInBox(this Random random, float xyzSize = 1);
    public static double3 NextDoublePointInBox(this Random random, double xyzSize = 1);
    public static float3 NextSinglePointInBox(this Random random, float xSize, float ySize, float zSize);
    public static double3 NextDoublePointInBox(this Random random, double xSize, double ySize, double zSize);
    public static float2 NextSinglePointInCircle(this Random random, float radius = 1);
    public static double2 NextDoublePointInCircle(this Random random, double radius = 1);
    public static float3 NextSinglePointInSphere(this Random random, float radius = 1);
    public static double3 NextDoublePointInSphere(this Random random, double radius = 1);
    public static float2 NextSingleUnit2(this Random random);
    public static double2 NextDoubleUnit2(this Random random);
    public static float3 NextSingleUnit3(this Random random);
    public static double3 NextDoubleUnit3(this Random random);
}
```

- **Parameters:** the bounds are `minValue` inclusive and `maxValue` exclusive. The shape sizes default to 1 for the square and box methods and to 1 for the circle and sphere radius.
- **Returns:** the scalar forms return a value in `[0, maxValue)` or `[minValue, maxValue)`. The shape forms return a point inside the shape, anchored at the origin. The unit forms return a vector of length 1.
- **Behavior:** every method draws from `System.Random`. The rectangle and box forms draw one scalar per axis, so the point is uniform per axis. The circle and sphere forms scale a unit direction by `sqrt(u) * radius`, where `u` is a uniform scalar and the direction comes from `NextSingleUnit2` or `NextSingleUnit3`. The unit forms use an angle for 2D and an angle pair for 3D. **Verified** (`Brutal.Maths/RandomExtensions.cs`, every method, `samples/Docs/DocsNumerics.cs` printed `NextSingle(4)=0.4900511 NextSingle(2,3)=2.3506203 PointInCircle(2)=<-1.0924561, -0.26381555>` and `NextSingleUnit3=<...> length=1`).
- **Exceptions:** `ArgumentOutOfRangeException` when `maxValue` is negative, when `minValue` is greater than `maxValue`, and when a radius is negative. The square and box sizes are not checked before they reach `NextSingle`, which throws for a negative maximum. **Verified** (`Brutal.Maths/RandomExtensions.cs`, `NextSingle(float)`, `NextSingle(float, float)`, `NextSinglePointInCircle`, `NextSinglePointInRectangle`, `samples/Docs/DocsNumerics.cs` caught the negative-maximum throw).
- **Verified** (`Brutal.Maths/RandomExtensions.cs`, the class declaration and all twenty methods, `samples/Docs/DocsNumerics.cs` passed all six `RandomExtensions` checks).

## Generated bindings

Generator: the T4 templates named in each generated file header, for example `Vector.tt`, `Vector.math.tt`, `Vector.math-metric.tt`, `Vector.numerics.tt`, `Vector.numerics-binary.tt`, `Vector.numerics-floating.tt`, `Vector.copy.tt`, `Vector.equality.tt`, `Vector.format.tt`, `Vector.swizzle.tt`, `Vector.pack.tt`, `Vector.color.tt`, `Matrix.tt`, `Matrix.access.tt`, `Matrix.equality.tt`, `Matrix.format.tt`, `Matrix.numerics.tt`, `Matrix.operators.tt`, `Matrix.pack.tt`, `Matrix.swizzle.tt`, `Quat.math.tt`, `Quat.numerics.tt`, `Plane.tt`, `Plane.numerics.tt`, and `Rect.tt`.
Native source: none. These files are C# generated from C# templates, not bindings over a native library.

Each header reads `// <auto-generated /> - edit <template> to modify`. No `.tt` file is present in this checkout, so the templates cannot be read or regenerated here. **Verified** (`head` of `Brutal.Numerics/Vector/float3/float3.gen.cs`, `find . -name '*.tt'` returns 0 results).

The generated code covers the vector, matrix, quaternion, plane and rect structs. The hand-written code is the interfaces, the packing helpers, `Color`, the matrix stubs and `RandomExtensions`. Each struct is split into one file per concern, so a reader looking for `float3.Normalize` finds it in `float3.math-metric.gen.cs` and `float3.Cross` in `float3.math.gen.cs`. **Verified** (`Brutal.Numerics/Vector/float3/` holds 12 files, one per concern, `Brutal.Numerics/Vector/float3/float3.math-metric.gen.cs`, `Normalize`, `Brutal.Numerics/Vector/float3/float3.math.gen.cs`, `Cross`).

### Vector families

Eleven families, one per element type, three widths each: 33 structs. The width suffix selects the interfaces from `IVector2`, `IVector3` and `IVector4`, and the same width selects the mask type used by the comparison operators. `float3 < float3` returns `bool3`. **Verified** (`Brutal.Numerics/Vector/float3/float3.gen.cs`, the declaration, `Brutal.Numerics/Vector/float3/float3.numerics.gen.cs`, `operator <` returns `bool3`).

Every family is generated from the same template set with these per-width substitutions. The shared members are:

| Member | Shape | Evidence |
| --- | --- | --- |
| `X`, `Y`, `Z`, `W` | public mutable fields, one per width | **Verified** (`Brutal.Numerics/Vector/float3/float3.gen.cs`, `X`, `Y`, `Z`) |
| `ComponentSize`, `ComponentCount` | `static int`, `sizeof(T)` and the width | **Verified** (`Brutal.Numerics/Vector/float3/float3.gen.cs`, both properties) |
| constructors | one scalar per component, one scalar broadcast, lower width plus scalar, `ReadOnlySpan<T>` | **Verified** (`Brutal.Numerics/Vector/float3/float3.gen.cs`, all four constructors) |
| `UnitX`, `UnitY`, `UnitZ`, `UnitW` | static basis vectors for the width | **Verified** (`Brutal.Numerics/Vector/float3/float3.gen.cs`, the three `Unit*` properties) |
| `this[int]`, `Deconstruct`, `AsSpan`, `AsReadOnlySpan` | element access and views | **Verified** (`Brutal.Numerics/Vector/float3/float3.gen.cs`) |
| `Zero`, `One` | static fills | **Verified** (`Brutal.Numerics/Vector/float3/float3.numerics.gen.cs`) |
| `CopyTo`, `TryCopyTo` | copy into a destination span | **Verified** (`Brutal.Numerics/Vector/float3/float3.copy.gen.cs`) |
| `Equals`, `GetHashCode`, `==`, `!=` | componentwise value equality behind one `bool` | **Verified** (`Brutal.Numerics/Vector/float3/float3.equality.gen.cs`) |
| `ToString`, `ToString(string?, IFormatProvider?)`, `TryFormat` for `char` and `byte`, `Parse`, `TryParse` | `<x, y, z>` form | **Verified** (`Brutal.Numerics/Vector/float3/float3.format.gen.cs`, `samples/Docs/DocsNumerics.cs` printed `a=<1, 2, 3>`) |
| swizzle properties | every permutation for the width, plus `R`, `G`, `B`, `A` aliases and their permutations | **Verified** (`Brutal.Numerics/Vector/float3/float3.swizzle.gen.cs`, `XY`, `XYZ`, `RGB`, `BGR`) |
| `+`, `-`, `*`, `/`, `%`, unary `-` and `+`, and the matching scalar overloads | componentwise arithmetic, absent on `bool` | **Verified** (`Brutal.Numerics/Vector/float3/float3.numerics.gen.cs`, the operator block, `samples/Docs/DocsNumerics.cs` passed the seven `float3` operator checks) |
| `Add`, `Subtract`, `Multiply`, `Divide`, `Negate`, `Abs`, `Min`, `Max`, `Clamp`, `MinNumber`, `MaxNumber`, `CopySign`, `MaxMagnitude`, `MinMagnitude` | named twins of the operators and the BCL names, absent on `bool` | **Verified** (`Brutal.Numerics/Vector/float3/float3.numerics.gen.cs`, `Brutal.Numerics/Vector/int3/int3.numerics.gen.cs`) |
| `<`, `<=`, `>`, `>=` returning the width's boolean vector | per-component masks, `All` and `Any` reduce them, absent on `bool` | **Verified** (`Brutal.Numerics/Vector/float3/float3.numerics.gen.cs`, `samples/Docs/DocsNumerics.cs` printed `a<b = <True, True, True> All=True Any=True`) |
| `IsZero`, `IsNaN`, `IsFinite`, `IsInfinity`, `IsNegative`, `IsPositive`, `IsInteger`, `IsRealNumber`, `IsNormal`, `IsSubnormal` and the integer parity pair | per-component masks, absent on `bool` | **Verified** (`Brutal.Numerics/Vector/float3/float3.numerics.gen.cs`, the `bool3`-returning block) |
| `Dot`, `Length`, `LengthSquared`, `Distance`, `DistanceSquared` | integer families widen only `Length` and `Distance`, absent on `bool` | **Verified** (`Brutal.Numerics/Vector/float3/float3.math-metric.gen.cs`, `Brutal.Numerics/Vector/int3/int3.math-metric.gen.cs`) |

The families differ in these ways only.

#### `bool2`, `bool3`, `bool4`

- **Declaration:** `public partial struct bool2 : IVector2<bool2, bool>, IBooleanVector<bool2, bool>`, and the same for width 3 and 4. **Verified** (`Brutal.Numerics/Vector/bool2/bool2.gen.cs`).
- **Files:** `copy`, `equality`, `format`, `gen`, `math`, `numerics`, `swizzle`. No `math-metric`, `numerics-binary`, `numerics-floating`, `pack` or `color` file. **Verified** (`Brutal.Numerics/Vector/bool2/` listing).
- **Family-specific:** `Any` and `All` come from the `math` file instead of a cross product. `|`, `&`, `^` and `!` come from the `numerics` file. There is no `Dot`, `Length`, `Normalize`, `Distance` or arithmetic operator, and `UnitX` is `(true, false)` rather than a numeric basis. **Verified** (`Brutal.Numerics/Vector/bool2/bool2.math.gen.cs`, `Any`, `All`, `Brutal.Numerics/Vector/bool2/bool2.numerics.gen.cs`, `|`, `&`, `^`, `!`, `Brutal.Numerics/Vector/bool2/bool2.gen.cs`, `UnitX`).

#### `sbyte2`, `sbyte3`, `sbyte4`

- **Declaration:** `public partial struct sbyte3 : IVector3<sbyte3, sbyte>, ISignedIntegerVector<sbyte3, sbyte, int, float>, ICrossProduct<sbyte3>`. Width 2 and 4 omit `ICrossProduct`. **Verified** (`Brutal.Numerics/Vector/sbyte3/sbyte3.gen.cs`, `Brutal.Numerics/Vector/sbyte2/sbyte2.gen.cs`).
- **Files:** `copy`, `equality`, `format`, `gen`, `math-metric`, `numerics`, `numerics-binary`, `pack`, `swizzle`, plus `math` on width 3. **Verified** (directory listing).
- **Family-specific:** `Length` and `Distance` return `float`. `Dot`, `LengthSquared` and `DistanceSquared` return `int`. `Cross` exists on width 3 only. **Verified** (`Brutal.Numerics/Vector/sbyte3/sbyte3.math-metric.gen.cs`, `Brutal.Numerics/Vector/sbyte3/sbyte3.math.gen.cs`, `Cross`).

#### `short2`, `short3`, `short4`

- **Declaration:** `public partial struct short3 : IVector3<short3, short>, ISignedIntegerVector<short3, short, int, float>, ICrossProduct<short3>`. **Verified** (`Brutal.Numerics/Vector/short3/short3.gen.cs`).
- **Files:** the same set as the `sbyte` family. **Verified** (directory listing).
- **Family-specific:** the same reduction types as `sbyte`, with `int` as the squared result. **Verified** (`Brutal.Numerics/Vector/short3/short3.math-metric.gen.cs`).

#### `byte2`, `byte3`, `byte4`

- **Declaration:** `public partial struct byte3 : IVector3<byte3, byte>, IIntegerVector<byte3, byte, int, float>, ICrossProduct<byte3>`. **Verified** (`Brutal.Numerics/Vector/byte3/byte3.gen.cs`).
- **Files:** the same set as `sbyte`, plus `color` on widths 3 and 4. **Verified** (directory listing).
- **Family-specific:** `byte3` carries `Rgb`, `Grayscale`, `Hex`, `HexColor` for a `uint` and for a `ReadOnlySpan<char>`, and `ToHexString`. `byte4` carries `Rgb`, `Grayscale`, `Rgba`, `Grayscale` with alpha, the same four hex factories and `ToHexString`. **Verified** (`Brutal.Numerics/Vector/byte3/byte3.color.gen.cs`, all seven members, `Brutal.Numerics/Vector/byte4/byte4.color.gen.cs`, all nine members, `samples/Docs/DocsNumerics.cs` printed `HexColor(0x336699)=<51, 102, 153> ToHexString=0x336699`).
- **Known discrepancy:** the string overloads require exactly eight characters, `0x` plus six hex digits, and throw `FormatException` otherwise. Their doc comment says `0xRRGGBBAA`, which is ten characters. **Verified** (`Brutal.Numerics/Vector/byte3/byte3.color.gen.cs`, `Hex(ReadOnlySpan<char>)`, the length check, `samples/Docs/DocsNumerics.cs` passed the eight-character and ten-character checks).

#### `ushort2`, `ushort3`, `ushort4`

- **Declaration:** `public partial struct ushort3 : IVector3<ushort3, ushort>, IIntegerVector<ushort3, ushort, int, float>, ICrossProduct<ushort3>`. **Verified** (`Brutal.Numerics/Vector/ushort3/ushort3.gen.cs`).
- **Files:** the same set as `sbyte`, plus `color` on widths 3 and 4. **Verified** (directory listing).
- **Family-specific:** `Rgb` and `Grayscale` on both, plus `Rgba` and `Grayscale` with alpha on width 4. No hex factory. **Verified** (`Brutal.Numerics/Vector/ushort3/ushort3.color.gen.cs`, `Brutal.Numerics/Vector/ushort4/ushort4.color.gen.cs`).

#### `int2`, `int3`, `int4`

- **Declaration:** `public partial struct int3 : IVector3<int3, int>, ISignedIntegerVector<int3, int, int, float>, ICrossProduct<int3>`. **Verified** (`Brutal.Numerics/Vector/int3/int3.gen.cs`).
- **Files:** `copy`, `equality`, `format`, `gen`, `math-metric`, `numerics`, `numerics-binary`, `pack`, `swizzle`, plus `math` on width 3. **Verified** (directory listing).
- **Family-specific:** `Cross` on width 3. `Length` computes in `double` and returns `float`. **Verified** (`Brutal.Numerics/Vector/int3/int3.math.gen.cs`, `Brutal.Numerics/Vector/int3/int3.math-metric.gen.cs`, `Length`, `samples/Docs/DocsNumerics.cs` printed `int3 Dot((1,2,3),(4,5,6))=32`).

#### `uint2`, `uint3`, `uint4`

- **Declaration:** `public partial struct uint3 : IVector3<uint3, uint>, IIntegerVector<uint3, uint, uint, float>, ICrossProduct<uint3>`. **Verified** (`Brutal.Numerics/Vector/uint3/uint3.gen.cs`).
- **Files:** the same set as `int`. **Verified** (directory listing).
- **Family-specific:** `Cross` on width 3, and the squared reductions return `uint`. **Verified** (`Brutal.Numerics/Vector/uint3/uint3.math.gen.cs`, `Brutal.Numerics/Vector/uint3/uint3.math-metric.gen.cs`).

#### `long2`, `long3`, `long4`

- **Declaration:** `public partial struct long3 : IVector3<long3, long>, ISignedIntegerVector<long3, long, long, double>, ICrossProduct<long3>`. **Verified** (`Brutal.Numerics/Vector/long3/long3.gen.cs`).
- **Files:** `copy`, `equality`, `format`, `gen`, `math-metric`, `numerics`, `numerics-binary`, `swizzle`, plus `math` on width 3. There is no `pack` file, so no `Pack` or `Unpack` overload accepts a `long` vector. **Verified** (directory listing, `Brutal.Numerics/Vector/long3/long3.pack.gen.cs` does not exist).
- **Family-specific:** `Length` and `Distance` return `double`. `Cross` on width 3. **Verified** (`Brutal.Numerics/Vector/long3/long3.math-metric.gen.cs`).

#### `ulong2`, `ulong3`, `ulong4`

- **Declaration:** `public partial struct ulong3 : IVector3<ulong3, ulong>, IIntegerVector<ulong3, ulong, ulong, double>, ICrossProduct<ulong3>`. **Verified** (`Brutal.Numerics/Vector/ulong3/ulong3.gen.cs`).
- **Files:** the same set as `long`, with no `pack` file. **Verified** (directory listing).
- **Family-specific:** `Length` and `Distance` return `double`. `Cross` on width 3. **Verified** (`Brutal.Numerics/Vector/ulong3/ulong3.math-metric.gen.cs`).

#### `float2`, `float3`, `float4`

- **Declaration:** `public partial struct float3 : IVector3<float3, float>, IFloatingVector<float3, float>, IFloatingVector3<float3, float, float2, floatQuat, float3x2, float4x4>`. **Verified** (`Brutal.Numerics/Vector/float3/float3.gen.cs`).
- **Files:** twelve on widths 3 and 4, eleven on width 2: `color` exists on widths 3 and 4, `math` exists on all three. **Verified** (directory listing).
- **Family-specific:** `Normalize` and `NormalizeOrZero` exist here and not on the integer families. `Cross` on width 3. `Transform` overloads: width 2 with `float3x2`, `float4x4` and `floatQuat`, width 3 with `float4x4` and `floatQuat`, width 4 with `float2`, `float3`, `float4` and `floatQuat`. Width 3 and 4 add `Reflect`. The `numerics-floating` file adds the 57 transcendental and rounding members from `IFloatingPointConstants`, `IExponentialFunctions`, `ILogarithmicFunctions`, `IPowerFunctions`, `ITrigonometricFunctions`, `IHyperbolicFunctions`, `IRootFunctions`, `IFloatingPointIeee754` and `IFloatingPoint`. Colour helpers are `Rgb` and `Grayscale` on width 3, plus `Rgba` and `Grayscale` with alpha on width 4. **Verified** (`Brutal.Numerics/Vector/float3/float3.math-metric.gen.cs`, `Brutal.Numerics/Vector/float3/float3.math.gen.cs`, `Brutal.Numerics/Vector/float2/float2.math.gen.cs`, `Brutal.Numerics/Vector/float4/float4.math.gen.cs`, `Brutal.Numerics/Vector/float3/float3.numerics-floating.gen.cs`, `Brutal.Numerics/Vector/float3/float3.color.gen.cs`).
- **Verified** (`samples/Docs/DocsNumerics.cs` passed the arithmetic, dot, cross, normalization, transform, reflection and mask checks).

#### `double2`, `double3`, `double4`

- **Declaration:** `public partial struct double3 : IVector3<double3, double>, IFloatingVector<double3, double>, IFloatingVector3<double3, double, double2, doubleQuat, double3x2, double4x4>`. **Verified** (`Brutal.Numerics/Vector/double3/double3.gen.cs`).
- **Files:** the same set as the `float` family. **Verified** (directory listing).
- **Family-specific:** the `float` family with `double` components. `float3` and `double3` carry the same member count per file, for example 57 statics in `numerics-floating` and 50 in `numerics`. **Verified** (`grep -c 'public static'` over `Brutal.Numerics/Vector/float3/*.gen.cs` and `Brutal.Numerics/Vector/double3/*.gen.cs`).

### Matrix families

Four families are complete: `float4x4`, `float3x2`, `double4x4` and `double3x2`. Each is generated from the `Matrix.*` templates with eight files. The other fourteen dimension pairs are the hand-written stubs documented above. **Verified** (`Brutal.Numerics/Matrix/` holds four generated directories and two stub files).

Shared 4x4 surface, present on both `float4x4` and `double4x4`:

| Member | Shape | Evidence |
| --- | --- | --- |
| `X`, `Y`, `Z`, `W` | one row vector per field | **Verified** (`Brutal.Numerics/Matrix/float4x4/float4x4.gen.cs`) |
| constructors | 16 scalars, `ReadOnlySpan<T>`, and `float3x2` | **Verified** (`Brutal.Numerics/Matrix/float4x4/float4x4.gen.cs`, all three constructors) |
| `Identity`, `IsIdentity`, `ComponentSize`, `RowCount`, `ColumnCount` | shape and the identity test | **Verified** (`Brutal.Numerics/Matrix/float4x4/float4x4.gen.cs`) |
| `this[int, int]`, `Deconstruct`, `AsSpan`, `AsReadOnlySpan` | element access and views | **Verified** (`Brutal.Numerics/Matrix/float4x4/float4x4.access.gen.cs`) |
| `M11` to `M44` | scalar accessors over the rows | **Verified** (`Brutal.Numerics/Matrix/float4x4/float4x4.swizzle.gen.cs`) |
| `+`, `-`, unary `-`, `*` matrix-matrix, `*` scalar, `*` vector | arithmetic | **Verified** (`Brutal.Numerics/Matrix/float4x4/float4x4.operators.gen.cs`) |
| `CreateBillboard`, `CreateConstrainedBillboard`, `CreateFromAxisAngle`, `CreateFromQuaternion`, `CreateFromYawPitchRoll`, `CreateLookAt`, `CreateLookAtLeftHanded`, `CreateLookTo`, `CreateLookToLeftHanded`, `CreateOrthographic` and its off-centre and left-handed forms, `CreatePerspective` and its off-centre, field-of-view and left-handed forms, `CreateReflection`, `CreateRotationX`, `CreateRotationY`, `CreateRotationZ`, each with a centre-point overload where one applies, `CreateScale`, `CreateShadow`, `CreateTranslation`, `CreateViewport`, `CreateViewportLeftHanded`, `CreateWorld` | factories | **Verified** (`Brutal.Numerics/Matrix/float4x4/float4x4.numerics.gen.cs`, the factory block) |
| `Decompose`, `Invert`, `Lerp`, `Transform(matrix, quaternion)`, `Transpose`, `GetDeterminant`, `Add`, `Multiply`, `Negate`, `Subtract`, `Translation` | operations and properties | **Verified** (`Brutal.Numerics/Matrix/float4x4/float4x4.numerics.gen.cs`) |
| `Pack` and `Unpack` between the float and double widths | the only generated cross-width conversion | **Verified** (`Brutal.Numerics/Matrix/float4x4/float4x4.pack.gen.cs`, `Pack(in double4x4, ...)`) |

#### `float4x4`

- **Declaration:** `public partial struct float4x4 : IMatrix<float4x4, float>, IFloatingMatrix4x4<float4x4, float, float3, float4, floatQuat>`. **Verified** (`Brutal.Numerics/Matrix/float4x4/float4x4.gen.cs`).
- **Family-specific:** the surface in the table above, with `float3` translation and `floatQuat` rotation. **Verified** (`Brutal.Numerics/Matrix/float4x4/float4x4.numerics.gen.cs`, `Translation`).
- **Verified** (`samples/Docs/DocsNumerics.cs` passed the translation, rotation, composition, inversion and transpose checks).

#### `double4x4`

- **Declaration:** `public partial struct double4x4 : IMatrix<double4x4, double>, IFloatingMatrix4x4<double4x4, double, double3, double4, doubleQuat>`. **Verified** (`Brutal.Numerics/Matrix/double4x4/double4x4.gen.cs`).
- **Family-specific:** the `float4x4` surface with `double` components and `double3` and `doubleQuat` arguments. **Verified** (`Brutal.Numerics/Matrix/double4x4/`, the same eight file names as `float4x4`).

#### `float3x2`

- **Declaration:** `public partial struct float3x2 : IMatrix<float3x2, float>, IFloatingMatrix3x2<float3x2, float, float2, float3>`. **Verified** (`Brutal.Numerics/Matrix/float3x2/float3x2.gen.cs`).
- **Family-specific:** three rows of two components. `Translation` is a `float2` and lives in the third row. Factory set: `CreateRotation` with and without a centre, `CreateScale` in five forms, `CreateSkew` with and without a centre, `CreateTranslation`. Operations: `Invert`, `Lerp`, `GetDeterminant`, `Multiply(matrix, float2)` returning `float3`, `Add`, `Multiply`, `Negate`, `Subtract`. **Verified** (`Brutal.Numerics/Matrix/float3x2/float3x2.numerics.gen.cs`, all members).
- **Verified** (`samples/Docs/DocsNumerics.cs` printed `float3x2 translation of (0,0) = <5, 6> RowCount=3 ColumnCount=2` and both `float3x2` checks passed).

#### `double3x2`

- **Declaration:** `public partial struct double3x2 : IMatrix<double3x2, double>, IFloatingMatrix3x2<double3x2, double, double2, double3>`. **Verified** (`Brutal.Numerics/Matrix/double3x2/double3x2.gen.cs`).
- **Family-specific:** the `float3x2` surface with `double` components. **Verified** (`Brutal.Numerics/Matrix/double3x2/`, the same eight file names as `float3x2`).

### Quaternion families

One `floatQuat` entry and one `doubleQuat` entry. Both are four components in `X`, `Y`, `Z`, `W` order with `W` as the scalar part.

#### `floatQuat`

```csharp
public partial struct floatQuat : IQuaternion<floatQuat, float>
    , IMultiplyOperators<floatQuat, float2, float2>
    , IMultiplyOperators<floatQuat, float3, float3>
    , IMultiplyOperators<floatQuat, float4, float4>
    , IQuaternionFactories<floatQuat, float, float3, float4x4>
```

- **Files:** `copy`, `equality`, `format`, `gen`, `math`, `math-metric`, `numerics`, `pack`. **Verified** (`Brutal.Numerics/Quaternion/floatQuat/` listing).
- **Behavior:** the constructors take four scalars, a `float3` vector part plus a scalar part, or a span. `CreateFromAxisAngle` builds `(axis * sin(angle/2), cos(angle/2))` and does not normalize the axis, so a unit axis gives a unit quaternion and a longer axis gives a longer quaternion. `operator *` with a `float2`, `float3` or `float4` rotates the vector and matches `float3.Transform`. `Concatenate`, `Conjugate`, `Inverse`, `Lerp` and `Slerp` complete the algebra, and `IsIdentity` compares against `Identity`. **Verified** (`Brutal.Numerics/Quaternion/floatQuat/floatQuat.gen.cs`, `Brutal.Numerics/Quaternion/floatQuat/floatQuat.math.gen.cs`, `Brutal.Numerics/Quaternion/floatQuat/floatQuat.numerics.gen.cs`, `Brutal.Numerics/Quaternion/floatQuat/floatQuat.math-metric.gen.cs`, `samples/Docs/DocsNumerics.cs` printed `Quat(UnitZ, pi/2) * UnitX = <0, 0.99999994, 0>` and `Identity\q at t=1 = <0, 0, 0.7071067, 0.7071067> length=0.9999999`).
- **Verified** (`samples/Docs/DocsNumerics.cs` passed the axis-angle, operator, matrix-reconstruction, Slerp, unit-length and identity checks).

#### `doubleQuat`

- **Declaration:** `public partial struct doubleQuat : IQuaternion<doubleQuat, double>, IMultiplyOperators<doubleQuat, double2, double2>, IMultiplyOperators<doubleQuat, double3, double3>, IMultiplyOperators<doubleQuat, double4, double4>, IQuaternionFactories<doubleQuat, double, double3, double4x4>`. **Verified** (`Brutal.Numerics/Quaternion/doubleQuat/doubleQuat.gen.cs`).
- **Family-specific:** the `floatQuat` surface with `double` components. The eight file names match. **Verified** (`Brutal.Numerics/Quaternion/doubleQuat/` listing).

### Plane families

#### `floatPlane`

```csharp
public partial struct floatPlane : IPlane<floatPlane, float3, float>
```

- **Files:** `floatPlane.gen.cs` and `floatPlane.numerics.gen.cs`. **Verified** (`Brutal.Numerics/Plane/floatPlane/` listing).
- **Behavior:** `Normal` and `D` are settable properties, not fields. Constructors take four scalars, a `float3` plus a scalar, a `float4`, or a span. `CreateFromVertices` builds a plane from three points. `Dot`, `DotCoordinate` and `DotNormal` reduce against a point or a vector. `Normalize`, `NormalizeOrZero`, `Transform(plane, float4x4)` and `Transform(plane, floatQuat)` mirror the BCL plane operations. Equality and formatting are declared in the same file. **Verified** (`Brutal.Numerics/Plane/floatPlane/floatPlane.gen.cs`, `Brutal.Numerics/Plane/floatPlane/floatPlane.numerics.gen.cs`).
- **Verified** (`Brutal.Numerics/Plane/IPlane.cs`, `IPlane<TSelf, TVectorType, T>`).

#### `doublePlane`

- **Declaration:** `public partial struct doublePlane : IPlane<doublePlane, double3, double>`. **Verified** (`Brutal.Numerics/Plane/doublePlane/doublePlane.gen.cs`).
- **Family-specific:** the `floatPlane` surface with `double` components. **Verified** (`Brutal.Numerics/Plane/doublePlane/`, the same two file names).

### Rect families

#### `floatRect`

```csharp
public struct floatRect
{
    public float2 Min;
    public float2 Max;
    public Span<float> AsSpan();
    public readonly ReadOnlySpan<float> AsReadOnlySpan();
    public float2 Center { readonly get; set; }
    public float2 Extent { readonly get; set; }
}
```

- **Behavior:** two corner points and four derived members, all in one generated file. `Center` is the midpoint of `Min` and `Max`, and setting it shifts both corners. `Extent` is `Max - Min`, and setting it moves `Max` only. The span is `min.x`, `min.y`, `max.x`, `max.y`. The struct declares no equality or formatting members and implements no interface. **Verified** (`Brutal.Numerics/Rect/floatRect/floatRect.gen.cs`, every member).
- **Gotcha:** `AsSpan` is not a readonly member because it returns a writable view, so calling it on a readonly field produces a span over a copy. The source comment says so. **Verified** (`Brutal.Numerics/Rect/floatRect/floatRect.gen.cs`, the remark on `AsSpan`).

#### `doubleRect`

- **Declaration:** `public struct doubleRect` with `double2 Min` and `double2 Max`. **Verified** (`Brutal.Numerics/Rect/doubleRect/doubleRect.gen.cs`).
- **Family-specific:** the `floatRect` surface with `double` components. **Verified** (`Brutal.Numerics/Rect/doubleRect/doubleRect.gen.cs`, every member).

## Skipped public types

None. The generated index lists 106 type declarations, covering 16 classes, 6 enums, 26 interface rows and 58 structs. Every one is named in an entry above, either individually or inside a family entry. The three `internal` helper types in `Brutal.Numerics/` are absent from the index.

## Full type index

[`numerics.index.md`](numerics.index.md) — generated by `python docs/tools/gen_type_index.py Brutal.Numerics --output docs/api/numerics.index.md --enums-output docs/api/numerics.enums.md --command "python docs/tools/gen_type_index.py Brutal.Numerics --output docs/api/numerics.index.md --enums-output docs/api/numerics.enums.md"`.

Full enum member list with values: [`numerics.enums.md`](numerics.enums.md).

## Related pages

- [core](../concepts/core.md)

## Inferences

None.
