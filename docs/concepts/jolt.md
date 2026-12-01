# Jolt rigid body physics

**Subsystem:** `jolt`
**Libraries:** `Brutal.Jolt` (`Brutal.JoltApi`)
**Sample:** [`samples/Docs/DocsJolt.cs`](../../samples/Docs/DocsJolt.cs) pinned to `Ahwoo.BRUTAL.Jolt@2026.10.4`

**Verification scope:** both (source and `Ahwoo.BRUTAL.Jolt@2026.10.4`)
**Package differences:** Pinned `Ahwoo.BRUTAL.Jolt@2026.10.4`: raw package 716 public types; comparison 447 checkout types and 447 package types; 269 package-only `[InteropHandle]` nested `Handle` types, 0 fixed buffers, 0 checkout-only types, 0 kind mismatches. The type index contains 0 package-only entries. The 269 handles are source-generator output and are listed in [`jolt.generated-types.md`](../api/jolt.generated-types.md).

The checkout has no project files, so this page documents the `Brutal.Jolt/` source. **Verified** (`Brutal.Jolt/` tree; no `.sln` or `.csproj` in the repository root). Behavior confirmed by the sample is verified against the pinned package, not against this checkout. **Verified against the package** (`dotnet build` and `dotnet run samples/Docs/DocsJolt.cs`, 77 checks, exit 0, `ALL CHECKS PASSED`, Windows 10.0.26200, CPU only).

## Purpose

`Brutal.Jolt` binds Jolt Physics for 3D rigid body simulation. It creates a physics system, adds static, kinematic, and dynamic bodies with convex, mesh, height-field, compound, and soft-body shapes, steps the simulation, joins bodies with constraints, drives wheeled and tracked vehicles and characters, and answers ray, shape, and point queries. **Verified** (`Brutal.Jolt/Generated/Classes/PhysicsSystem.gen.cs`, `Create`, `Init`, `Update`; `Brutal.Jolt/Generated/Classes/BodyInterface.gen.cs`, `CreateBody`, `CreateAndAddBody`; `Brutal.Jolt/Generated/Classes/VehicleConstraint.gen.cs`, `Create`; `Brutal.Jolt/Generated/Classes/CharacterVirtual.gen.cs`, `Create`; `Brutal.Jolt/Generated/Classes/NarrowPhaseQuery.gen.cs`; `Brutal.Jolt/Generated/Classes/SoftBodySharedSettings.gen.cs`).

Everything is in one namespace, `Brutal.JoltApi`. **Verified** (`grep '^namespace '` over `Brutal.Jolt/**/*.cs` returns only `Brutal.JoltApi`).

The library is CPU only. It exposes no window, graphics device, or audio type. The sample runs with no hardware selection and asserts only managed and simulation invariants. **Verified** (`Brutal.Jolt/` tree; `samples/Docs/DocsJolt.cs` imports only `Brutal.JoltApi` and `Brutal.Numerics` and printed `ALL CHECKS PASSED`).

Two layers exist.

- **Generated layer.** 623 `.gen.cs` files: 284 class files, 33 struct files, 27 enum files, 276 `PInvoke` files with 3,220 `[LibraryImport]` declarations, the root `Jolt.gen.cs`, `InlineArrays.gen.cs`, and `GlobalUsings.gen.cs`. **Verified** (`Brutal.Jolt/Generated/` file and declaration counts). Of the 284 class files, 269 are `[InteropHandle]` handle structs and 15 are abstract `Managed*` listener bases. **Verified** (`grep -rl '\[InteropHandle\]' Brutal.Jolt/Generated/Classes` returns 269; the remaining files are the 15 `Managed*` classes).
- **Hand-written layer.** 19 files under `Brutal.Jolt/Manual/`: the exception, batched body add, body-state snapshot, closest-point and penetration-depth wrappers, buffering contact listener, convex-object input, the manual factory global and soft-body motion cast, three owned-buffer or span types plus the internal block header, and the shim imports those features need. **Verified** (`Brutal.Jolt/Manual/` file set).

The generated layer has no extension blocks. Every generated wrapper is a static factory or an instance member of a handle or value struct. **Verified** (`grep` for `this`-parameter static methods under `Brutal.Jolt/Generated/` returns 0).

Naming coverage is 10,125 of 10,142 generated symbols, or 99.83%. The 17 exceptions are 15 generated inline-array type names (`byte_4288`, `float3_3`, `StaticArrayVec3_64`, and the like), the field `SoftBodySharedSettings.mInvBind`, and the method `TransformedShape.sGetBodyID`. **Verified** (`docs/api/jolt.exceptions.md`, the coverage line and the 17 rows).

## Key types

Every type in this table is in `Brutal.JoltApi`.

| Type | Role | Evidence |
| --- | --- | --- |
| `PhysicsSystem` | Root simulation object: `Create()`, `Init(...)`, `Update(...)`, body and constraint access, gravity, state save and restore. A handle struct that owns one native system. | **Verified** (`Brutal.Jolt/Generated/Classes/PhysicsSystem.gen.cs`, `Create`, `Init`, `Update`, `GetBodyInterface`, `SetGravity`, `Dispose`) |
| `BodyInterface` | Body operations by ID: create, add, remove, destroy, transforms, velocities, forces, shape changes, and constraint creation. The hand-written part adds `PrepareAddBodies`. | **Verified** (`Brutal.Jolt/Generated/Classes/BodyInterface.gen.cs`, `CreateBody`, `AddBody`, `RemoveBody`, `DestroyBody`, `CreateConstraint`; `Brutal.Jolt/Manual/BodyInterface.PrepareAddBodies.cs`, `PrepareAddBodies`) |
| `Body`, `BodyCreationSettings` | `Body` is a handle to a native body. The ownership of each handle depends on the call that returned it. `BodyCreationSettings` carries shape, position, rotation, motion type, object layer, damping, and material values. | **Verified** (`Brutal.Jolt/Generated/Classes/Body.gen.cs`, `GetID`, `GetMotionType`, `GetShape`, `AddImpulse`; `BodyCreationSettings.gen.cs`, the `Create` overloads and setters) |
| `Shape`, `ShapeSettings`, and the shape families | Reference-counted shape objects and their serializable settings: sphere, box, capsule, tapered capsule, cylinder, tapered cylinder, triangle, plane, convex hull, mesh, height field, compound, decorated, scaled, and offset-centre-of-mass. | **Verified** (`Brutal.Jolt/Generated/Classes/Shape.gen.cs`, `AddRef`, `Release`, `GetRefCount`, `AsBoxShape`; `SphereShape.gen.cs`, `Create`, `GetRadius`; `BoxShapeSettings.gen.cs`, `Create`) |
| `Constraint`, `TwoBodyConstraint`, and the constraint families | Joints and their settings: fixed, point, distance, hinge, slider, cone, swing-twist, six-DOF, path, pulley, gear, and rack-and-pinion. | **Verified** (`Brutal.Jolt/Generated/Classes/Constraint.gen.cs`, `GetSubType`, `Dispose`; `HingeConstraintSettings.gen.cs`, `Create`; `BodyInterface.gen.cs`, `CreateConstraint`; `PhysicsSystem.gen.cs`, `AddConstraint`) |
| `SoftBodySharedSettings`, `SoftBodyCreationSettings`, `SoftBodyMotionProperties` | Soft-body topology, per-instance settings, and per-vertex motion state. `Body.GetMotionProperties()` returns the base type, so the hand-written `AsSoftBodyMotionProperties` reinterprets it. | **Verified** (`Brutal.Jolt/Generated/Classes/SoftBodySharedSettings.gen.cs`, `CreateCube`, `CreateConstraints`; `SoftBodyCreationSettings.gen.cs`, `Create`; `Brutal.Jolt/Manual/Handles.cs`, `AsSoftBodyMotionProperties`) |
| `VehicleConstraint`, `VehicleConstraintSettings`, `WheeledVehicleController`, `TrackedVehicleController`, `MotorcycleController` | Vehicle simulation: wheels, engine, transmission, tracks, collision testers, and controller input. | **Verified** (`Brutal.Jolt/Generated/Classes/VehicleConstraint.gen.cs`, `Create`, `GetController`, `GetWheels`; `VehicleConstraintSettings.gen.cs`, `Create`, `GetWheels`; `WheeledVehicleController.gen.cs`; `TrackedVehicleController.gen.cs`; `MotorcycleController.gen.cs`) |
| `ContactListener`, `ContactEventListener`, `ContactManifold`, `ContactEvent` | Contact callbacks and the hand-written buffering alternative. `ContactEventListener` records events natively and drains them after the step. | **Verified** (`Brutal.Jolt/Generated/Classes/ContactListener.gen.cs`, `OnContactAdded`, `OnContactPersisted`, `OnContactRemoved`; `Brutal.Jolt/Manual/ContactEventListener.cs`, `Drain`; `Brutal.Jolt/Manual/ContactEvent.cs`, `ContactEvent`) |
| `BodyState`, `BodyStateFlags` | One-body snapshot: position, rotation, both velocities, user data, and valid/active flags. Read many at once with `BodyLockInterface.GetBodyStates`. | **Verified** (`Brutal.Jolt/Manual/BodyState.cs`, all fields; `Brutal.Jolt/Generated/Classes/BodyLockInterface.gen.cs`, `GetBodyStates`; sample printed `BodyState is 64 bytes`) |
| `BodyAddBatch` | Owned batch from `BodyInterface.PrepareAddBodies`. `Commit` adds every body under one lock; `Dispose` frees the batch. | **Verified** (`Brutal.Jolt/Manual/BodyAddBatch.cs`; sample committed one body and aborted one uncommitted batch) |
| `NativeArray<T>` | Owned contiguous native buffer copied for a call; dispose it. | **Verified** (`Brutal.Jolt/Manual/NativeArray.cs`; `PhysicsSystem.gen.cs`, `GetBodies` returns `NativeArray<uint>`) |
| `NativeHandleArray<T>`, `NativeHandleSpan<T>` | Owned buffer of value-stored objects exposed as borrowed handles, and the stride-aware borrowed view over a native container. | **Verified** (`Brutal.Jolt/Manual/NativeHandleArray.cs`, `NativeHandleSpan.cs`; `PhysicsScene.gen.cs`, `GetBodies` returns the span; `Shape.gen.cs`, `CollectTransformedShapes` returns the array) |
| `JoltException` | Failure raised when Jolt reports an error or returns a null handle. | **Verified** (`Brutal.Jolt/Manual/JoltException.cs`, `FromLastError`; `SphereShape.gen.cs`, `Create(SphereShapeSettings)` throws it) |
| `ConvexObject`, `Jolt.GetPenetrationDepth` | Input geometry for the GJK/EPA penetration test, plus the hand-written wrapper that validates the EPA tolerance. | **Verified** (`Brutal.Jolt/Manual/ConvexObject.cs`; `Brutal.Jolt/Manual/PenetrationDepth.cs`, `GetPenetrationDepth`; sample printed `ConvexObject is 112 bytes`) |
| `Factory`, `RTTI` | Jolt's type factory and runtime type information. `Factory.Instance` is the global the engine looks up. | **Verified** (`Brutal.Jolt/Manual/Handles.cs`, `Factory.Instance`; `Brutal.Jolt/Generated/Classes/Factory.gen.cs`, `Create`, `Register`) |

## Lifecycle

1. **Load the native library.** The first `[LibraryImport("jolt", ...)]` call resolves `jolt` from the package's `runtimes` folder: `jolt.dll` on Windows x64, `libjolt.so` on Linux x64, `libjolt.dylib` on macOS arm64. The checkout installs no custom resolver. **Verified** (`[LibraryImport("jolt", ...)]` in every import; `grep` for `DllImportResolver` under `Brutal.Jolt/` finds none; restored `Ahwoo.BRUTAL.Jolt.Native@2026.10.4` layout).
2. **Install the allocator, factory, and types.** Call `Jolt.RegisterDefaultAllocator()`, assign `Factory.Instance = Factory.Create()`, then call `Jolt.RegisterTypes()`. The sample does all three before touching any other type. **Verified** (`Brutal.Jolt/Generated/Jolt.gen.cs`, `RegisterDefaultAllocator`, `RegisterTypes`, `UnregisterTypes`; `Brutal.Jolt/Manual/Handles.cs`, `Factory.Instance`; `samples/Docs/DocsJolt.cs`). The requirement itself remains **Unverified**: omitting the allocator or type registration aborts natively, and no public API reports registration state, so the sample only follows the supported order (`samples/Docs/DocsJolt.cs`, the comment above `Factory.Instance`).
3. **Create and initialize the system.** `PhysicsSystem.Create()` returns an uninitialized handle. `Init(maxBodies, numBodyMutexes, maxBodyPairs, maxContactConstraints, broadPhaseLayerInterface, objectVsBroadPhaseLayerFilter, objectLayerPairFilter)` wires the three filter objects. Pass `0` body mutexes to auto-detect. **Verified** (`Brutal.Jolt/Generated/Classes/PhysicsSystem.gen.cs`, `Create`, `Init`; the generated `Init` comment for `numBodyMutexes`; `samples/Docs/DocsJolt.cs` initializes a 16-body system with a one-layer table).
4. **Create bodies.** Build a shape or shape settings, then `BodyCreationSettings.Create(shape, position, rotation, motionType, objectLayer)`. `BodyInterface.CreateBody` creates an ID without adding it; `AddBody(id, activation)` adds it; `CreateAndAddBody(settings, activation)` does both. **Verified** (`BodyInterface.gen.cs`, those three members; `BodyCreationSettings.gen.cs`, `Create`; `samples/Docs/DocsJolt.cs` creates a body and checks `IsAdded` before and after a batch).
5. **Add many bodies as a batch, optionally off-thread.** `BodyInterface.PrepareAddBodies(ids)` prepares the whole set, then `BodyAddBatch.Commit(activation)` adds them under one lock. The commit lock is **Verified** (`Brutal.Jolt/Manual/BodyAddBatch.cs`, `Commit`; `samples/Docs/DocsJolt.cs`). The IDs are copied and the prepare step can run off the main thread: the sample prepares two bodies on a worker, overwrites the caller's array, commits, and sees both bodies added. **Verified against the package** (`samples/Docs/DocsJolt.cs`, `PrepareAddBodies can run on a background thread`, `reusing the ID array after prepare still adds both bodies`). Preparing concurrently with `Update` is not exercised, so the source remark that prepare touches nothing the simulation reads remains **Unverified** (`Brutal.Jolt/Manual/BodyInterface.PrepareAddBodies.cs`, `PrepareAddBodies`).
6. **Step the simulation.** `PhysicsSystem.Update(deltaTime, collisionSteps, tempAllocator, jobSystem)` runs collision detection and integration and returns a `PhysicsUpdateError` mask. Use a `TempAllocatorImpl` or `TempAllocatorMalloc` and a `JobSystemSingleThreaded` or `JobSystemThreadPool` created for the system. **Verified** (`PhysicsSystem.gen.cs`, `Update`; `TempAllocatorImpl.gen.cs`, `Create`; `JobSystemThreadPool.gen.cs`, `Create`; the `HelloJolt` sample follows this call shape).
7. **Read state.** Use `BodyInterface` getters per body, or `BodyLockInterface.GetBodyStates(ids, states)` for many bodies under one lock. The returned `BodyState` carries position, rotation, both velocities, user data, and flags. Container-returning calls hand back owned buffers or borrowed spans. **Verified** (`BodyLockInterface.gen.cs`, `GetBodyStates`; `Brutal.Jolt/Manual/BodyState.cs`; `PhysicsSystem.gen.cs`, `GetBodies`; `PhysicsScene.gen.cs`, `GetBodies`).
8. **Read contact events.** Either subclass a generated `Managed*` listener, or install a `ContactEventListener` with `PhysicsSystem.SetContactListener(listener.Handle)` and drain it between updates. The buffering listener records the selected kinds, drains oldest first, leaves what does not fit, and counts lost events in `Dropped`: the sample buffers an older and a newer `Added` event, drains one at a time, then fills a capacity-2 listener and observes `Dropped` grow without draining. **Verified against the package** (`samples/Docs/DocsJolt.cs`, `Drain copies the oldest event and leaves the rest`, `Drain copies one event and reports the leftover count`, `the listener buffer fills to Capacity when it is not drained`, `events past Capacity are lost and counted in Dropped`, `the listener has no pending event before the first update`, `one update with overlapping bodies records one Added event`, `Drain empties the buffer and Pending reaches zero`). **Verified** (`PhysicsSystem.gen.cs`, `SetContactListener`; `Brutal.Jolt/Manual/ContactEventListener.cs`, `Drain`, `Dropped`, the implicit `ContactListener` conversion; `ContactListener.gen.cs`, `Create`). The deterministic buffer boundary — empty before the first update, filled by one update of overlapping bodies, emptied by `Drain` — is **Verified against the package**. Calling `Drain`, `Clear`, or `Pending` concurrently with an update and the worker-thread callback claim are not exercised and remain **Unverified**.
9. **Remove and destroy bodies.** Bodies are IDs, not `IDisposable`. Call `BodyInterface.RemoveBody(id)` then `DestroyBody(id)` before disposing the system. **Verified** (`BodyInterface.gen.cs`, `RemoveBody`, `DestroyBody`; `samples/Docs/DocsJolt.cs` removes and destroys every created body and ends with `GetNumBodies() == 0`).
10. **Dispose in reverse order.** Dispose the system, then the filter tables, then the job system and temp allocator. Every owned handle struct exposes `Dispose`; a default handle's `Dispose` is a no-op. **Verified** (`PhysicsSystem.gen.cs`, `Dispose`; `ObjectLayerPairFilterTable.gen.cs`, `Dispose`; `BroadPhaseLayerInterfaceTable.gen.cs`, `Dispose`; `JobSystemThreadPool.gen.cs`, `Dispose`; `TempAllocatorImpl.gen.cs`, `Dispose`; `SphereShape.gen.cs`, `Dispose` returns early on `IsNull()`; sample disposed a default shape without throwing).
11. **Tear down the type system.** After every owned buffer and native object is gone, call `Jolt.UnregisterTypes()` and `Factory.DestroyInstance()`. Native buffers are freed through Jolt's allocator, so they must go first. **Verified** (`Brutal.Jolt/Generated/Jolt.gen.cs`, `UnregisterTypes`; `Brutal.Jolt/Manual/Handles.cs`, `DestroyInstance`; `Brutal.Jolt/Manual/NativeArray.cs`, the dispose ordering remark; `samples/Docs/DocsJolt.cs` calls both in `finally`). The ordering reason is a source remark; the sample follows it but does not test the reverse order, so the failure mode is **Unverified**.

## Interactions

| Direction | Detail | Source |
| --- | --- | --- |
| Uses [interop](interop.md) | 269 generated handle structs carry `[InteropHandle]`. The generator supplies the nested `Handle` value, `Pointer`, `IsNull`, and the marshalling surface. A handle is a single pointer value. | **Verified** (`Brutal.Jolt/Generated/Classes/PhysicsSystem.gen.cs`, `[InteropHandle]`; `Brutal.Jolt/Generated/Classes/Body.gen.cs`, `[InteropHandle]`; `docs/api/jolt.generated-types.md`, 269 handles) |
| Uses [numerics](numerics.md) | Positions and velocities are `float3`, rotations are `floatQuat`, transforms are `float4x4` or `double4x4`, and colours and tetrahedra use `float4` and `uint4`. | **Verified** (`Brutal.Jolt/Generated/GlobalUsings.gen.cs`, the `Real3`, `RVec3`, `QuatArg`, `RMat44`, and `UVec4Arg` aliases; `Brutal.Jolt/Manual/BodyState.cs`, `float3` and `floatQuat` fields) |
| Uses [memory](memory.md), [strings](strings.md) | Generated signatures use `Ptr`, `Ptr<T>`, `RefString8`, `ByteSize`, and `ElementCount` for raw pointers, string views, and sized counts. | **Verified** (`Brutal.Jolt/Generated/GlobalUsings.gen.cs`, the aliases and `global using Brutal.Memory/Pointers/Strings`; `Brutal.Jolt/Generated/Jolt.gen.cs`, `HashString(RefString8, ulong)`; `PhysicsScene.gen.cs`, `GetNumBodies` returns `ElementCount`) |
| Counterpart of [box2d](box2d.md) | Box2D is the 2D world/body/joint handle model. Jolt is the 3D system with a separate body interface, reference-counted shapes, and a batched add path. | **Verified** (`Brutal.Box2D/Structs.gen.cs`, `B2World`; `Brutal.Jolt/Generated/Classes/PhysicsSystem.gen.cs`, `GetBodyInterface`) |
| Follows [generated types](generated-types.md) | The 269 package-only `Handle` types come from the `[InteropHandle]` source generator, not from source declarations. They appear in package metadata and in no checkout index. | **Verified** (`docs/api/jolt.generated-types.md`, "Total: 269. Handles: 269."; `docs/concepts/generated-types.md`, the generator table) |
| Interfaces with the raw shim | The hand-written layer adds 17 `[LibraryImport]` shim entry points for the batch add, closest point, contact listener, and penetration depth. The shim C++ is not in the checkout. | **Verified** (`Brutal.Jolt/Manual/PInvoke.BodyAddBatch.cs`, `PInvoke.ClosestPoint.cs`, `PInvoke.ContactEvents.cs`, `PInvoke.PenetrationDepth.cs`; no `.h` or `.cpp` file under `Brutal.Jolt/`) |

## Related pages

- [interop](interop.md)
- [numerics](numerics.md)
- [memory](memory.md)
- [strings](strings.md)
- [generated types](generated-types.md)
- [box2d](box2d.md)
- [jolt API](../api/jolt.md)
- [jolt type index](../api/jolt.index.md)
- [jolt enum members](../api/jolt.enums.md)

## Constraints and gotchas

- A generated handle is a `readonly` struct with one pointer. `Dispose` releases the native object but cannot clear the caller's copy, so disposing a copy twice double-frees. Dispose exactly one owned copy. **Verified** (`Brutal.Jolt/Generated/Classes/SphereShape.gen.cs`, `Dispose` calls `Release` and does not reset the struct; `Brutal.Jolt/Generated/Classes/Shape.gen.cs`, `Release`; the interop concept page describes the single-field layout).
- Borrowed handles appear throughout the generated API: shape results from `GetLeafShape`, `GetMaterial`, and `GetSubShapeTransformedShape`, elements of `NativeArray<T>` and `NativeHandleArray<T>`, `NativeHandleSpan<T>` elements, and `PhysicsScene.GetBodies`. The call sites are **Verified** (`Brutal.Jolt/Generated/Classes/Shape.gen.cs`, `GetLeafShape`, `GetMaterial`; `Brutal.Jolt/Manual/NativeHandleSpan.cs`, the indexer; `Brutal.Jolt/Manual/NativeArray.cs`, `AsSpan`). The ownership rule that these handles must never be disposed, and that they die with the owner, is stated in source remarks and is **Unverified**.
- `PhysicsSystem.GetNumBodies()` counts bodies created through the `BodyInterface`, not only bodies added to the simulation. The sample created a second body, saw the count rise to 2 before any add, and saw it return to 0 after destroying both. **Verified against the package** (`samples/Docs/DocsJolt.cs`, `GetNumBodies counts created bodies` and the final count check).
- A body that is created but never added stays out of the simulation. Disposing an uncommitted `BodyAddBatch` leaves the body unadded, which the sample confirms with `BodyInterface.IsAdded`. **Verified against the package** (`samples/Docs/DocsJolt.cs`, `an uncommitted batch leaves the body unadded`; `Brutal.Jolt/Manual/BodyAddBatch.cs`, `Dispose`).
- A new shape holds one reference. `AddRef` raises the count and `Release` lowers it. The sample read 1, added one, released it, and read 1 again before its `Dispose`. **Verified against the package** (`samples/Docs/DocsJolt.cs`, the three refcount checks; `Brutal.Jolt/Generated/Classes/Shape.gen.cs`, `AddRef`, `Release`, `GetRefCount`).
- Shape creation has two forms. `SphereShape.Create(float radius, PhysicsMaterial material = default)` returns a handle directly. `SphereShape.Create(SphereShapeSettings settings)` checks for null and throws `JoltException`. Only the settings form has the null check. **Verified** (`Brutal.Jolt/Generated/Classes/SphereShape.gen.cs`, both `Create` overloads).
- A `BodyAddBatch` holds the interface it came from, and `ContactEventListener` holds a native listener. Both must be disposed before the physics system and before `Jolt.UnregisterTypes` / `Factory.DestroyInstance`. Neither has a finalizer. **Verified** (`Brutal.Jolt/Manual/BodyAddBatch.cs`, the class remarks and `Dispose`; `Brutal.Jolt/Manual/ContactEventListener.cs`, `Dispose`).
- `NativeArray<T>`, `NativeHandleArray<T>`, and `BodyAddBatch` have no finalizers. An undisposed instance leaks. `NativeArray<T>.Dispose` is idempotent and makes every span it handed out dangle. **Verified** (`Brutal.Jolt/Manual/NativeArray.cs`, `Dispose`; `NativeHandleArray.cs`, `Dispose`; no `~` finalizer in either file).
- `ContactEventListener` drops events when its buffer is full and only grows `Dropped`. Drain every step or size the buffer for the busiest step. **Verified against the package** (`samples/Docs/DocsJolt.cs`, `the listener buffer fills to Capacity when it is not drained`, `events past Capacity are lost and counted in Dropped`, `Dropped is per-listener and is not reset by Drain`; `Brutal.Jolt/Manual/ContactEventListener.cs`, `Dropped`, `Drain`). The deterministic part of the between-updates rule is **Verified against the package**: `Pending` is 0 before the first update with overlapping bodies live, non-zero after one update, and 0 after `Drain` (`the listener has no pending event before the first update`, `one update with overlapping bodies records one Added event`, `Drain empties the buffer and Pending reaches zero`). Draining or reading `Pending` concurrently with an update remains **Unverified**: it is a race-dependent rule that a well-formed sample cannot exercise.
- `ContactEventMask.AddedAndRemoved` is the constructor default, so the per-step `Persisted` events are not recorded unless asked for. **Verified** (`Brutal.Jolt/Manual/ContactEventListener.cs`, the default parameter; `ContactEvent.cs`, `ContactEventMask`).
- `GetPenetrationDepth` rejects a tolerance below FLT_EPSILON (`1.1920929E-07f`) or NaN. C#'s `float.Epsilon` is far smaller and throws. **Verified** (`Brutal.Jolt/Manual/PenetrationDepth.cs`, the guard; the FLT_EPSILON value is in the source comment).
- `NativeHandleSpan<T>` is a `ref struct` over a native container's own storage. A handle it returns points at an element inside the owner's allocation, so disposing one corrupts the heap. A resize or owner destruction invalidates every handle. **Verified** (`Brutal.Jolt/Manual/NativeHandleSpan.cs`, the class remarks and the indexer; `Brutal.Jolt/Generated/Classes/PhysicsScene.gen.cs`, `GetBodies` remarks).
- `MotionProperties.AsSoftBodyMotionProperties` is unchecked. It is only valid on a soft body, and it returns the same handle rather than a new reference. The sample builds a cube soft body and reads its first and last vertices, their inverse masses, and the vertex radius through the cast. **Verified against the package** (`samples/Docs/DocsJolt.cs`, `AsSoftBodyMotionProperties returns a non-null soft-body motion view`, `the soft-body view reaches its first and last vertices`, `the soft-body view reports the creation vertex radius`; `Brutal.Jolt/Manual/Handles.cs`, the method and remark). Misuse on a rigid body remains unchecked by design and is not exercised.
- Vehicles, characters, and the debug renderer are fully bound, but the sample does not construct them. Their native behavior is **Unverified**. The sample constructs one cube soft body only to exercise the motion-properties cast; soft-body simulation behavior is also **Unverified**. **Verified** (the type list in `Brutal.Jolt/Generated/Classes/`; `samples/Docs/DocsJolt.cs`, the soft-body block).
- 15 abstract `Managed*` listener classes pin themselves with a `GCHandle`. `Dispose` is required, and disposing destroys the native proxy first so no later callback arrives. Callback exceptions never cross the native frame; they are recorded and returned by `TakeCallbackException`. **Verified** (`Brutal.Jolt/Generated/Classes/ManagedContactListener.gen.cs`, the class remarks, `LastCallbackException`, `TakeCallbackException`, `Dispose`).
- Generated enum values are exact native values. The enum appendix carries all 228 members across 52 enums. **Verified** (`docs/api/jolt.enums.md`, 52 enum names and 228 member rows).
- The 3,220 raw imports are public. A caller can bypass every wrapper and call `Jolt.PInvoke.*` directly, but the imports take raw pointers and native layouts and skip the null checks and ownership handling in the wrappers. **Verified** (`Brutal.Jolt/Generated/PInvoke/`, 3,220 `[LibraryImport]` declarations; `Brutal.Jolt/Generated/Classes/SphereShape.gen.cs`, `Create(SphereShapeSettings)` performs the only null check).

## Unverified items

| Item | Testable / reason |
| --- | --- |
| Allocator, factory, and type registration must precede object creation. | Not testable in-process: omitting the allocator or type registration aborts natively, and no public API reports registration state; a deterministic check needs a child-process harness. |
| `BodyAddBatch` must be disposed before the physics system. | Not testable; use-after-free hazard. |
| A failed native prepare returns a null batch instead of raising. | Not testable; no reliable failure injection. |
| `ContactEventListener` drains only between updates (never concurrently with an update), and callbacks arrive on Jolt worker threads. | Not testable; race- and implementation-dependent. The sample verifies the deterministic buffer boundary: `Pending` is 0 before the first update of overlapping bodies, non-zero after one update, and 0 after `Drain`. |
| Concurrent `PrepareAddBodies` during `PhysicsSystem.Update` touches nothing the simulation reads. | Not testable; race-dependent. The sample verifies an off-main-thread prepare, not a concurrent one. |
| `NativeArray<T>` reference-versus-pointer ownership and Jolt-allocator freeing. | Not testable |
| `NativeHandleArray<T>` owns its elements and their references. | Not testable |
| `NativeHandleSpan<T>` handles die after a container resize. | Not testable |
| Disposing a `PhysicsSystem` with added bodies leaks them. | Not testable |
| Borrowed handles must never be disposed and die with their owner. | Not testable |
| Teardown order: buffers before `UnregisterTypes` and `DestroyInstance`. | Not testable |

## Verification map

| Claim group | Evidence |
| --- | --- |
| `Jolt` native load, the supported allocator/factory/type installation order, sphere and box-shape creation and refcounts, closest-point and penetration geometry, `PhysicsSystem.Create`/`Init`/`Update`, batch prepare/commit including a worker-thread prepare with ID reuse, body creation/removal, body counts, the soft-body motion cast, `BodyState` live and stale reads, contact event order and `Removed` fields, the contact buffer boundary (`Pending` empty before the first update, filled by one update, emptied by `Drain`), listener overflow and `Dropped`, and teardown. | **Sample-verified against the package** (`samples/Docs/DocsJolt.cs`, 77 deterministic checks). |
| Contact callback threading, concurrent prepare during an update, vehicle, character, and debug-renderer behavior, soft-body simulation behavior, and native error paths. | **Source-read only** or untested; tagged **Unverified** above. |
| P/Invoke entry-point names. | **Source-read.** Full name comparison is in `docs/PINVOKE_NAMES.md`. |

## Naming coverage

| Bucket | Count | Basis |
| --- | ---: | --- |
| Validated against a native name | 3,220 | Every `[LibraryImport]` has an explicit `EntryPoint`; 3,133 names are exact and 87 use the documented `Jolt_` prefix contract. |
| Matched by a rule only | 6,905 | Generated symbols accepted by `check_names.py` without independent native-name evidence. |
| Exempt, other | 17 | Fifteen inline-array type names, `mInvBind`, and `sGetBodyID`. |
| **Denominator** | **10,142** | Generated source symbols. |

None of the 6,905 rule-matched symbols has independent native-name validation. The 17 exempt symbols are generated layout or accessor exceptions.
## Minimal example

The sample installs the allocator, factory, and types, then calls `Run` and tears them down in `finally`:

```csharp
Jolt.RegisterDefaultAllocator();
Factory.Instance = Factory.Create();
Jolt.RegisterTypes();

try
{
    Run();
}
finally
{
    Jolt.UnregisterTypes();
    Factory.DestroyInstance();
}
```

Inside `Run`, after creating a sphere shape, the batch path is:

```csharp
using var tempAllocator = TempAllocatorImpl.Create(1024 * 1024);
using var jobSystem = JobSystemThreadPool.Create(256, 4, 1);
using var broadPhaseLayers = BroadPhaseLayerInterfaceTable.Create(1, 1);
broadPhaseLayers.MapObjectToBroadPhaseLayer(0, 0);
using var pairFilter = ObjectLayerPairFilterTable.Create(1);
pairFilter.EnableCollision(0, 0);
using var broadPhaseFilter = ObjectVsBroadPhaseLayerFilterTable.Create(broadPhaseLayers, 1, pairFilter, 1);

using var system = PhysicsSystem.Create();
system.Init(16, 0, 16, 16, broadPhaseLayers, broadPhaseFilter, pairFilter);

var bodyInterface = system.GetBodyInterface();
using var bodySettings = BodyCreationSettings.Create(
    sphere,
    new float3(0f, 5f, 0f),
    floatQuat.Identity,
    MotionType.Dynamic,
    0
);
var body = bodyInterface.CreateBody(bodySettings);

using var batch = bodyInterface.PrepareAddBodies(new[] { body.GetID() });
batch.Commit(Activation.Activate);
Check("Commit marks the batch committed", batch.IsCommitted);
```

The full sample also checks default-handle nullness, the hand-written struct sizes, shape settings round-tripping, shape refcounts, closest-point and penetration geometry, a worker-thread `PrepareAddBodies` with a reused ID array, `BodyState` for a live static body and a stale ID, the soft-body motion-properties cast, contact `Added`/`Removed` events with the pre-update empty buffer, one-update fill, drain order, drain-to-zero and `Dropped`, an empty `PhysicsSystem`, an owned empty `GetBodies()` buffer, and an aborted batch: [`samples/Docs/DocsJolt.cs`](../../samples/Docs/DocsJolt.cs). The sample contains 77 deterministic checks; **verified against the package** (`dotnet run`, exit 0, `ALL CHECKS PASSED`, CPU only).

## Inferences

Triage: the refcount, default-handle, body-count, batch-abort, struct-size, closest-point/penetration geometry, soft-body cast, threaded `PrepareAddBodies`, `BodyState`, `ContactEvent.Removed`, the contact buffer boundary, and contact drain/`Dropped` claims were converted to sample assertions and removed from this table. The allocator/factory/type-registration ordering claim stays in the Unverified table because the failure is a native abort. The rows below cannot be settled by the current deterministic sample.

| Claim | Evidence | Confidence |
| --- | --- | --- |
| `BodyInterface.PrepareAddBodies` returns a null batch when the native prepare fails, so a failed prepare is indistinguishable from an empty batch. | The wrapper has no null check and no exception path; the generated `SphereShape.Create(SphereShapeSettings)` converts a null return into `JoltException`, so the failure paths differ. | medium |
| The `NativeArray<T>` and `NativeHandleArray<T>` block-header offsets match the shim's `JoltArrayBlock`. | `NativeArrayBlock` is sequential with the same five fields, and the constructors read `Data`, `Count`, and `Stride` directly; the shim header that asserts the layout is not in the checkout. | medium |
| Disposing a `PhysicsSystem` while bodies are still added leaks those bodies instead of destroying them. | `PhysicsSystem.Dispose` calls only `PhysicsSystem_Destroy`; the generated documentation puts body destruction on `BodyInterface`. The sample destroys its bodies before disposal. | medium |
| Contact callbacks arrive on Jolt worker threads when `PhysicsSystem.Update` uses a thread-pool job system. | The `Managed*` and `ContactEventListener` remarks state this. The sample creates contacts and verifies the deterministic buffer boundary, but the job system is configured with one thread, the callback thread identity is not asserted, and concurrent drains are not exercised. | medium |
