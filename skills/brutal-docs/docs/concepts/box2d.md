# Box2D rigid bodies

**Subsystem:** `box2d`
**Libraries:** `Brutal.Box2D` (`Brutal.Box2DApi`)
**Sample:** [`samples/Docs/DocsBox2D.cs`](../../samples/Docs/DocsBox2D.cs) pinned to `Ahwoo.Brutal.Box2D@2026.10.2`

**Verification scope:** both (source and `Ahwoo.Brutal.Box2D@2026.10.2`)
**Package differences:** Pinned `Ahwoo.Brutal.Box2D@2026.10.2`: none at the declared type level. The package carries three extra compiler-generated fixed-buffer structs inside `B2Counters` and `B2SimplexCache`, which have no source declaration. No package type is absent from the checkout index.

The checkout has no project files, so this page documents `Brutal.Box2D/` source. **Verified** (`Brutal.Box2D/` tree, no `.csproj` in the repository root). The sample pins `Ahwoo.Brutal.Box2D@2026.10.2` and `Ahwoo.Brutal.Numerics@2026.10.2`. Behavior confirmed by running it is verified against those packages on Windows x64, not against this checkout.

## Purpose

`Brutal.Box2D` binds native Box2D and exposes it as a managed handle model. It creates a simulation world, adds static and dynamic bodies with polygon, circle, capsule, segment, or chain shapes, steps the world at a fixed rate, joins bodies with eight joint types, and answers overlap, ray, and shape queries. **Verified** (`Brutal.Box2D/Box2D.gen.cs`, `CreateWorld`, `WorldStep`, `WorldCastRay`, `WorldOverlapAabb`; `Brutal.Box2D/Structs.gen.cs`, `B2World.CreateBody`, `B2Body.CreatePolygonShape`, `B2World.CreateRevoluteJoint`).

The redistributed native library is Box2D 3.1.1, MIT licensed, shipped as `box2d.dll`, `libbox2d.so`, or `libbox2d.dylib`. **Verified** (`Brutal.Box2D/LICENSES/BRUTAL-BOX2D-THIRD-PARTY-NOTICES.txt`, "Box2D 3.1.1"). The sample printed `Box2D version 3.1.1` from `Box2D.GetVersion()`. **Verified against the package**.

Two layers exist. Generated code covers the native entry points, the interop structs, the enums, the delegates, and one forwarding instance method per native world, body, shape, chain, and joint function. Hand-written code covers the native library load, the null and equality semantics of the handles, the native-backed `Default` fields, and the `B2Rot` and `B2Transform` constructors. **Verified** (`Brutal.Box2D/Box2D.gen.cs`, `Brutal.Box2D/Structs.gen.cs`, `Brutal.Box2D/Enumerations.gen.cs`, `Brutal.Box2D/Typedefs.gen.cs`, `Brutal.Box2D/Box2D.cs`, `Brutal.Box2D/B2Joint.cs`, `Brutal.Box2D/Structs.cs`).

The sample built and ran with `dotnet build samples/Docs/DocsBox2D.cs` and `dotnet run samples/Docs/DocsBox2D.cs`, exit code 0, `ALL CHECKS PASSED`. It dropped a 1x1 dynamic box from `y = 5` onto a static ground, stepped 300 times at 1/60 s with four sub-steps, and read the resting position `(0.0000, 0.4999)`. **Verified against the package**.

## Key types

| Type | Namespace | Role | Evidence |
| --- | --- | --- | --- |
| `Box2D` | `Brutal.Box2DApi` | Static entry point. The static constructor loads the native library and installs a `DllImportResolver`, and `CreateWorld` is the only public object-graph creation function. | **Verified** (`Brutal.Box2D/Box2D.cs`, `Box2D` static constructor; `Brutal.Box2D/Box2D.gen.cs`, `CreateWorld`) |
| `B2World` | `Brutal.Box2DApi` | Record struct handle for one world. Creates bodies and joints, steps, draws, queries, and reads events and counters. | **Verified** (`Brutal.Box2D/Structs.gen.cs`, `B2World`) |
| `B2Body` | `Brutal.Box2DApi` | Record struct handle for one body. Transform, velocity, forces, mass, sleep state, shape factories, and contact data. | **Verified** (`Brutal.Box2D/Structs.gen.cs`, `B2Body`) |
| `B2Shape` | `Brutal.Box2DApi` | Record struct handle for one shape. Geometry accessors, material, filter, queries, and contact data. | **Verified** (`Brutal.Box2D/Structs.gen.cs`, `B2Shape`) |
| `B2Chain` | `Brutal.Box2DApi` | Record struct handle for one chain of segments. Segment access and per-chain material. | **Verified** (`Brutal.Box2D/Structs.gen.cs`, `B2Chain`) |
| `B2Joint` and the eight subclasses | `Brutal.Box2DApi` | Class handle for one joint. `B2Joint` holds the anchors, constraint force, and tuning, and each subclass adds its own limits, springs, and motors. | **Verified** (`Brutal.Box2D/B2Joint.cs`, `B2Joint`; `Brutal.Box2D/Structs.gen.cs`, `B2DistanceJoint`, `B2RevoluteJoint`) |
| `B2WorldDef`, `B2BodyDef`, `B2ShapeDef`, `B2ChainDef`, the eight joint definitions | `Brutal.Box2DApi` | Definition structs. Each has a native-backed `Default` static field and a parameterless constructor that assigns it. | **Verified** (`Brutal.Box2D/Structs.cs`, the `Default` fields; `Brutal.Box2D/Structs.gen.cs`, `B2WorldDef()`, `B2BodyDef()`) |
| `B2Rot`, `B2Transform` | `Brutal.Box2DApi` | Rotation as a cosine/sine pair and a rigid transform of position and rotation, with `Identity` values and constructors. | **Verified** (`Brutal.Box2D/Structs.cs`, `B2Rot`, `B2Transform`) |
| `IBox2DObject<T>` | `Brutal.Box2DApi` | Contract combining `INullable` and `IEqualityComparer<T>` for the four handle record structs. | **Verified** (`Brutal.Box2D/Structs.cs`, `IBox2DObject<T>`) |
| `B2ContactEvents`, `B2BodyEvents`, `B2SensorEvents` | `Brutal.Box2DApi` | Post-step event buffers holding native pointers and counts. | **Verified** (`Brutal.Box2D/Structs.gen.cs`, the three event structs) |
| `B2Profile`, `B2Counters`, `B2TreeStats` | `Brutal.Box2DApi` | Per-step timings, simulation totals, and query traversal counters. | **Verified** (`Brutal.Box2D/Structs.gen.cs`, `B2World.GetProfile`, `B2World.GetCounters`, `B2World.OverlapAabb`) |

## Lifecycle

1. Touch any `Box2D` member. The static constructor loads `box2dd` in a debug build or `box2d` otherwise from the assembly directory, then installs a `DllImportResolver` that returns that handle for the assembly. **Verified** (`Brutal.Box2D/Box2D.cs`, `Box2D.Dll`, static constructor).
2. Take a definition from its `Default` field, or construct one with `new B2WorldDef { ... }`, which first assigns `this = Default`. The defaults come from the native library. **Verified** (`Brutal.Box2D/Structs.cs`, `B2WorldDef.Default`; `Brutal.Box2D/Structs.gen.cs`, `B2WorldDef()`). The sample read gravity `(0, -10)` from `B2WorldDef.Default`. **Verified against the package**.
3. Call `Box2D.CreateWorld(def)` to get a `B2World`. **Verified** (`Brutal.Box2D/Box2D.gen.cs`, `CreateWorld`). The sample printed `valid True` from `world.IsValid()`. **Verified against the package**.
4. Create a body with `world.CreateBody(new B2BodyDef { Type = ..., Position = ..., Rotation = ... })`. `B2BodyType.Static` is the default type, so a dynamic body must ask for `B2BodyType.Dynamic`. **Verified** (`Brutal.Box2D/Structs.gen.cs`, `B2World.CreateBody`, `B2BodyDef.Type`; the sample printed `Static` for `B2BodyDef.Default.Type` and `Dynamic` after setting the type). **Verified against the package**.
5. Attach shapes with `body.CreatePolygonShape(B2ShapeDef.Default, Box2D.MakeBox(halfWidth, halfHeight))`, or the circle, segment, capsule, and chain equivalents. **Verified** (`Brutal.Box2D/Structs.gen.cs`, `B2Body.CreatePolygonShape`, `B2Body.CreateCircleShape`, `B2Body.CreateChain`; `Brutal.Box2D/Box2D.gen.cs`, `MakeBox`). The polygon, circle, capsule, and segment factories copy the definition and the geometry into the shape. **Verified** (`Brutal.Box2D/Structs.gen.cs`, the `CreatePolygonShape`, `CreateCircleShape`, `CreateCapsuleShape`, and `CreateSegmentShape` comments; `DocsBox2D.cs`, the `shape clone keeps the definition density`, `shape clone keeps the first polygon vertex`, `shape clone keeps the circle radius`, `shape clone keeps the capsule radius`, and `shape clone keeps the segment endpoint` checks). The sample mutated the source `B2ShapeDef`, `B2Polygon`, `B2Circle`, `B2Capsule`, and `B2Segment` after creation and read the stored values back through `B2Shape`.
6. Step the world with `world.Step(timeStep, subStepCount)` in the simulation loop. The sample used 1/60 s and four sub-steps for 300 steps. **Verified** (`Brutal.Box2D/Structs.gen.cs`, `B2World.Step`; the sample settled at `0.4999`). **Verified against the package**.
7. Read the result from the body: `GetPosition`, `GetRotation`, `GetTransform`, `GetLinearVelocity`, `GetMass`, `IsAwake`. **Verified** (`Brutal.Box2D/Structs.gen.cs`, those members; the sample read `GetPosition` and `GetMass`). **Verified against the package**.
8. Read contacts from `body.GetContactData(in contactBuffer[0], contactBuffer.Length)`, or read the transient `world.GetContactEvents()` buffer. **Verified** (`Brutal.Box2D/Structs.gen.cs`, `B2Body.GetContactData`; the sample read one contact with two manifold points and a vertical normal). **Verified against the package**.
9. Join bodies with the world's joint factories, for example `world.CreateRevoluteJoint(new B2RevoluteJointDef { BodyIdA = ..., BodyIdB = ..., LocalAnchorA = ..., LocalAnchorB = ... })`. The result is the concrete joint class. **Verified** (`Brutal.Box2D/Structs.gen.cs`, `B2World.CreateRevoluteJoint`, `B2RevoluteJointDef`; the sample printed `Revolute` from `GetJointType()`). **Verified against the package**.
10. Destroy in the opposite order. `joint.Dispose()`, `shape.Dispose(updateBodyMass)`, `body.Dispose()`, `chain.Dispose()`, then `world.Dispose()`. Destroying a body also destroys its shapes and joints, and destroying the world destroys everything it owns. **Verified** (`Brutal.Box2D/Structs.gen.cs`, `B2Joint.Dispose`, `B2Shape.Dispose`, `B2Body.Dispose`, `B2Chain.Dispose`, `B2World.Dispose`; the sample showed `box`, `boxShape`, `joint`, `ground`, and `groundShape` invalid after their owners were destroyed). **Verified against the package**.

## Interactions

| Direction | Detail | Source |
| --- | --- | --- |
| Uses [core](core.md) | `Bool8` is the return type of every validity and query predicate, and `IBox2DObject<T>` extends `Brutal.INullable`. | **Verified** (`Brutal.Box2D/Structs.cs`, `IBox2DObject<T>`; `Brutal.Box2D/Structs.gen.cs`, `B2World.IsValid`, `B2Shape.TestPoint`; `Brutal.Core/Types/Bool8.cs`, `Bool8`; `Brutal.Core/Interfaces/INullable.cs`, `INullable`) |
| Uses [numerics](numerics.md) | Positions, velocities, forces, AABBs, and polygon vertices are `float2`. `B2Transform` holds a `float2` position and a `B2Rot`, rotations are a cosine/sine pair of floats, and the matrix helpers take `float2x2`. | **Verified** (`Brutal.Box2D/Structs.gen.cs`, `B2Transform.P`, `B2Rot.S`, `B2Aabb`, `B2Polygon`; `Brutal.Box2D/Box2D.gen.cs`, `MulMV`, `Solve22`, `MakeBox`) |
| Uses `Brutal.Numerics` fixed-size wrappers | `float2_8` and `B2ManifoldPoint_2` wrap eight `float2` values and two manifold points so the interop structs keep a fixed layout. | **Verified** (`Brutal.Box2D/Structs.gen.cs`, `float2_8`, `B2ManifoldPoint_2`) |

## Related pages

- [core](core.md)
- [numerics](numerics.md)
- [box2d API](../api/box2d.md)
- [box2d type index](../api/box2d.index.md)
- [box2d enum members](../api/box2d.enums.md)

## Constraints and gotchas

- Only `CreateWorld` is public on the static `Box2D` class for object-graph work. World, body, shape, chain, and joint functions are `internal` and appear as instance methods on the handle types. **Verified** (`Brutal.Box2D/Box2D.gen.cs`, 127 `public static` and 357 `internal static` entry points, with `Dispose`, `WorldStep`, `CreateBody`, `CreatePolygonShape`, `CreateRevoluteJoint`, and `CreateChain` declared `internal`).
- `B2Shape` is not `IDisposable`. It has `Dispose(Bool8 updateBodyMass)` and no parameterless `Dispose`, so a `using` declaration does not compile for a shape. `B2World`, `B2Body`, `B2Chain`, and `B2Joint` are `IDisposable`. **Verified** (`Brutal.Box2D/Structs.gen.cs`, `B2Shape`, `B2World : IDisposable`, `B2Body : IDisposable`, `B2Chain : IDisposable`; `Brutal.Box2D/B2Joint.cs`, `B2Joint : IDisposable`).
- `B2Body.Dispose()` destroys the attached shapes and joints, and their ids stop validating. The sample confirmed the box shape was invalid after `box.Dispose()`. **Verified** (`Brutal.Box2D/Structs.gen.cs`, `B2Body.Dispose`; `dotnet run samples/Docs/DocsBox2D.cs`, `PASS box shape is invalid after body Dispose`).
- `B2World.Dispose()` destroys every remaining body and shape. The sample confirmed the ground body and its shape were invalid after the world was disposed. **Verified against the package** (`dotnet run samples/Docs/DocsBox2D.cs`).
- Handle equality is by `Index1` and `Generation`, and `IsNull()` is true only when both are zero. A recycled index from a later generation therefore compares unequal to the destroyed handle. **Verified** (`Brutal.Box2D/Structs.cs`, `B2World.Equals`, `B2Body.Equals`, `B2Shape.Equals`, `B2Chain.Equals`, `IsNull`).
- `B2Body`, `B2Shape`, and `B2Chain` carry a `World0` field, but their `Equals` ignores it and compares only `Index1` and `Generation`. A body from one world can therefore compare equal to a body from another world that has the same index and generation. **Verified** (`Brutal.Box2D/Structs.cs`, `B2Body.Equals`, `B2Body.GetHashCode`; `Brutal.Box2D/Structs.gen.cs`, `B2Body.World0`).
- `B2Body.GetContactData`, `B2Shape.GetContactData`, `B2Body.GetShapes`, `B2Shape.GetSensorOverlaps`, and `B2Chain.GetSegments` take `in <element>` plus a capacity and write `capacity` elements starting at that address. Pass the first element of an array, not a lone local, when the capacity is above one. **Verified** (`Brutal.Box2D/Box2D.gen.cs`, `BodyGetContactData` and `BodyGetShapes` declare `in` plus `capacity`; `Brutal.Box2D/Structs.gen.cs`, `B2Body.GetContactData`; the sample passed `in contactBuffer[0]` with capacity 8 and read the returned count of 1). **Verified against the package**.
- Contacts are readable with `GetContactData` on the default shape definition. Contact and sensor events are separate buffers. Contact begin events arrive through `world.GetContactEvents()` when either touching shape sets `EnableContactEvents`. Sensor events arrive through `world.GetSensorEvents()` only when both the sensor shape and the visitor shape set `EnableSensorEvents`. **Verified** (`Brutal.Box2D/Structs.gen.cs`, `B2ShapeDef.EnableContactEvents` and `EnableSensorEvents`; `DocsBox2D.cs`, the `contact events stay empty with default shape flags`, `EnableContactEvents produces a begin event`, `sensor events stay empty when only the sensor enables them`, `sensor events stay empty when only the visitor enables them`, and `sensor events appear when both shapes enable them` checks). The sample also read one contact with `B2ShapeDef.Default`. **Verified against the package** for `GetContactData`.
- Bodies created by a shape factory report no contact until a step runs. **Verified** (`Brutal.Box2D/Structs.gen.cs`, `B2Body.CreatePolygonShape` comment; `DocsBox2D.cs`, the `a shape factory creates no contact before the next step` check). The sample then asserts a touching contact in that world after one `Step`. **Verified** (`DocsBox2D.cs`, the `the overlapping pair touches after one step` check).
- `B2WorldDef` exposes friction, restitution, enqueue-task, and finish-task callbacks as set-only properties that store `Marshal.GetFunctionPointerForDelegate(value)` and keep no managed reference. **Verified** (`Brutal.Box2D/Structs.gen.cs`, `FrictionCallbackCallback`, `RestitutionCallbackCallback`, `EnqueueTaskCallback`, `FinishTaskCallback`).
- `Box2D.SetAllocator`, `Box2D.SetAssertFcn`, and `Box2D.SetLengthUnitsPerMeter` act on the native library for the whole process, because they take no world or body handle. **Verified** (`Brutal.Box2D/Box2D.gen.cs`, `SetAllocator`, `SetAssertFcn`, `SetLengthUnitsPerMeter`).
- A debug build resolves `box2dd` and any other configuration resolves `box2d`. A build that mixes configurations with the shipped package fails at load time. **Verified** (`Brutal.Box2D/Box2D.cs`, `Dll`).
- The static constructor comment reads `// Load the GLFW native library` while the code loads `box2d` or `box2dd`. Treat the comment as a copy-paste error. **Verified** (`Brutal.Box2D/Box2D.cs`, static constructor).
- The settling height carries a small penetration. The sample measured `0.4999` for a box with half-height 0.5, so compare with a tolerance rather than exact equality. **Verified against the package** (`dotnet run samples/Docs/DocsBox2D.cs`).
- `GetBodyEvents`, `GetContactEvents`, and `GetSensorEvents` return arrays in world-owned storage. The next `Step` overwrites that storage, so copy any event that must outlive the step. **Verified** (`Brutal.Box2D/Structs.gen.cs`, the pointer fields and the transient remarks on `B2BodyEvents`, `B2ContactEvents`, and `B2SensorEvents`; `DocsBox2D.cs`, the `the step-one event array no longer holds the step-one value`, `the step-two event array reports the value now buffered at the old pointer`, and `the event buffer is reused by the next step` checks).
- `B2DebugDraw` callbacks are raw `nint` function pointers, not typed delegates. `B2DebugDraw.Default` installs native no-op callbacks, so a caller can override a subset. **Verified** (`Brutal.Box2D/Structs.gen.cs`, `B2DebugDraw`; `DocsBox2D.cs`, the `B2DebugDraw.Default installs native callbacks`, `debug draw flags gate the callbacks`, `debug draw invokes the polygon callback`, `debug draw invokes the string callback`, and `debug draw polygon callbacks receive four vertices` checks). The sample installs Cdecl `[UnmanagedCallersOnly]` polygon and string callbacks, enables `DrawBounds`, and asserts one string call and one polygon call per body.
- A world simulates independently, and the native library holds up to 128 worlds per process. A create call with the table full returns a null id, and a disposed slot becomes available again. **Verified** (`Brutal.Box2D/Box2D.gen.cs`, `CreateWorld` comment; `DocsBox2D.cs`, the `128 concurrent worlds are valid`, `the 129th world is rejected`, and `a disposed world slot is reused` checks).
- `Step` should receive a fixed time step, usually 1/60, and usually four sub-steps. **Unverified** (`Brutal.Box2D/Structs.gen.cs`, `B2World.Step` comment). The sample used those values and the box settled at `0.4999`. **Verified against the package** for that pair of values.

## Minimal example

```csharp
var worldDef = B2WorldDef.Default;
var world = Box2D.CreateWorld(worldDef);

// A static ground whose top surface is at y = 0.
var ground = world.CreateBody(new B2BodyDef { Position = new float2(0, -0.5f) });
var groundShape = ground.CreatePolygonShape(B2ShapeDef.Default, Box2D.MakeBox(10, 0.5f));

// A 1x1 dynamic box, five units above the ground.
var box = world.CreateBody(new B2BodyDef { Type = B2BodyType.Dynamic, Position = new float2(0, 5) });
var boxShape = box.CreatePolygonShape(B2ShapeDef.Default, Box2D.MakeBox(0.5f, 0.5f));

const float TimeStep = 1.0f / 60.0f;
const int SubSteps = 4;
const int Steps = 300;

var contactBuffer = new B2ContactData[8];
var contactCount = 0;
for (var step = 0; step < Steps; step++)
{
    world.Step(TimeStep, SubSteps);
    contactCount = box.GetContactData(in contactBuffer[0], contactBuffer.Length);
}

var position = box.GetPosition();
Check("box final height is 0.5", MathF.Abs(position.Y - 0.5f) < 0.01f, position.Y.ToString("F4"));
Check("box reports a contact after settling", contactCount > 0, contactCount.ToString());

world.Dispose();
```

The full sample also checks the default definitions, the joint lifecycle, that every handle becomes invalid when its owner is destroyed, the clone, event-flag, world-table, and debug-draw probes, then prints each result: [`samples/Docs/DocsBox2D.cs`](../../samples/Docs/DocsBox2D.cs). It built and ran with `dotnet build samples/Docs/DocsBox2D.cs` and `dotnet run samples/Docs/DocsBox2D.cs`. **Verified against the package** (exit code 0, `ALL CHECKS PASSED`).

## Inferences

| Claim | Evidence | Confidence |
| --- | --- | --- |
| A delegate assigned to a `B2WorldDef` callback property must be rooted by the caller for as long as the world runs, because collection would leave the stored function pointer dangling. | The four properties store `Marshal.GetFunctionPointerForDelegate(value)` in pointer fields and keep no managed reference. Collection timing cannot be forced deterministically in a sample. | high |
| The Windows run generalizes to Linux and macOS, since the only configuration difference is the native library file name. | `Dll` is `box2d` in both cases and the notice names `.so` and `.dylib`; only Windows x64 was run. | medium |
