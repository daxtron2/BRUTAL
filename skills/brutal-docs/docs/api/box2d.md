# Brutal.Box2D API

**Namespace:** `Brutal.Box2DApi`
**Library:** `Brutal.Box2D`
**Package version:** `2026.10.2` (sample only)

**Verification scope:** both (source and `Ahwoo.Brutal.Box2D@2026.10.2`)
**Package differences:** Pinned `Ahwoo.Brutal.Box2D@2026.10.2`: none at the declared type level. `compare_types.py` reports 104 types in the checkout index and 107 in the package. The three extra package types are compiler-generated fixed-buffer structs, `B2Counters.<ColorCounts>e__FixedBuffer`, `B2SimplexCache.<IndexA>e__FixedBuffer`, and `B2SimplexCache.<IndexB>e__FixedBuffer`, which have no source declaration. No package type is absent from the checkout index.

The checkout has no project files, so this page documents `Brutal.Box2D/` source. **Verified** (`Brutal.Box2D/` tree, no `.csproj` in the repository root). `samples/Docs/DocsBox2D.cs` pins `Ahwoo.Brutal.Box2D@2026.10.2` and `Ahwoo.Brutal.Numerics@2026.10.2`. Results quoted from running it are verified against those packages, not against this checkout.

The package redistributes Box2D 3.1.1 under the MIT licence, shipped as `box2d.dll`, `libbox2d.so`, or `libbox2d.dylib`. **Verified** (`Brutal.Box2D/LICENSES/BRUTAL-BOX2D-THIRD-PARTY-NOTICES.txt`, "Box2D 3.1.1"). The sample printed `Box2D version 3.1.1` from `Box2D.GetVersion()`. **Verified against the package** (`dotnet run samples/Docs/DocsBox2D.cs`).

## Hand-written types

### Namespace `Brutal.Box2DApi`

#### `Box2D`

```csharp
public static partial class Box2D
{
    private const string Dll = "box2dd" | "box2d";   // DEBUG | otherwise
    static Box2D();
}
```

- **Parameters:** None. The type has no public instance surface and no other hand-written members.
- **Returns:** Not applicable.
- **Behavior:** The static constructor calls `NativeLibrary.Load(Dll, typeof(Box2D).Assembly, DllImportSearchPath.AssemblyDirectory)` once, then installs `NativeLibrary.SetDllImportResolver` on the `Brutal.Box2D` assembly. The resolver ignores the requested library name and returns the handle loaded by the constructor. The whole native surface is reached through that one handle, so every generated `[LibraryImport(Dll, ...)]` wrapper resolves to the same library.
- **Threading or ordering:** The load and the resolver install run once, on first use of any `Box2D` member, on the calling thread. The class holds no other static state.
- **Exceptions:** Load failure surfaces as the exception thrown by `NativeLibrary.Load`, typically `DllNotFoundException`.
- **Verified** (`Brutal.Box2D/Box2D.cs`, `Box2D.Dll`, `Box2D` static constructor). The sample called `Box2D.GetVersion()` and `Box2D.CreateWorld` and the native calls succeeded. **Verified against the package** (`dotnet run samples/Docs/DocsBox2D.cs` printed `Box2D version 3.1.1`).

The file comment above the load reads `// Load the GLFW native library`, which names a different project. The code loads `box2dd` or `box2d`. **Verified** (`Brutal.Box2D/Box2D.cs`, static constructor comment and `Dll` constant). Treat the comment as a copy-paste error.

#### `IBox2DObject<T>`

```csharp
public interface IBox2DObject<T> : INullable, IEqualityComparer<T> { }
```

- **Behavior:** Marker contract for the four handle record structs. It carries no members of its own. It combines `Brutal.INullable` with `IEqualityComparer<T>`, so every handle supplies `IsNull()`, `Equals(T, T)`, and `GetHashCode(T)`.
- **Verified** (`Brutal.Box2D/Structs.cs`, `IBox2DObject<T>`; `Brutal.Core/Interfaces/INullable.cs`, `INullable`).

#### `B2World`, `B2Body`, `B2Shape`, `B2Chain`

```csharp
public readonly partial record struct B2World : IBox2DObject<B2World>
public readonly partial record struct B2Body : IBox2DObject<B2Body>
public readonly partial record struct B2Shape : IBox2DObject<B2Shape>
public readonly partial record struct B2Chain : IBox2DObject<B2Chain>
```

- **Parameters:** None for the hand-written members.
- **Returns:** `IsNull()` returns `bool`. `Equals(T x, T y)` returns `bool`. `GetHashCode(T obj)` returns `int`.
- **Behavior:** The hand-written part adds null and equality semantics to the generated handle layout. `IsNull()` is `Index1 == 0 && Generation == 0`. `Equals` compares `Index1` and `Generation`. `GetHashCode` combines the same two fields. `B2World` is 4 bytes with `ushort Index1` and `ushort Generation`. `B2Body`, `B2Shape`, and `B2Chain` are 8 bytes with `int Index1`, `ushort World0`, and `ushort Generation`.
- **Threading or ordering:** The members are pure field reads. No synchronization.
- **Verified** (`Brutal.Box2D/Structs.cs`, `B2World`, `B2Body`, `B2Shape`, `B2Chain`; `Brutal.Box2D/Structs.gen.cs`, the handle field blocks and their `[StructLayout(LayoutKind.Explicit, ...)]` attributes, `Size = 4` for `B2World` and `Size = 8` for the other three). The sample printed `B2Shape { Index1 = 1, World0 = 0, Generation = 1 }` and `B2Body { Index1 = 1, World0 = 0, Generation = 1 }`. **Verified against the package**.

The record struct also generates `Equals(object)`, `==`, `!=`, and `GetHashCode()` over every field, in addition to the explicitly declared comparer members. **Verified** (`Brutal.Box2D/Structs.cs`, the `record struct` declarations; `Brutal.Box2D/Structs.gen.cs`, the generated handle fields).

#### `B2Joint`

```csharp
[NativeMarshalling(typeof(B2JointMarshaller<B2Joint>))]
public partial class B2Joint : IBox2DObject<B2Joint>
{
    [FieldOffset(0)] internal ulong InteropValue;
    public bool IsNull();
    public bool Equals(B2Joint? x, B2Joint? y);
    public int GetHashCode(B2Joint obj);
}
```

- **Parameters:** `Equals` takes two joints, either of which may be `null`. `GetHashCode` takes one joint.
- **Returns:** `IsNull()` is `InteropValue == 0`. `Equals` is `true` when both are `null`, `false` when exactly one is `null`, and otherwise compares `InteropValue`. `GetHashCode` is `0` for a null joint and the hash of `InteropValue` otherwise.
- **Behavior:** The base joint is a class, not a struct, and every concrete joint type derives from it. The `B2JointMarshaller<T>` custom marshaller converts a null managed reference to the pointer-sized value 0 and converts 0 back to `null`. Joints are therefore nullable and compare by address.
- **Threading or ordering:** Pure field reads. No synchronization.
- **Verified** (`Brutal.Box2D/B2Joint.cs`, `B2Joint`, `B2JointMarshaller<T>`).

`B2JointMarshaller<T>` is `internal`, so it does not appear in the type index. It is registered for `B2Joint` and for each of the eight concrete joint classes. **Verified** (`Brutal.Box2D/B2Joint.cs`, the `[CustomMarshaller]` attributes).

#### `B2Rot`

```csharp
public partial struct B2Rot
{
    public static readonly B2Rot Identity;   // new(0), so S = 0 and C = 1
    public B2Rot(float sine, float cosine);
    public B2Rot(float angle);               // S = sin(angle), C = cos(angle)
}
```

- **Parameters:** The two-argument constructor takes sine then cosine. The one-argument constructor takes an angle in radians.
- **Returns:** A rotation holding `S` and `C`.
- **Behavior:** A rotation is a cosine/sine pair. The one-argument constructor calls `MathF.Sin` and `MathF.Cos` on the angle.
- **Verified** (`Brutal.Box2D/Structs.cs`, `B2Rot.Identity`, `B2Rot(float, float)`, `B2Rot(float)`; `Brutal.Box2D/Structs.gen.cs`, `B2Rot.S`, `B2Rot.C`). The sample printed `s 0, c 1` for `B2Rot.Identity`. **Verified against the package**.

#### `B2Transform`

```csharp
public partial struct B2Transform
{
    public static readonly B2Transform Identity;   // new(float2.Zero, B2Rot.Identity)
    public B2Transform(float2 p, B2Rot q);
}
```

- **Parameters:** A position and a rotation.
- **Returns:** A transform holding `P` and `Q`.
- **Behavior:** The two-argument constructor assigns the fields directly. `Identity` is the origin with the identity rotation.
- **Verified** (`Brutal.Box2D/Structs.cs`, `B2Transform.Identity`, `B2Transform(float2, B2Rot)`; `Brutal.Box2D/Structs.gen.cs`, `B2Transform.P`, `B2Transform.Q`).

#### `Default` fields

Seventeen definition structs carry a public `static readonly` `Default` field:

```csharp
public static readonly B2BodyDef Default = Box2D.DefaultBodyDef();
```

The same pattern exists on `B2WorldDef`, `B2BodyDef`, `B2ShapeDef`, `B2ChainDef`, `B2Filter`, `B2QueryFilter`, `B2SurfaceMaterial`, `B2DebugDraw`, `B2ExplosionDef`, and the eight joint definitions. Each field is initialized by calling the matching internal `Box2D.Default*()` entry point, so the values come from the native library, not from C# literals. **Verified** (`Brutal.Box2D/Structs.cs`, the seventeen `Default` fields; `Brutal.Box2D/Box2D.gen.cs`, `DefaultWorldDef`, `DefaultBodyDef`, `DefaultShapeDef`, `DefaultChainDef`, `DefaultFilter`, `DefaultQueryFilter`, `DefaultSurfaceMaterial`, `DefaultDebugDraw`, `DefaultExplosionDef`, and the eight joint defaults).

The sample read four of them: gravity `(0, -10)`, `B2BodyDef.Default.Type` `Static`, `B2ShapeDef.Default.Density` `1`, and `B2Rot.Identity` `(0, 1)`. **Verified against the package** (`dotnet run samples/Docs/DocsBox2D.cs`).

## Generated bindings

Generator: `Brutal.Box2D.Generate`. Every generated file header names it and states that changes belong in the generation rules. **Verified** (`Brutal.Box2D/Box2D.gen.cs`, file header; `Brutal.Box2D/Structs.gen.cs`, file header; `Brutal.Box2D/Enumerations.gen.cs`, file header; `Brutal.Box2D/Typedefs.gen.cs`, file header).

Native source: the Box2D 3.1.1 C API. Each generated wrapper declares `[LibraryImport(Dll, EntryPoint = "b2...")]`, and the entry point names match the upstream `b2` functions. **Verified** (`Brutal.Box2D/Box2D.gen.cs`, `CreateWorld`, `WorldStep`, `BodyCreatePolygonShape`; `Brutal.Box2D/LICENSES/BRUTAL-BOX2D-THIRD-PARTY-NOTICES.txt`).

The generated code supplies the entry points, the interop structs, the five enums, the sixteen delegates, and instance methods on the handle types. The hand-written `Box2D.cs`, `B2Joint.cs`, and `Structs.cs` add the native load, the null and equality semantics, the `Default` fields, and the `B2Rot` and `B2Transform` constructors. **Verified** (`Brutal.Box2D/`, the seven files in the library folder).

The index lists 104 public types: 68 structs, 16 delegates, 10 classes, 5 enums, 4 record structs, and 1 interface. **Verified** (`python docs/tools/gen_type_index.py Brutal.Box2D` output; `docs/api/box2d.index.md`).

### Static entry points

`Box2D` declares 127 `public static unsafe partial` members and 357 `internal static unsafe partial` members. **Verified** (`Brutal.Box2D/Box2D.gen.cs`, counted declarations).

| Group | Public members | Notes |
| --- | --- | --- |
| Version and process state | `GetVersion`, `GetByteCount`, `GetTicks`, `GetMilliseconds`, `GetMillisecondsAndReset`, `SetAllocator`, `SetAssertFcn`, `SetLengthUnitsPerMeter`, `GetLengthUnitsPerMeter` | Process-wide. `SetAllocator` and `SetAssertFcn` install native callbacks. |
| Scalar and vector math | `MinInt`, `MaxInt`, `AbsInt`, `ClampInt`, `MinFloat`, `MaxFloat`, `AbsFloat`, `ClampFloat`, `Atan2`, `ComputeCosSin`, `Dot`, `Cross`, `CrossVS`, `CrossSV`, `LeftPerp`, `RightPerp`, `Add`, `Sub`, `Neg`, `Lerp`, `Mul`, `MulSV`, `MulAdd`, `MulSub`, `Abs`, `Min`, `Max`, `Clamp`, `Length`, `Distance`, `Normalize`, `IsNormalized`, `GetLengthAndNormalize`, `LengthSquared`, `DistanceSquared` | Take and return `float2`. |
| Rotations | `NormalizeRot`, `IntegrateRotation`, `MakeRot`, `ComputeRotationBetweenUnitVectors`, `IsNormalizedRot`, `NLerp`, `ComputeAngularVelocity`, `MulRot`, `InvMulRot`, `RelativeAngle`, `UnwindAngle`, `RotateVector`, `InvRotateVector` | Take and return `B2Rot`. |
| Transforms and matrices | `TransformPoint`, `InvTransformPoint`, `MulTransforms`, `InvMulTransforms`, `MulMV`, `GetInverse22`, `Solve22` | Use `B2Transform` and `float2x2`. |
| Geometry builders | `MakePolygon`, `MakeOffsetPolygon`, `MakeOffsetRoundedPolygon`, `MakeSquare`, `MakeBox`, `MakeRoundedBox`, `MakeOffsetBox`, `MakeOffsetRoundedBox`, `MakeAabb`, `MakeProxy`, `MakeOffsetProxy`, `TransformPolygon`, `ComputeHull`, `ValidateHull` | `MakeBox(halfWidth, halfHeight)` returns a `B2Polygon`. |
| Mass, bounds, and containment | `ComputeCircleMass`, `ComputeCapsuleMass`, `ComputePolygonMass`, `ComputeCircleAabb`, `ComputeCapsuleAabb`, `ComputePolygonAabb`, `ComputeSegmentAabb`, `PointInCircle`, `PointInCapsule`, `PointInPolygon` | |
| Casts, distance, and time of impact | `RayCastCircle`, `RayCastCapsule`, `RayCastSegment`, `RayCastPolygon`, `ShapeCastCircle`, `ShapeCastCapsule`, `ShapeCastSegment`, `ShapeCastPolygon`, `ShapeCast`, `SegmentDistance`, `ShapeDistance`, `TimeOfImpact`, `GetSweepTransform`, `IsValidRay` | |
| Manifolds | `CollideCircles`, `CollideCapsuleAndCircle`, `CollideSegmentAndCircle`, `CollidePolygonAndCircle`, `CollideCapsules`, `CollideSegmentAndCapsule`, `CollidePolygonAndCapsule`, `CollidePolygons`, `CollideSegmentAndPolygon`, `CollideChainSegmentAndCircle`, `CollideChainSegmentAndCapsule`, `CollideChainSegmentAndPolygon` | |
| Validation | `IsValidFloat`, `IsValidVec2`, `IsValidRotation`, `IsValidAabb`, `IsValidPlane` | Return `Bool8`. |
| Character movement | `SolvePlanes`, `ClipVector` | Plane solving for capsule movers. |
| World creation | `CreateWorld` | The only object-graph creation function left public. |

Every other native function is `internal` and appears only as an instance method on a handle type. That includes world destruction, stepping, drawing, queries, body and shape creation, joint creation, and chain creation. **Verified** (`Brutal.Box2D/Box2D.gen.cs`, `Dispose`, `WorldStep`, `WorldDraw`, `WorldCastRay`, `CreateBody`, `CreatePolygonShape`, `CreateRevoluteJoint`, `CreateChain` all declared `internal`; `Brutal.Box2D/Structs.gen.cs`, the forwarding instance methods).

### Handle types and their instance members

| Type | Kind | Created by | Instance members | Destruction |
| --- | --- | --- | --- | --- |
| `B2World` | record struct | `Box2D.CreateWorld` | 50, including `Step`, `Draw`, `GetBodyEvents`, `GetSensorEvents`, `GetContactEvents`, `OverlapAabb`, `OverlapShape`, `CastRay`, `CastRayClosest`, `CastShape`, `CastMover`, `CollideMover`, `SetGravity`, `GetGravity`, `Explode`, `GetProfile`, `GetCounters`, `CreateBody`, and the eight `Create*Joint` factories | `Dispose()`, `IDisposable` |
| `B2Body` | record struct | `world.CreateBody` | 67, including `GetTransform`, `SetTransform`, `GetPosition`, `GetRotation`, `ApplyForce`, `ApplyLinearImpulse`, `GetMass`, `IsAwake`, `SetAwake`, `GetShapeCount`, `GetShapes`, `GetContactCapacity`, `GetContactData`, `ComputeAabb`, and the shape factories `CreateCircleShape`, `CreateSegmentShape`, `CreateCapsuleShape`, `CreatePolygonShape`, `CreateChain` | `Dispose()`, `IDisposable`; destroys attached shapes and joints |
| `B2Shape` | record struct | a body shape factory | 46, including `GetShapeType`, `GetBody`, `GetWorld`, `GetPolygon`, `GetCircle`, `SetDensity`, `SetFriction`, `SetRestitution`, `GetFilter`, `SetFilter`, `TestPoint`, `RayCast`, `GetContactData`, `GetAabb`, `GetMassData`, `GetClosestPoint` | `Dispose(Bool8 updateBodyMass)`; no parameterless `Dispose`, not `IDisposable` |
| `B2Chain` | record struct | `body.CreateChain` | 11: `GetWorld`, `GetSegmentCount`, `GetSegments`, `SetFriction`, `GetFriction`, `SetRestitution`, `GetRestitution`, `SetMaterial`, `GetMaterial`, `IsValid`, `Dispose` | `Dispose()`, `IDisposable` |
| `B2Joint` | class | a world joint factory | 24: `IsValid`, `GetJointType`, `GetBodyA`, `GetBodyB`, `GetWorld`, the local anchor and axis accessors, `GetReferenceAngle`, `SetReferenceAngle`, `GetCollideConnected`, `SetCollideConnected`, `SetUserData`, `GetUserData`, `WakeBodies`, `GetConstraintForce`, `GetConstraintTorque`, `GetLinearSeparation`, `GetAngularSeparation`, `GetConstraintTuning`, `SetConstraintTuning`, `Dispose` | `Dispose()`, `IDisposable` |

All handle instance members forward one-to-one to an internal `Box2D` entry point. **Verified** (`Brutal.Box2D/Structs.gen.cs`, `B2World`, `B2Body`, `B2Shape`, `B2Chain`, `B2Joint`).

### Joint classes

| Type | Extra members beyond `B2Joint` | Factory |
| --- | --- | --- |
| `B2DistanceJoint` | `SetLength`, `GetLength`, `EnableSpring`, `IsSpringEnabled`, `SetSpringHertz`, `SetSpringDampingRatio`, `GetSpringHertz`, `GetSpringDampingRatio`, `EnableLimit`, `IsLimitEnabled`, `SetLengthRange`, `GetMinLength`, `GetMaxLength`, `GetCurrentLength`, `EnableMotor`, `IsMotorEnabled`, `SetMotorSpeed`, `GetMotorSpeed`, `SetMaxMotorForce`, `GetMaxMotorForce`, `GetMotorForce` | `world.CreateDistanceJoint` |
| `B2FilterJoint` | None | `world.CreateFilterJoint` |
| `B2MotorJoint` | `SetLinearOffset`, `GetLinearOffset`, `SetAngularOffset`, `GetAngularOffset`, `SetMaxForce`, `GetMaxForce`, `SetMaxTorque`, `GetMaxTorque`, `SetCorrectionFactor`, `GetCorrectionFactor` | `world.CreateMotorJoint` |
| `B2MouseJoint` | `SetTarget`, `GetTarget`, `SetSpringHertz`, `GetSpringHertz`, `SetSpringDampingRatio`, `GetSpringDampingRatio`, `SetMaxForce`, `GetMaxForce` | `world.CreateMouseJoint` |
| `B2PrismaticJoint` | `EnableSpring`, `IsSpringEnabled`, `SetSpringHertz`, `GetSpringHertz`, `SetSpringDampingRatio`, `GetSpringDampingRatio`, `SetTargetTranslation`, `GetTargetTranslation`, `EnableLimit`, `IsLimitEnabled`, `GetLowerLimit`, `GetUpperLimit`, `SetLimits`, `EnableMotor`, `IsMotorEnabled`, `SetMotorSpeed`, `GetMotorSpeed`, `SetMaxMotorForce`, `GetMaxMotorForce`, `GetMotorForce`, `GetTranslation`, `GetSpeed` | `world.CreatePrismaticJoint` |
| `B2RevoluteJoint` | `EnableSpring`, `IsSpringEnabled`, `SetSpringHertz`, `GetSpringHertz`, `SetSpringDampingRatio`, `GetSpringDampingRatio`, `SetTargetAngle`, `GetTargetAngle`, `GetAngle`, `EnableLimit`, `IsLimitEnabled`, `GetLowerLimit`, `GetUpperLimit`, `SetLimits`, `EnableMotor`, `IsMotorEnabled`, `SetMotorSpeed`, `GetMotorSpeed`, `GetMotorTorque`, `SetMaxMotorTorque`, `GetMaxMotorTorque` | `world.CreateRevoluteJoint` |
| `B2WeldJoint` | `SetLinearHertz`, `GetLinearHertz`, `SetLinearDampingRatio`, `GetLinearDampingRatio`, `SetAngularHertz`, `GetAngularHertz`, `SetAngularDampingRatio`, `GetAngularDampingRatio` | `world.CreateWeldJoint` |
| `B2WheelJoint` | `EnableSpring`, `IsSpringEnabled`, `SetSpringHertz`, `GetSpringHertz`, `SetSpringDampingRatio`, `GetSpringDampingRatio`, `EnableLimit`, `IsLimitEnabled`, `GetLowerLimit`, `GetUpperLimit`, `SetLimits`, `EnableMotor`, `IsMotorEnabled`, `SetMotorSpeed`, `GetMotorSpeed`, `SetMaxMotorTorque`, `GetMaxMotorTorque`, `GetMotorTorque` | `world.CreateWheelJoint` |

Each factory returns the concrete joint class for its definition type, and each class carries its own `[NativeMarshalling]` attribute. **Verified** (`Brutal.Box2D/Structs.gen.cs`, the eight joint classes and the `B2World.Create*Joint` factories; `Brutal.Box2D/B2Joint.cs`, the `[CustomMarshaller]` list). The sample created a `B2RevoluteJoint` and read `Revolute` from `GetJointType()`. **Verified against the package**.

### Definition structs

Each definition struct has a parameterless constructor that assigns `this = Default`, so `new B2BodyDef { ... }` starts from native defaults before the object initializer runs. **Verified** (`Brutal.Box2D/Structs.gen.cs`, `B2WorldDef()`, `B2BodyDef()`, `B2ShapeDef()`, `B2ChainDef()`, and the joint definition constructors).

| Type | Fields |
| --- | --- |
| `B2WorldDef` | `Gravity`, `RestitutionThreshold`, `HitEventThreshold`, `ContactHertz`, `ContactDampingRatio`, `MaxContactPushSpeed`, `MaximumLinearSpeed`, `EnableSleep`, `EnableContinuous`, `WorkerCount`, `UserTaskContext`, `UserData`, `InternalValue`, plus set-only callback properties for friction, restitution, enqueue-task, and finish-task |
| `B2BodyDef` | `Type`, `Position`, `Rotation`, `LinearVelocity`, `AngularVelocity`, `LinearDamping`, `AngularDamping`, `GravityScale`, `SleepThreshold`, `Name`, `UserData`, `EnableSleep`, `IsAwake`, `FixedRotation`, `IsBullet`, `IsEnabled`, `AllowFastRotation`, `InternalValue` |
| `B2ShapeDef` | `UserData`, `Material`, `Density`, `Filter`, `IsSensor`, `EnableSensorEvents`, `EnableContactEvents`, `EnableHitEvents`, `EnablePreSolveEvents`, `InvokeContactCreation`, `UpdateBodyMass`, `InternalValue` |
| `B2ChainDef` | `UserData`, `Points`, `Count`, `Materials`, `MaterialCount`, `Filter`, `IsLoop`, `EnableSensorEvents`, `InternalValue` |
| `B2Filter` | `CategoryBits`, `MaskBits`, `GroupIndex` |
| `B2QueryFilter` | `CategoryBits`, `MaskBits` |
| `B2SurfaceMaterial` | `Friction`, `Restitution`, `RollingResistance`, `TangentSpeed`, `UserMaterialId`, `CustomColor` |
| `B2ExplosionDef` | `MaskBits`, `Position`, `Radius`, `Falloff`, `ImpulsePerLength` |
| `B2DistanceJointDef` | `BodyIdA`, `BodyIdB`, `LocalAnchorA`, `LocalAnchorB`, `Length`, `EnableSpring`, `Hertz`, `DampingRatio`, `EnableLimit`, `MinLength`, `MaxLength`, `EnableMotor`, `MaxMotorForce`, `MotorSpeed`, `CollideConnected`, `UserData`, `InternalValue` |
| `B2FilterJointDef` | `BodyIdA`, `BodyIdB`, `UserData`, `InternalValue` |
| `B2MotorJointDef` | `BodyIdA`, `BodyIdB`, `LinearOffset`, `AngularOffset`, `MaxForce`, `MaxTorque`, `CorrectionFactor`, `CollideConnected`, `UserData`, `InternalValue` |
| `B2MouseJointDef` | `BodyIdA`, `BodyIdB`, `Target`, `Hertz`, `DampingRatio`, `MaxForce`, `CollideConnected`, `UserData`, `InternalValue` |
| `B2PrismaticJointDef` | `BodyIdA`, `BodyIdB`, `LocalAnchorA`, `LocalAnchorB`, `LocalAxisA`, `ReferenceAngle`, `TargetTranslation`, `EnableSpring`, `Hertz`, `DampingRatio`, `EnableLimit`, `LowerTranslation`, `UpperTranslation`, `EnableMotor`, `MaxMotorForce`, `MotorSpeed`, `CollideConnected`, `UserData`, `InternalValue` |
| `B2RevoluteJointDef` | `BodyIdA`, `BodyIdB`, `LocalAnchorA`, `LocalAnchorB`, `ReferenceAngle`, `TargetAngle`, `EnableSpring`, `Hertz`, `DampingRatio`, `EnableLimit`, `LowerAngle`, `UpperAngle`, `EnableMotor`, `MaxMotorTorque`, `MotorSpeed`, `DrawSize`, `CollideConnected`, `UserData`, `InternalValue` |
| `B2WeldJointDef` | `BodyIdA`, `BodyIdB`, `LocalAnchorA`, `LocalAnchorB`, `ReferenceAngle`, `LinearHertz`, `AngularHertz`, `LinearDampingRatio`, `AngularDampingRatio`, `CollideConnected`, `UserData`, `InternalValue` |
| `B2WheelJointDef` | `BodyIdA`, `BodyIdB`, `LocalAnchorA`, `LocalAnchorB`, `LocalAxisA`, `EnableSpring`, `Hertz`, `DampingRatio`, `EnableLimit`, `LowerTranslation`, `UpperTranslation`, `EnableMotor`, `MaxMotorTorque`, `MotorSpeed`, `CollideConnected`, `UserData`, `InternalValue` |
| `B2DebugDraw` | Nine draw callbacks (`DrawPolygonFcn` through `DrawStringFcn`), `DrawingBounds`, `UseDrawingBounds`, the `Draw*` boolean flags from `DrawShapes` to `DrawIslands`, and `Context` |

**Verified** (`Brutal.Box2D/Structs.gen.cs`, the field blocks of each definition struct).

`B2DebugDraw` stores each draw callback as an `nint` function pointer. `B2DebugDraw.Default` fills the nine slots with native no-op callbacks, so a caller can override a subset and leave the rest. **Verified** (`Brutal.Box2D/Structs.gen.cs`, `B2DebugDraw`; `Brutal.Box2D/Structs.cs`, `B2DebugDraw.Default`; `DocsBox2D.cs`, the `B2DebugDraw.Default installs native callbacks` and `debug draw flags gate the callbacks` checks). The sample installs Cdecl `[UnmanagedCallersOnly]` polygon and string callbacks, enables `DrawBounds` on a two-body world, and asserts two polygon calls with four vertices and two string calls. **Verified** (`DocsBox2D.cs`, the `debug draw invokes the polygon callback`, `debug draw invokes the string callback`, and `debug draw polygon callbacks receive four vertices` checks).

### Geometry and collision structs

| Type | Fields |
| --- | --- |
| `B2Aabb` | `LowerBound`, `UpperBound` |
| `B2Circle` | `Center`, `Radius` |
| `B2Capsule` | `Center1`, `Center2`, `Radius` |
| `B2Polygon` | `Vertices`, `Normals`, `Centroid`, `Radius`, `Count` |
| `B2Segment` | `Point1`, `Point2` |
| `B2ChainSegment` | `Ghost1`, `Segment`, `Ghost2`, `ChainId` |
| `B2Hull` | `Points`, `Count` |
| `B2ShapeProxy` | `Points`, `Count`, `Radius` |
| `B2Plane` | `Normal`, `Offset` |
| `B2MassData` | `Mass`, `Center`, `RotationalInertia` |
| `B2RayCastInput` | `Origin`, `Translation`, `MaxFraction` |
| `B2ShapeCastInput` | `Proxy`, `Translation`, `MaxFraction`, `CanEncroach` |
| `B2ShapeCastPairInput` | `ProxyA`, `ProxyB`, `TransformA`, `TransformB`, `TranslationB`, `MaxFraction`, `CanEncroach` |
| `B2CastOutput` | `Normal`, `Point`, `Fraction`, `Iterations`, `Hit` |
| `B2RayResult` | `ShapeId`, `Point`, `Normal`, `Fraction`, `NodeVisits`, `LeafVisits`, `Hit` |
| `B2DistanceInput` | `ProxyA`, `ProxyB`, `TransformA`, `TransformB`, `UseRadii` |
| `B2DistanceOutput` | `PointA`, `PointB`, `Normal`, `Distance`, `Iterations`, `SimplexCount` |
| `B2SegmentDistanceResult` | `Closest1`, `Closest2`, `Fraction1`, `Fraction2`, `DistanceSquared` |
| `B2Sweep` | `LocalCenter`, `C1`, `C2`, `Q1`, `Q2` |
| `B2ToiInput` | `ProxyA`, `ProxyB`, `SweepA`, `SweepB`, `MaxFraction` |
| `B2ToiOutput` | `State`, `Fraction` |
| `B2Manifold` | `Normal`, `RollingImpulse`, `Points`, `PointCount` |
| `B2ManifoldPoint` | `Point`, `AnchorA`, `AnchorB`, `Separation`, `NormalImpulse`, `TangentImpulse`, `TotalNormalImpulse`, `NormalVelocity`, `Id`, `Persisted` |
| `B2PlaneResult` | `Plane`, `Point`, `Hit` |
| `B2CollisionPlane` | `Plane`, `PushLimit`, `Push`, `ClipVelocity` |
| `B2PlaneSolverResult` | `Translation`, `IterationCount` |
| `B2SimplexCache` | `Count`, plus `fixed byte IndexA[3]` and `fixed byte IndexB[3]` |
| `B2SimplexVertex` | `WA`, `WB`, `W`, `A`, `IndexA`, `IndexB` |
| `B2Simplex` | `V1`, `V2`, `V3`, `Count` |
| `B2CosSin` | `Cosine`, `Sine` |
| `B2Version` | `Major`, `Minor`, `Revision` |

**Verified** (`Brutal.Box2D/Structs.gen.cs`, the field blocks). `B2CastOutput`, `B2RayResult`, `B2PlaneResult`, and `B2ToiOutput` expose a `Hit` or `State` member that reports whether the query found anything. **Verified** (`Brutal.Box2D/Structs.gen.cs`, those field blocks).

### Event, profile, and tree structs

| Type | Role according to its fields |
| --- | --- |
| `B2BodyEvents` | `B2BodyMoveEvent* MoveEvents` with `MoveCount` |
| `B2BodyMoveEvent` | `Transform`, `BodyId`, `UserData`, `FellAsleep` |
| `B2SensorEvents` | `B2SensorBeginTouchEvent* BeginEvents`, `B2SensorEndTouchEvent* EndEvents`, `BeginCount`, `EndCount` |
| `B2SensorBeginTouchEvent`, `B2SensorEndTouchEvent` | `SensorShapeId`, `VisitorShapeId` |
| `B2ContactEvents` | `BeginEvents`, `EndEvents`, `HitEvents` pointers with `BeginCount`, `EndCount`, `HitCount` |
| `B2ContactBeginTouchEvent` | `ShapeIdA`, `ShapeIdB`, `Manifold` |
| `B2ContactEndTouchEvent` | `ShapeIdA`, `ShapeIdB` |
| `B2ContactHitEvent` | `ShapeIdA`, `ShapeIdB`, `Point`, `Normal`, `ApproachSpeed` |
| `B2ContactData` | `ShapeIdA`, `ShapeIdB`, `Manifold` |
| `B2Profile` | Twenty-two `float` timings, including `Step`, `Pairs`, `Collide`, `Solve`, `IntegrateVelocities`, `SolveImpulses`, and `Bullets` |
| `B2Counters` | `BodyCount`, `ShapeCount`, `ContactCount`, `JointCount`, `IslandCount`, `StackUsed`, `StaticTreeHeight`, `TreeHeight`, `ByteCount`, `TaskCount`, and `fixed int ColorCounts[12]` |
| `B2TreeStats` | `NodeVisits`, `LeafVisits` |
| `B2DynamicTree` | The tree pools, root, free list, and rebuild capacity, with instance methods such as `CreateProxy`, `DestroyProxy`, `MoveProxy`, `Query`, `RayCast`, `ShapeCast`, and `Rebuild` |
| `B2TreeNode` | No public fields |
| `float2_8` | `Items`, an inline array of eight `float2` values |
| `B2ManifoldPoint_2` | `Items`, an inline array of two `B2ManifoldPoint` values |
| `B2Contact` | Empty partial struct |

The event structs carry raw pointers to event arrays in world-owned storage, and the next `Step` overwrites that storage. **Verified** (`Brutal.Box2D/Structs.gen.cs`, `B2BodyEvents`, `B2SensorEvents`, `B2ContactEvents` pointer fields; `DocsBox2D.cs`, the `the step-one event array no longer holds the step-one value`, `the step-two event array reports the value now buffered at the old pointer`, and `the event buffer is reused by the next step` checks). A consumer must copy events that outlive the step.

`B2Contact` is declared as an empty `readonly partial struct` with no members and no generated methods. **Verified** (`Brutal.Box2D/Structs.gen.cs`, `B2Contact`). Contact data is read through `B2Body.GetContactData`, `B2Shape.GetContactData`, or `B2World.GetContactEvents`.

### Enums

Five enums, all `: uint`:

```csharp
public enum B2ToiState : uint
public enum B2BodyType : uint
public enum B2ShapeType : uint
public enum B2JointType : uint
public enum B2HexColor : uint
```

`B2BodyType` declares `Static`, `Kinematic`, `Dynamic`, and `TypeCount`. `B2ShapeType` declares `Circle`, `Capsule`, `Segment`, `Polygon`, `ChainSegment`, and `TypeCount`. `B2JointType` declares `Distance`, `Filter`, `Motor`, `Mouse`, `Prismatic`, `Revolute`, `Weld`, and `Wheel`. `B2ToiState` declares `Unknown`, `Failed`, `Overlapped`, `Hit`, and `Separated`. `B2HexColor` holds 145 named colours with explicit `0xRRGGBB` values. **Verified** (`Brutal.Box2D/Enumerations.gen.cs`, the five declarations). The appendix lists all 168 members with values: [`box2d.enums.md`](box2d.enums.md).

### Delegates

Sixteen unmanaged delegates, all `[UnmanagedFunctionPointer(CallingConvention.Cdecl)]`:

| Delegate | Purpose according to its signature |
| --- | --- |
| `B2AllocFcn`, `B2FreeFcn` | Allocator and free hooks for `SetAllocator` |
| `B2AssertFcn` | Assert hook for `SetAssertFcn`; returning 0 skips the debugger break |
| `B2TaskCallback` | One Box2D task over an index range |
| `B2EnqueueTaskCallback`, `B2FinishTaskCallback` | Task-system hooks named by `B2WorldDef` |
| `B2FrictionCallback`, `B2RestitutionCallback` | Friction and restitution mixing, called from a worker thread |
| `B2CustomFilterFcn`, `B2PreSolveFcn` | World-level contact filter and pre-solve hooks |
| `B2OverlapResultFcn`, `B2CastResultFcn` | World query callbacks; return values control early exit |
| `B2TreeQueryCallbackFcn`, `B2TreeRayCastCallbackFcn`, `B2TreeShapeCastCallbackFcn` | Dynamic-tree query callbacks |
| `B2PlaneResultFcn` | Collision-plane collection for `CollideMover` |

**Verified** (`Brutal.Box2D/Typedefs.gen.cs`, the sixteen delegate declarations and their attributes; `Brutal.Box2D/Box2D.gen.cs`, `SetAllocator`, `SetAssertFcn`, `WorldSetCustomFilterCallback`, `WorldSetPreSolveCallback`). The `B2WorldDef` callback properties store only a function pointer, so the managed delegate is not rooted by the struct. **Verified** (`Brutal.Box2D/Structs.gen.cs`, `FrictionCallbackCallback`, `RestitutionCallbackCallback`, `EnqueueTaskCallback`, `FinishTaskCallback`).

## Skipped public types

| Type | Reason |
| --- | --- |
| None | All 104 index entries are covered by this page. The grouped tables name every generated struct, delegate, class, enum, and record struct. |

## Full type index

[`box2d.index.md`](box2d.index.md) — generated by `python docs/tools/gen_type_index.py Brutal.Box2D --output docs/api/box2d.index.md --enums-output docs/api/box2d.enums.md --command "python docs/tools/gen_type_index.py Brutal.Box2D --output docs/api/box2d.index.md --enums-output docs/api/box2d.enums.md"`.

Full enum member list with values: [`box2d.enums.md`](box2d.enums.md).

## Related pages

- [numerics](../concepts/numerics.md)
- [box2d](../concepts/box2d.md)

## Inferences

| Claim | Evidence | Confidence |
| --- | --- | --- |
| A delegate assigned to a `B2WorldDef` callback property must be rooted by the caller for as long as the world runs, because collection would leave the stored function pointer dangling. | The four properties store `Marshal.GetFunctionPointerForDelegate(value)` in a pointer field and keep no managed reference. Collection timing cannot be forced deterministically in a sample. | high |
