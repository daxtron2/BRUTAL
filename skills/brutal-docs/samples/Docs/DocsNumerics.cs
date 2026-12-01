/*
 * DocsNumerics
 *
 * Exercises Brutal.Numerics and Brutal.Maths: vector arithmetic and componentwise
 * operators, dot/cross/normalize, the mask-returning comparison operators, matrix
 * construction and vector transform, quaternion rotation, packed integer<->float
 * round trip through the Pack/Unpack modes plus the generic VectorPack helper,
 * Color presets and the Color.Preset union, and RandomExtensions shapes.
 * Prints every observed value, then asserts it.
 */

#:package Ahwoo.Brutal.Numerics@2026.10.2
#:package Ahwoo.Brutal.Maths@2026.10.3

using System.Numerics;
using System.Runtime.CompilerServices;
using Brutal.Maths;
using Brutal.Numerics;

const float Tolerance = 1e-5f;
var passed = 0;

void Check(bool condition, string description)
{
    if (!condition)
    {
        Console.WriteLine($"FAIL: {description}");
        Environment.Exit(1);
    }
    passed++;
    Console.WriteLine($"ok: {description}");
}

bool Near(float actual, float expected, float tolerance = Tolerance) => float.Abs(actual - expected) <= tolerance;

bool Near2(float2 actual, float2 expected, float tolerance = Tolerance) =>
    Near(actual.X, expected.X, tolerance) && Near(actual.Y, expected.Y, tolerance);

bool Near3(float3 actual, float3 expected, float tolerance = Tolerance) =>
    Near(actual.X, expected.X, tolerance) && Near(actual.Y, expected.Y, tolerance) && Near(actual.Z, expected.Z, tolerance);

bool Near4(float4 actual, float4 expected, float tolerance = Tolerance) =>
    Near(actual.X, expected.X, tolerance) && Near(actual.Y, expected.Y, tolerance)
    && Near(actual.Z, expected.Z, tolerance) && Near(actual.W, expected.W, tolerance);

bool NearQuat(floatQuat actual, floatQuat expected, float tolerance = Tolerance) =>
    Near(actual.X, expected.X, tolerance) && Near(actual.Y, expected.Y, tolerance)
    && Near(actual.Z, expected.Z, tolerance) && Near(actual.W, expected.W, tolerance);

// --- Vector arithmetic -----------------------------------------------------
var a = new float3(1, 2, 3);
var b = new float3(4, 5, 6);

Console.WriteLine($"a={a} b={b}");
Check(a.ToString() == "<1, 2, 3>", "float3.ToString formats as <x, y, z>");
Check(Near3(a + b, new float3(5, 7, 9)), "float3 operator + adds componentwise");
Check(Near3(a - b, new float3(-3, -3, -3)), "float3 operator - subtracts componentwise");
Check(Near3(a * b, new float3(4, 10, 18)), "float3 operator * multiplies componentwise");
Check(Near3(a / b, new float3(0.25f, 0.4f, 0.5f)), "float3 operator / divides componentwise");
Check(Near3(a * 2f, new float3(2, 4, 6)), "float3 operator *(vector, scalar) scales");
Check(Near3(2f * a, new float3(2, 4, 6)), "float3 operator *(scalar, vector) scales");
Check(Near3(-a, new float3(-1, -2, -3)), "unary float3 operator - negates");

var remainder = new float3(5, 5, 5) % new float3(2, 3, 4);
Console.WriteLine($"5 % (2,3,4) = {remainder}");
Check(Near3(remainder, new float3(1, 2, 1)), "float3 operator % takes the componentwise remainder");

try
{
    _ = LessThan(a, b);
    Console.WriteLine("FAIL: the generic total-order comparison accepted a float3 pair");
    Environment.Exit(1);
}
catch (NotSupportedException)
{
    passed++;
    Console.WriteLine("ok: the IComparisonOperators total order throws NotSupportedException for float3");
}

var mask = a < b;
Console.WriteLine($"a<b = {mask} All={mask.All} Any={mask.Any}");
Check(mask.Equals(new bool3(true, true, true)) && mask.All && mask.Any, "float3 operator < returns a bool3 mask with All/Any");

// --- Dot, cross, normalization --------------------------------------------
Console.WriteLine($"Dot(a,b)={float3.Dot(a, b)} a.Length()={a.Length()} a.LengthSquared()={a.LengthSquared()}");
Check(Near(float3.Dot(a, b), 32f), "float3.Dot multiplies and sums the components");
Check(Near(a.LengthSquared(), 14f), "float3.LengthSquared is Dot(v, v)");
Check(Near(a.Length(), float.Sqrt(14f)), "float3.Length is the square root of LengthSquared");
Check(Near(float3.Distance(a, b), float.Sqrt(27f)), "float3.Distance is the length of the difference");

var cross = float3.Cross(float3.UnitX, float3.UnitY);
Console.WriteLine($"Cross(UnitX,UnitY)={cross} Cross(UnitY,UnitX)={float3.Cross(float3.UnitY, float3.UnitX)}");
Check(Near3(cross, float3.UnitZ), "float3.Cross(UnitX, UnitY) is UnitZ");
Check(Near3(float3.Cross(float3.UnitY, float3.UnitX), -float3.UnitZ), "float3.Cross antisymmetrizes");

var normalized = float3.Normalize(new float3(3, 4, 0));
Console.WriteLine($"Normalize(3,4,0)={normalized} length={normalized.Length()}");
Check(Near3(normalized, new float3(0.6f, 0.8f, 0)), "float3.Normalize divides by the length");
Check(Near(normalized.Length(), 1f), "a normalized float3 has length 1");

try
{
    _ = float3.Normalize(float3.Zero);
    Console.WriteLine("FAIL: float3.Normalize accepted a zero vector");
    Environment.Exit(1);
}
catch (DivideByZeroException)
{
    passed++;
    Console.WriteLine("ok: float3.Normalize throws DivideByZeroException on a zero vector");
}

Check(Near3(float3.NormalizeOrZero(float3.Zero), float3.Zero), "float3.NormalizeOrZero returns zero for a zero vector");

var reflected = float3.Reflect(new float3(1, -1, 0), float3.UnitY);
Console.WriteLine($"Reflect((1,-1,0), UnitY)={reflected}");
Check(Near3(reflected, new float3(1, 1, 0)), "float3.Reflect mirrors across the unit normal");

Console.WriteLine($"int3 Dot((1,2,3),(4,5,6))={int3.Dot(new int3(1, 2, 3), new int3(4, 5, 6))}");
Check(int3.Dot(new int3(1, 2, 3), new int3(4, 5, 6)) == 32, "int3.Dot returns an int");
Check(int3.Cross(int3.UnitX, int3.UnitY).Equals(int3.UnitZ), "int3.Cross(UnitX, UnitY) is UnitZ");

// --- Matrix construction and transform ------------------------------------
var translation = float4x4.CreateTranslation(1, 2, 3);
var moved = float3.Transform(float3.Zero, translation);
Console.WriteLine($"CreateTranslation(1,2,3) * (0,0,0) = {moved} Translation={translation.Translation}");
Check(Near3(moved, new float3(1, 2, 3)), "float4x4.CreateTranslation moves a point through float3.Transform");
Check(Near3(translation.Translation, new float3(1, 2, 3)), "float4x4.Translation reads back the W row translation");
Check(!translation.IsIdentity && float4x4.Identity.IsIdentity, "float4x4.Identity and IsIdentity agree");

var quarterTurn = float4x4.CreateRotationZ(float.Pi / 2);
var rotatedByMatrix = float3.Transform(float3.UnitX, quarterTurn);
var rowVector = float4.UnitX * quarterTurn;
Console.WriteLine($"CreateRotationZ(pi/2) * UnitX = {rotatedByMatrix} row*matrix = {rowVector}");
Check(Near3(rotatedByMatrix, float3.UnitY), "float4x4.CreateRotationZ rotates UnitX onto UnitY");
Check(Near4(rowVector, new float4(0, 1, 0, 0)), "float4 operator *(vector, matrix) treats the vector as a row");

var columnProduct = translation * new float4(0, 0, 0, 1);
Console.WriteLine($"translation * (0,0,0,1) = {columnProduct}");
Check(Near4(columnProduct, new float4(0, 0, 0, 1)), "matrix * float4 does not apply the W-row translation");
Check(Near4(float4x4.Transform(translation, new float4(0, 0, 0, 1)), columnProduct),
    "float4x4.Transform(matrix, vector) matches matrix * vector");

var composed = quarterTurn * translation;
var composedResult = float3.Transform(float3.UnitX, composed);
Console.WriteLine($"rotation*translation of UnitX = {composedResult}");
Check(Near3(composedResult, new float3(1, 3, 3)), "matrix product applies the left operand first");

Check(float4x4.Invert(translation, out var inverted) && Near3(float3.Transform(moved, inverted), float3.Zero),
    "float4x4.Invert reverses a translation");
Check(float4x4.Transpose(float4x4.Transpose(translation)).Equals(translation), "float4x4.Transpose is its own inverse");

var affine = new float3x2(1, 0, 0, 1, 5, 6);
var affineResult = float2.Transform(float2.Zero, affine);
Console.WriteLine($"float3x2 translation of (0,0) = {affineResult} RowCount={float3x2.RowCount} ColumnCount={float3x2.ColumnCount}");
Check(Near2(affineResult, new float2(5, 6)), "float3x2 carries a 2D translation applied by float2.Transform");
Check(Near2(float2.TransformNormal(float2.Zero, affine), float2.Zero), "float2.TransformNormal ignores the translation row");

// --- Quaternion rotation ---------------------------------------------------
var quarterTurnQuat = floatQuat.CreateFromAxisAngle(float3.UnitZ, float.Pi / 2);
var rotatedByQuat = float3.Transform(float3.UnitX, quarterTurnQuat);
var rotatedByOperator = quarterTurnQuat * float3.UnitX;
Console.WriteLine($"Quat(UnitZ, pi/2) * UnitX = {rotatedByQuat} operator = {rotatedByOperator}");
Check(Near3(rotatedByQuat, float3.UnitY), "float3.Transform applies floatQuat.CreateFromAxisAngle");
Check(Near3(rotatedByOperator, rotatedByQuat), "floatQuat operator * vector matches float3.Transform");

var fromMatrix = floatQuat.CreateFromRotationMatrix(quarterTurn);
Console.WriteLine($"CreateFromRotationMatrix == CreateFromAxisAngle: {NearQuat(fromMatrix, quarterTurnQuat, 1e-4f)}");
Check(NearQuat(fromMatrix, quarterTurnQuat, 1e-4f), "floatQuat.CreateFromRotationMatrix builds the same rotation as the axis-angle form");

var slerpResult = floatQuat.Slerp(floatQuat.Identity, quarterTurnQuat, 1f);
Console.WriteLine($"Identity\\q at t=1 = {slerpResult} length={slerpResult.Length()}");
Check(NearQuat(slerpResult, quarterTurnQuat) || NearQuat(slerpResult, -quarterTurnQuat), "floatQuat.Slerp reaches the second rotation at t=1");
Check(Near(quarterTurnQuat.Length(), 1f), "a quaternion built from an axis and an angle has unit length");
Check(floatQuat.Identity.IsIdentity && quarterTurnQuat.IsIdentity == false, "floatQuat.IsIdentity distinguishes the identity");

// --- Packing ---------------------------------------------------------------
var half = new float3(0f, 0.5f, 1f);
var packed = byte3.Pack(half, Pack.Float.Normalize);
var unpacked = float3.Unpack(packed, Unpack.Float.Normalize);
Console.WriteLine($"Pack({half}, Normalize)={packed} Unpack={unpacked}");
Check(packed.Equals(new byte3(0, 128, 255)), "byte3.Pack(Normalize) scales 0..1 onto 0..255 with floor");
Check(Near3(unpacked, new float3(0f, 128f / 255f, 1f)), "byte3.Unpack(Normalize) divides by 255, so the round trip is lossy");
Check(Near3(float3.Unpack(byte3.Pack(new float3(0, 1, 1))), new float3(0, 1, 1)), "the default Truncate mode keeps 0 and 1 exact");
Check(byte3.Pack(new float3(0.5f, 0, 0)).X == 0, "the default Truncate mode drops the fractional part of 0.5");

var packedByUtils = PackUtils.Float.ToByte(0.5f, Pack.Float.Normalize);
Console.WriteLine($"PackUtils.Float.ToByte(0.5, Normalize)={packedByUtils}");
Check(packedByUtils == 128, "PackUtils.Float.ToByte agrees with byte3.Pack");

var spanned = new float3[] { new(0, 0, 0), new(1, 1, 1) };
var packedSpan = new byte3[2];
VectorPack.Pack<float, float3, byte, byte3>(spanned, packedSpan, static value => byte3.Pack(new float3(value), Pack.Float.Normalize).X);
VectorPack.Pack<float, float3, double, double3>(half, out var widened, static value => value);
Console.WriteLine($"VectorPack.Pack span -> {packedSpan[0]} {packedSpan[1]} single -> {widened}");
Check(widened.Equals(new double3(0, 0.5, 1)), "VectorPack.Pack converts one vector through the out-parameter overload");
Check(packedSpan[0].Equals(new byte3(0)) && packedSpan[1].Equals(new byte3(255)), "VectorPack.Pack converts a span elementwise");

var sbyteCast = PackUtils.SByte.ToShort(-1, Unpack.Integer.Cast);
Console.WriteLine($"PackUtils.SByte.ToShort(-1, Cast)={sbyteCast}");
Check(sbyteCast == 255, "PackUtils.SByte.ToShort(Cast) casts through byte, so -1 becomes 255");

var floatClamped = PackUtils.Float.ToSByte(2f, Pack.Float.Normalize);
var doubleUnclamped = PackUtils.Double.ToSByte(2.0, Pack.Float.Normalize);
var doubleToFloat = PackUtils.Double.ToFloat(0.25, Pack.Float.Normalize);
var doubleToFloatReturnType = typeof(PackUtils.Double)
    .GetMethod(nameof(PackUtils.Double.ToFloat), [typeof(double), typeof(Pack.Float)])!.ReturnType;
Console.WriteLine($"Float.ToSByte(2, Normalize)={floatClamped} Double.ToSByte(2, Normalize)={doubleUnclamped}");
Console.WriteLine($"Double.ToFloat(0.25, Normalize)={doubleToFloat} declared return type={doubleToFloatReturnType}");
Check(floatClamped == 127, "PackUtils.Float.ToSByte(Normalize) clamps to the target maximum");
Check(doubleUnclamped == -2, "PackUtils.Double.ToSByte(Normalize) does not clamp, so 2.0 overflows to -2");
Check(doubleToFloatReturnType == typeof(double),
    "PackUtils.Double.ToFloat(double, ...) declares a double return, unlike the Func<double, float> factory");

// --- Packing mode table ----------------------------------------------------
Check(PackModes.Cast == (int)Pack.Float.Truncate && PackModes.Clamp == (int)Pack.Float.Clamp
        && PackModes.Normalize == (int)Pack.Float.Normalize && PackModes.Round == (int)Pack.Float.Round
        && PackModes.Floor == (int)Pack.Float.Floor,
    "Pack.Float maps one-to-one onto PackModes 0..4");
Check(PackModes.Cast == (int)Pack.Integer.Cast && PackModes.Clamp == (int)Pack.Integer.Clamp
        && PackModes.Normalize == (int)Pack.Integer.Scale,
    "Pack.Integer aliases Cast, Clamp and Normalize as Scale");
Check(PackModes.Cast == (int)Pack.IntegerMixed.Cast && PackModes.Clamp == (int)Pack.IntegerMixed.Clamp,
    "Pack.IntegerMixed exposes Cast and Clamp only");
Check(PackModes.Cast == (int)Unpack.Float.Cast && PackModes.Normalize == (int)Unpack.Float.Normalize,
    "Unpack.Float aliases Cast and Normalize");
Check(PackModes.Cast == (int)Unpack.Integer.Cast && PackModes.Normalize == (int)Unpack.Integer.Scale,
    "Unpack.Integer aliases Cast and Normalize as Scale");
Check(PackModes.Cast == (int)Unpack.IntegerMixed.Cast, "Unpack.IntegerMixed exposes Cast only");

var castWrapByte = PackUtils.Float.ToByte(257f, Pack.Float.Truncate);
var castWrapNegative = PackUtils.Float.ToByte(-1f, Pack.Float.Truncate);
var castWrapSByte = PackUtils.Float.ToSByte(255f, Pack.Float.Truncate);
var castWrapInt = PackUtils.Int.ToByte(257, Pack.IntegerMixed.Cast);
var castWrapUShort = PackUtils.UShort.ToShort(ushort.MaxValue, Pack.IntegerMixed.Cast);
Console.WriteLine($"Cast wrap: Float.ToByte(257)={castWrapByte} Float.ToByte(-1)={castWrapNegative} "
    + $"Float.ToSByte(255)={castWrapSByte} Int.ToByte(257)={castWrapInt} UShort.ToShort(65535)={castWrapUShort}");
Check(castWrapByte == 1 && castWrapNegative == 255 && castWrapSByte == -1
        && castWrapInt == 1 && castWrapUShort == -1,
    "Cast/Truncate wraps modulo the target width instead of clamping");

var clampHighByte = PackUtils.Float.ToByte(300f, Pack.Float.Clamp);
var clampLowByte = PackUtils.Float.ToByte(-5f, Pack.Float.Clamp);
var clampHighSByte = PackUtils.Float.ToSByte(300f, Pack.Float.Clamp);
var clampLowSByte = PackUtils.Float.ToSByte(-300f, Pack.Float.Clamp);
Console.WriteLine($"Clamp: Float.ToByte(300)={clampHighByte} Float.ToByte(-5)={clampLowByte} "
    + $"Float.ToSByte(300)={clampHighSByte} Float.ToSByte(-300)={clampLowSByte}");
Check(clampHighByte == byte.MaxValue && clampLowByte == byte.MinValue
        && clampHighSByte == sbyte.MaxValue && clampLowSByte == sbyte.MinValue
        && PackUtils.Int.ToByte(300, Pack.IntegerMixed.Clamp) == byte.MaxValue
        && PackUtils.UShort.ToSByte(200, Pack.IntegerMixed.Clamp) == sbyte.MaxValue,
    "Clamp saturates at the target minimum and maximum");

var roundHalfEven = PackUtils.Float.ToByte(2.5f, Pack.Float.Round);
var roundHalfOdd = PackUtils.Float.ToByte(3.5f, Pack.Float.Round);
var roundNegative = PackUtils.Float.ToInt(-2.5f, Pack.Float.Round);
var roundFraction = PackUtils.Float.ToByte(2.9f, Pack.Float.Round);
Console.WriteLine($"Round: 2.5->{roundHalfEven} 3.5->{roundHalfOdd} -2.5->{roundNegative} 2.9->{roundFraction}");
Check(roundHalfEven == (byte)MathF.Round(2.5f) && roundHalfOdd == (byte)MathF.Round(3.5f)
        && roundNegative == (int)MathF.Round(-2.5f) && roundFraction == (byte)MathF.Round(2.9f),
    "Round matches MathF.Round before the cast, including banker's rounding");

var floorPositive = PackUtils.Float.ToByte(2.9f, Pack.Float.Floor);
var floorNegative = PackUtils.Float.ToInt(-2.1f, Pack.Float.Floor);
var floorSByte = PackUtils.Float.ToSByte(-2.9f, Pack.Float.Floor);
Console.WriteLine($"Floor: 2.9->{floorPositive} -2.1->{floorNegative} -2.9->{floorSByte}");
Check(floorPositive == (byte)MathF.Floor(2.9f) && floorNegative == (int)MathF.Floor(-2.1f)
        && floorSByte == (sbyte)MathF.Floor(-2.9f),
    "Floor matches MathF.Floor before the cast");

var normalizeByte = PackUtils.Float.ToByte(0.5f, Pack.Float.Normalize);
var normalizeUShort = PackUtils.Float.ToUShort(0.5f, Pack.Float.Normalize);
var normalizeUInt = PackUtils.Float.ToUInt(0.5f, Pack.Float.Normalize);
Console.WriteLine($"Normalize pack: 0.5->byte {normalizeByte}, ushort {normalizeUShort}, uint {normalizeUInt}");
Check(normalizeByte == 128 && normalizeUShort == 32768 && normalizeUInt == 2147483648u
        && PackUtils.Float.ToByte(1f, Pack.Float.Normalize) == byte.MaxValue
        && PackUtils.Float.ToSByte(1f, Pack.Float.Normalize) == sbyte.MaxValue
        && PackUtils.Float.ToInt(0.5f, Pack.Float.Normalize) == 1073741824,
    "Pack.Float.Normalize clamps to 0..1, multiplies by max+1 and floors");

var doubleNormalizeByte = PackUtils.Double.ToByte(0.5, Pack.Float.Normalize);
var doubleNormalizeInt = PackUtils.Double.ToInt(0.5, Pack.Float.Normalize);
Console.WriteLine($"Normalize pack double: 0.5->byte {doubleNormalizeByte}, int {doubleNormalizeInt}, "
    + $"2.0->sbyte {PackUtils.Double.ToSByte(2.0, Pack.Float.Normalize)}");
Check(doubleNormalizeByte == 127 && doubleNormalizeInt == 1073741823
        && PackUtils.Double.ToSByte(2.0, Pack.Float.Normalize) == -2,
    "Double.Normalize multiplies by max without the +1 or the 0..1 clamp");

var scaleByte = PackUtils.Int.ToByte(int.MaxValue, Pack.IntegerMixed.Clamp);
var scaleSByte = PackUtils.Int.ToSByte(int.MaxValue, Pack.Integer.Scale);
var scaleUShort = PackUtils.UInt.ToUShort(uint.MaxValue, Pack.Integer.Scale);
Console.WriteLine($"Scale: Int.ToByte(max)={scaleByte} Int.ToSByte(max)={scaleSByte} "
    + $"UInt.ToUShort(uint.Max)={scaleUShort}");
Check(scaleByte == byte.MaxValue && scaleSByte == sbyte.MaxValue && scaleUShort == ushort.MaxValue
        && PackUtils.Byte.ToUShort(byte.MaxValue, Unpack.Integer.Scale) == ushort.MaxValue
        && PackUtils.UShort.ToByte(ushort.MaxValue, Pack.Integer.Scale) == byte.MaxValue,
    "Pack.Integer.Scale maps the source range onto the target range with round-to-even");

var unpackCast = PackUtils.Int.ToFloat(-1, Unpack.Float.Cast);
var unpackByte = PackUtils.Byte.ToFloat(byte.MaxValue, Unpack.Float.Normalize);
var unpackSByte = PackUtils.SByte.ToFloat(-127, Unpack.Float.Normalize);
var unpackUInt = PackUtils.UInt.ToFloat(uint.MaxValue, Unpack.Float.Normalize);
Console.WriteLine($"Unpack float: Cast Int(-1)={unpackCast} byte(max)={unpackByte} "
    + $"sbyte(-127)={unpackSByte} uint(max)={unpackUInt}");
Check(unpackCast == -1f && PackUtils.Byte.ToFloat(0, Unpack.Float.Cast) == 0f
        && unpackByte == 1f && unpackSByte == -127f / 128f
        && PackUtils.Short.ToFloat(short.MaxValue, Unpack.Float.Normalize) == 1f
        && PackUtils.Int.ToDouble(int.MaxValue, Unpack.Float.Normalize) == 1d
        && unpackUInt == 2f,
    "Unpack.Float.Cast is the identity and Normalize divides by the source maximum");

var unpackScaleShort = PackUtils.SByte.ToShort(sbyte.MaxValue, Unpack.Integer.Scale);
var unpackScaleInt = PackUtils.Short.ToInt(short.MaxValue, Unpack.Integer.Scale);
Console.WriteLine($"Unpack scale: SByte.ToShort(max)={unpackScaleShort} Short.ToInt(max)={unpackScaleInt}");
Check(unpackScaleShort == short.MaxValue
        && PackUtils.Byte.ToUShort(byte.MaxValue, Unpack.Integer.Scale) == ushort.MaxValue
        && PackUtils.UShort.ToUInt(0, Unpack.Integer.Scale) == 0u,
    "Unpack.Integer.Scale spreads the source range back onto the target range");

var mixedSByte = PackUtils.SByte.ToByte(-1, Unpack.IntegerMixed.Cast);
var mixedUInt = PackUtils.Int.ToUInt(-1, Unpack.IntegerMixed.Cast);
var mixedShort = PackUtils.UShort.ToShort(ushort.MaxValue, Pack.IntegerMixed.Cast);
Console.WriteLine($"Unpack mixed Cast: SByte.ToByte(-1)={mixedSByte} Int.ToUInt(-1)={mixedUInt} "
    + $"UShort.ToShort(65535)={mixedShort}");
Check(mixedSByte == byte.MaxValue && mixedUInt == uint.MaxValue && mixedShort == -1
        && PackUtils.Byte.ToSByte(byte.MaxValue, Pack.IntegerMixed.Cast) == -1,
    "Unpack.IntegerMixed.Cast narrows through the target width without clamping");

// --- Color -----------------------------------------------------------------
byte3 redBytes = Color.Red;
float4 redFloats = Color.Red;
Console.WriteLine($"Color.Red => byte3={redBytes} hex={redBytes.ToHexString()} float4={redFloats}");
Check(redBytes.Equals(new byte3(255, 0, 0)), "Color.Red converts implicitly to byte3");
Check(Near4(redFloats, new float4(1, 0, 0, 1)), "Color.Red converts implicitly to float4 in 0..1");

var hex = byte3.HexColor(0x336699);
Console.WriteLine($"HexColor(0x336699)={hex} ToHexString={hex.ToHexString()}");
Check(hex.Equals(new byte3(0x33, 0x66, 0x99)), "byte3.HexColor unpacks RRGGBB");
Check(hex.ToHexString() == "0x336699", "byte3.ToHexString round-trips the hex value");

var hexFromString = byte3.HexColor("0x336699");
Console.WriteLine($"HexColor(\"0x336699\")={hexFromString}");
Check(hexFromString.Equals(hex), "byte3.HexColor(ReadOnlySpan<char>) accepts 0x plus six hex digits");

try
{
    _ = byte3.HexColor("0x336699FF");
    Console.WriteLine("FAIL: byte3.HexColor accepted a ten-character string");
    Environment.Exit(1);
}
catch (FormatException)
{
    passed++;
    Console.WriteLine("ok: byte3.HexColor(ReadOnlySpan<char>) rejects a ten-character string");
}

byte4 grayBytes = Color.Gray;
Console.WriteLine($"Color.Gray => byte4={grayBytes} float4={(float4)Color.Gray}");
Check(grayBytes.Equals(new byte4(128, 128, 128, 255)), "Color.Gray packs 0.5 onto the byte channel with floor");
Check(Unsafe.SizeOf<Color.Preset>() == 28, "Color.Preset lays out 16 float, 8 ushort and 4 byte bytes end to end");

// --- RandomExtensions ------------------------------------------------------
var random = new Random(20261027);
var scalar = random.NextSingle(4f);
var ranged = random.NextSingle(2f, 3f);
var inCircle = random.NextSinglePointInCircle(2f);
var inBox = random.NextDoublePointInBox(1, 1, 1);
var unit3 = random.NextSingleUnit3();
Console.WriteLine($"NextSingle(4)={scalar} NextSingle(2,3)={ranged} PointInCircle(2)={inCircle}");
Console.WriteLine($"NextDoublePointInBox(1,1,1)={inBox} NextSingleUnit3={unit3} length={unit3.Length()}");
Check(scalar is >= 0f and < 4f, "RandomExtensions.NextSingle(max) stays below the maximum");
Check(ranged is >= 2f and < 3f, "RandomExtensions.NextSingle(min, max) stays inside the range");
Check(inCircle.Length() <= 2f + Tolerance, "RandomExtensions.NextSinglePointInCircle stays inside the radius");
Check(inBox.X is >= 0d and < 1d && inBox.Y is >= 0d and < 1d && inBox.Z is >= 0d and < 1d,
    "RandomExtensions.NextDoublePointInBox stays inside the box");
Check(Near(unit3.Length(), 1f, 1e-4f), "RandomExtensions.NextSingleUnit3 returns a unit vector");

try
{
    _ = random.NextSingle(-1f);
    Console.WriteLine("FAIL: RandomExtensions.NextSingle accepted a negative maximum");
    Environment.Exit(1);
}
catch (ArgumentOutOfRangeException)
{
    passed++;
    Console.WriteLine("ok: RandomExtensions.NextSingle throws ArgumentOutOfRangeException on a negative maximum");
}

static bool LessThan<T>(T x, T y)
    where T : IComparisonOperators<T, T, bool>
{
    return x < y;
}

Console.WriteLine($"all numerics checks passed ({passed} checks)");
