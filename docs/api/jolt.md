# Brutal.Jolt API

**Namespace:** `Brutal.JoltApi`
**Library:** `Brutal.Jolt`
**Package version:** `2026.10.4` (sample only)

**Verification scope:** both (source and `Ahwoo.BRUTAL.Jolt@2026.10.4`)
**Package differences:** Pinned `Ahwoo.BRUTAL.Jolt@2026.10.4`: raw package 716 public types; the comparison reports 447 checkout types, 447 comparison package types, 269 package-only nested `Handle` record structs, 0 checkout-only types, and 0 kind mismatches. The 269 package-only types are `[InteropHandle]` source-generator output and are listed in [`jolt.generated-types.md`](jolt.generated-types.md). There are no compiler fixed buffers. No source-declared type is absent from the package.

The checkout has no project files, so this page documents the `Brutal.Jolt/` source. **Verified** (`Brutal.Jolt/` tree; no `.sln` or `.csproj` in the repository root). `samples/Docs/DocsJolt.cs` pins `Ahwoo.BRUTAL.Jolt@2026.10.4`. Results quoted from running it are verified against that package, not against this checkout. **Verified against the package** (`dotnet run samples/Docs/DocsJolt.cs`, 77 checks, all passed, Windows 10.0.26200, CPU only).

Every public type in the checkout is in the single namespace `Brutal.JoltApi`. **Verified** (`grep '^namespace '` over `Brutal.Jolt/**/*.cs`: 622 generated and 19 hand-written files declare `Brutal.JoltApi`).

## Hand-written types

The hand-written layer is 19 files under `Brutal.Jolt/Manual/`. **Verified** (`Brutal.Jolt/Manual/`). It supplies what the generator cannot express: the exception bridge, the batched body add, the `BodyState` snapshot, the closest-point and penetration-depth template wrappers, the buffering contact listener, the convex-object input struct, the last manual handle casts, owned native buffers, and the shim imports for those features. **Verified** (`Brutal.Jolt/Manual/` file set and declarations).

### Namespace `Brutal.JoltApi`

#### `JoltException`

```csharp
public class JoltException : Exception
{
    public JoltException(string message);
    public JoltException(string message, Exception innerException);
    public static JoltException FromLastError();
}
```

- **Parameters:** `message` is the failure text. `innerException` preserves the underlying failure. `FromLastError` takes none.
- **Returns:** `FromLastError` returns a new exception.
- **Behavior:** `FromLastError` reads `Jolt.GetLastError()` and uses its text as the message. `GetLastError` decodes the native error pointer with `Marshal.PtrToStringUTF8` and substitutes `string.Empty` for a null pointer. Generated factories that check their native result throw this exception when it is a null handle.
- **Exceptions:** The constructors and `FromLastError` do not throw by themselves.
- **Verified** (`Brutal.Jolt/Manual/JoltException.cs`, `JoltException`, `FromLastError`; `Brutal.Jolt/Generated/Jolt.gen.cs`, `GetLastError`; `Brutal.Jolt/Generated/Classes/SphereShape.gen.cs`, `Create(SphereShapeSettings)` throws `JoltException.FromLastError()`)

#### `Jolt` hand-written members

```csharp
public static partial class Jolt
{
    public static bool GetBaryCentricCoordinates(float3 a, float3 b, out float u, out float v);
    public static bool GetBaryCentricCoordinates(float3 a, float3 b, float3 c, out float u, out float v, out float w);
    public static float3 GetClosestPointOnLine(float3 a, float3 b, out uint set);
    public static float3 GetClosestPointOnTriangle(float3 a, float3 b, float3 c, out uint set);
    public static float3 GetClosestPointOnTetrahedron(float3 a, float3 b, float3 c, float3 d, out uint set);
    public static bool GetPenetrationDepth(
        ConvexObject a,
        ConvexObject b,
        float collisionToleranceSq,
        float penetrationTolerance,
        ref float3 v,
        out float3 pointA,
        out float3 pointB
    );
}
```

- **Parameters:** The closest-point members take the segment, triangle, or tetrahedron vertices and write the barycentric coordinates or a vertex bit set through `out` parameters. `GetPenetrationDepth` takes two convex objects, the squared collision tolerance, the EPA convergence tolerance, and a separating direction refined in place.
- **Returns:** The closest-point members return the point closest to the origin. The two barycentric members return `false` for a degenerate segment or triangle. `GetPenetrationDepth` returns whether the objects intersect.
- **Behavior:** Each member forwards to a hand-written `Jolt.PInvoke` import. `GetPenetrationDepth` first rejects a `penetrationTolerance` below `1.1920929E-07f` with `ArgumentOutOfRangeException`. The check is written `!(penetrationTolerance >= 1.1920929E-07f)`, so a NaN tolerance is also rejected. The direction `v` is refined in place.
- **Exceptions:** `GetPenetrationDepth` throws `ArgumentOutOfRangeException` for a tolerance below FLT_EPSILON or NaN.
- **Threading or ordering:** Stateless static calls. No synchronization.
- **Verified** (`Brutal.Jolt/Manual/ClosestPoint.cs`, all five members; `Brutal.Jolt/Manual/PenetrationDepth.cs`, `GetPenetrationDepth`; `Brutal.Jolt/Manual/PInvoke.ClosestPoint.cs`, the five imports; `Brutal.Jolt/Manual/PInvoke.PenetrationDepth.cs`, `GetPenetrationDepth`). The geometry is checked against fixed inputs: segment and triangle barycentric coordinates, degenerate segment and triangle rejection, interior closest points on a segment and triangle, an enclosing tetrahedron, a 0.5 sphere overlap with its two deepest points and refined unit direction, and a separated pair with zero points. **Verified against the package** (`samples/Docs/DocsJolt.cs`, the closest-point and penetration checks).

#### `Factory` hand-written members

```csharp
public readonly partial struct Factory
{
    public static Factory Instance { get; set; }
    public static void DestroyInstance();
}
```

- **Parameters:** Not applicable. `Instance` is a static property.
- **Returns:** `Instance` returns the global `JPH::Factory` pointer as a handle. `DestroyInstance` returns `void`.
- **Behavior:** The getter calls the generated `Factory_GetInstance`. The setter calls `Factory_SetInstance`. `DestroyInstance` reads the global, disposes it when it is not null, then sets the global to `default`.
- **Threading or ordering:** No synchronization. A caller must set `Instance` before shapes, constraints, or settings are created, and must call `DestroyInstance` only after every native object and buffer is gone.
- **Exceptions:** None from the property or `DestroyInstance`. The underlying imports can raise `DllNotFoundException`.
- **Verified** (`Brutal.Jolt/Manual/Handles.cs`, `Factory.Instance`, `DestroyInstance`; `Brutal.Jolt/Generated/Classes/Factory.gen.cs`, `GetInstance`, `SetInstance`, `Dispose`; `samples/Docs/DocsJolt.cs` installs and destroys the factory). The ordering requirement remains **Unverified**: omitting the allocator or type registration aborts natively, no public API reports registration state, and the sample only follows the supported order (`samples/Docs/DocsJolt.cs`, the comment above `Factory.Instance`).

#### `MotionProperties` hand-written member

```csharp
public readonly partial struct MotionProperties
{
    public SoftBodyMotionProperties AsSoftBodyMotionProperties();
}
```

- **Parameters:** None.
- **Returns:** The same native pointer viewed as `SoftBodyMotionProperties`.
- **Behavior:** `Unsafe.BitCast<MotionProperties, SoftBodyMotionProperties>(this)` reinterprets the single handle value. The cast is unchecked and creates no new reference.
- **Exceptions:** None. The cast does not verify the body kind.
- **Verified** (`Brutal.Jolt/Manual/Handles.cs`, `AsSoftBodyMotionProperties`). The sample creates a cube soft body, adds it, reads the first and last vertices with their inverse masses, and matches the vertex radius from its settings through the cast. **Verified against the package** (`samples/Docs/DocsJolt.cs`, `AsSoftBodyMotionProperties returns a non-null soft-body motion view`, `the soft-body view reaches its first and last vertices`, `the soft-body view reports the creation vertex radius`). The unchecked misuse on a rigid body is not exercised.

#### `BodyAddBatch`

```csharp
public sealed class BodyAddBatch : IDisposable, INullable
{
    public bool IsNull();
    public bool IsCommitted { get; }
    public void Commit(Activation activation = Activation.Activate);
    public void Dispose();
}
```

- **Parameters:** `Commit` takes the activation mode for the whole batch, defaulting to `Activation.Activate`.
- **Returns:** `IsNull` reports whether the batch is empty or disposed. `IsCommitted` reports whether `Commit` has run.
- **Behavior:** `Commit` takes a private lock, throws when the batch is disposed, returns without a native call when it is already committed, otherwise calls `Jolt.PInvoke.BodyAddBatchCommit` and records the commit. `Dispose` takes the same lock, returns when already empty, calls `Jolt.PInvoke.BodyAddBatchDestroy`, and zeroes the pointer. Disposing a batch that was never committed leaves its bodies unadded.
- **Threading or ordering:** `Commit` and `Dispose` may run on different threads. The lock makes one wait for the other, and whichever runs second sees the first's result. The requirement to dispose the batch before the physics system is a source remark and is **Unverified**.
- **Exceptions:** `Commit` throws `ObjectDisposedException` after `Dispose`.
- **Verified** (`Brutal.Jolt/Manual/BodyAddBatch.cs`, `_gate`, `IsCommitted`, `Commit`, `Dispose`; `Brutal.Jolt/Manual/PInvoke.BodyAddBatch.cs`, `BodyAddBatchCommit`, `BodyAddBatchDestroy`; `samples/Docs/DocsJolt.cs`, the batch checks, and `an uncommitted batch leaves the body unadded`)

#### `BodyInterface` hand-written member

```csharp
public readonly partial struct BodyInterface
{
    public unsafe BodyAddBatch PrepareAddBodies(ReadOnlySpan<uint> bodyIDs);
}
```

- **Parameters:** `bodyIDs` is the set of created but not yet added bodies.
- **Returns:** An owned `BodyAddBatch`.
- **Behavior:** Pins the span, calls `Jolt.PInvoke.BodyInterface_PrepareAddBodies` with the pointer and length, and wraps the returned native batch.
- **Threading or ordering:** The IDs are copied and the prepare step may run off the main thread. The sample prepares two bodies on a worker thread, overwrites the caller's array, commits, and sees both bodies added. **Verified against the package** (`samples/Docs/DocsJolt.cs`, `PrepareAddBodies can run on a background thread`, `reusing the ID array after prepare still adds both bodies`). Preparing concurrently with `PhysicsSystem.Update` is not exercised, so the source remark that prepare touches nothing the simulation reads remains **Unverified** (`Brutal.Jolt/Manual/BodyInterface.PrepareAddBodies.cs`, `PrepareAddBodies`). The lock in `Commit` is **Verified** (`Brutal.Jolt/Manual/BodyAddBatch.cs`, `Commit`).
- **Exceptions:** No managed check. A failed native prepare is expected to return a null batch, which `BodyAddBatch` then treats as empty; that failure path is **Unverified**.
- **Verified** (`Brutal.Jolt/Manual/BodyInterface.PrepareAddBodies.cs`, `PrepareAddBodies`; `Brutal.Jolt/Manual/PInvoke.BodyAddBatch.cs`, `BodyInterface_PrepareAddBodies`; `samples/Docs/DocsJolt.cs`, prepare, commit, and a second commit)

#### `BodyState` and `BodyStateFlags`

```csharp
[Flags]
public enum BodyStateFlags : uint
{
    None = 0,
    Valid = 1,
    Active = 2,
}

[StructLayout(LayoutKind.Explicit, Size = 64)]
public struct BodyState
{
    [FieldOffset(0)] public float3 Position;
    [FieldOffset(12)] public BodyStateFlags Flags;
    [FieldOffset(16)] public floatQuat Rotation;
    [FieldOffset(32)] public float3 LinearVelocity;
    [FieldOffset(44)] public float3 AngularVelocity;
    [FieldOffset(56)] public ulong UserData;
    public readonly bool IsValid { get; }
    public readonly bool IsActive { get; }
}
```

- **Parameters:** Not applicable.
- **Returns:** `IsValid` and `IsActive` read the matching `Flags` bits.
- **Behavior:** A snapshot of one body read by `BodyLockInterface.GetBodyStates`, which fills as many elements as it was given IDs. A removed or stale ID reads as an invalid, inactive state with zeroed fields. A static body reads zero velocity.
- **Threading or ordering:** `GetBodyStates` reads many bodies under one lock through the calling `BodyLockInterface`. Fill and read the span on the same thread.
- **Exceptions:** `BodyLockInterface.GetBodyStates` throws `ArgumentException` when `states` is shorter than `bodyIDs`.
- **Verified** (`Brutal.Jolt/Manual/BodyState.cs`, all fields and both properties; `Brutal.Jolt/Generated/Classes/BodyLockInterface.gen.cs`, `GetBodyStates`; `samples/Docs/DocsJolt.cs` printed `BodyState is 64 bytes` and `default(BodyState) is not valid`). The sample reads a live static body as valid and inactive with its position, user data, identity rotation, and zero velocities, then removes and destroys it and re-reads the ID into a pre-filled slot: flags clear, position, velocities, and user data zero, rotation identity. **Verified against the package** (`samples/Docs/DocsJolt.cs`, the `BodyState` checks).

#### `ContactEvent`, `ContactEventKind`, and `ContactEventMask`

```csharp
public enum ContactEventKind : uint
{
    Added = 0,
    Persisted = 1,
    Removed = 2,
}

[Flags]
public enum ContactEventMask : uint
{
    None = 0,
    Added = 1 << (int)ContactEventKind.Added,
    Persisted = 1 << (int)ContactEventKind.Persisted,
    Removed = 1 << (int)ContactEventKind.Removed,
    AddedAndRemoved = Added | Removed,
    All = Added | Persisted | Removed,
}

[StructLayout(LayoutKind.Explicit, Size = 64)]
public struct ContactEvent
{
    [FieldOffset(0)] public ContactEventKind Kind;
    [FieldOffset(4)] public uint Body1;
    [FieldOffset(8)] public uint Body2;
    [FieldOffset(12)] public uint SubShape1;
    [FieldOffset(16)] public uint SubShape2;
    [FieldOffset(20)] public float PenetrationDepth;
    [FieldOffset(24)] public float3 Normal;
    [FieldOffset(36)] public float3 Point;
    [FieldOffset(48)] public ulong UserData1;
    [FieldOffset(56)] public ulong UserData2;
}
```

- **Parameters:** Not applicable.
- **Returns:** Not applicable.
- **Behavior:** `ContactEventKind` selects the callback that recorded the event. `ContactEventMask` maps each kind to one bit. `ContactEvent` copies everything at callback time, so it stays valid after the bodies move. A `Removed` event carries only the body and sub-shape IDs, and its geometry and user data are zero.
- **Threading or ordering:** `ContactEventListener` buffers events during `PhysicsSystem.Update` and they are read between calls. The sample verifies the deterministic buffer boundary — empty before the first update, non-empty after one update with overlapping bodies, empty after `Drain` — but not which native thread produced the events and not concurrent access during an update.
- **Exceptions:** None.
- **Verified** (`Brutal.Jolt/Manual/ContactEvent.cs`, all three types; `samples/Docs/DocsJolt.cs` printed `ContactEvent is 64 bytes`). The sample gives the touching bodies non-zero user data, separates them, and reads a `Removed` event with the expected body pair, zero penetration depth, zero normal and point, and zero user data. **Verified against the package** (`samples/Docs/DocsJolt.cs`, `a Removed event carries the body IDs but zero geometry`, `a Removed event zeroes both user-data values`).

#### `ContactEventListener`

```csharp
public sealed unsafe class ContactEventListener : IDisposable, INullable
{
    public ContactEventListener(uint capacity, ContactEventMask mask = ContactEventMask.AddedAndRemoved);
    public ContactListener Handle { get; }
    public ContactEventMask Mask { get; }
    public bool IsNull();
    public uint Capacity { get; }
    public uint Pending { get; }
    public uint Dropped { get; }
    public uint Drain(Span<ContactEvent> events, out uint remaining);
    public void Clear();
    public void Dispose();
    public static implicit operator ContactListener(ContactEventListener listener);
}
```

- **Parameters:** `capacity` is the number of events buffered between drains. `mask` selects the recorded kinds. `Drain` receives the destination span.
- **Returns:** `Drain` returns the number copied, and `remaining` receives the number still pending. `Capacity`, `Pending`, and `Dropped` return native counters. `Handle` returns the borrowed base `ContactListener`.
- **Behavior:** The constructor rejects a zero capacity, creates the native listener, stores the borrowed base handle, and keeps the mask. `Drain` copies the oldest events first and leaves what does not fit for the next call. `Clear` discards pending events. `Dropped` counts events lost over the listener's life. `Dispose` clears `Handle` and frees the native listener; it is idempotent. The implicit conversion returns `Handle`.
- **Threading or ordering:** `Drain`, `Clear`, and `Pending` must run between updates, never during one. Take the listener off the physics system before disposing it. The native callbacks are documented as running on Jolt worker threads. The deterministic buffer boundary is **Verified against the package**: `Pending` is 0 after the listener is installed and the overlapping bodies are added but before the first `Update`, `Pending` is 1 after one `Update`, and `Drain` leaves `Pending` at 0 (`samples/Docs/DocsJolt.cs`, `the listener has no pending event before the first update`, `one update with overlapping bodies records one Added event`, `Drain empties the buffer and Pending reaches zero`). Calling these members concurrently with an `Update`, and the callback thread identity, are race- and implementation-dependent and remain **Unverified**.
- **Exceptions:** The constructor throws `ArgumentOutOfRangeException` for zero capacity. Every live member except `Dispose` and `IsNull` throws `ObjectDisposedException` after disposal.
- **Verified** (`Brutal.Jolt/Manual/ContactEventListener.cs`, all members; `Brutal.Jolt/Manual/PInvoke.ContactEvents.cs`, the eight imports). The sample buffers an older `Added` event and a newer one, drains one at a time, and sees oldest-first order with the correct leftover; a capacity-2 listener fills, loses later events into `Dropped`, and retains that count across drains. **Verified against the package** (`samples/Docs/DocsJolt.cs`, `Drain copies the oldest event and leaves the rest`, `Drain copies one event and reports the leftover count`, `the listener buffer fills to Capacity when it is not drained`, `events past Capacity are lost and counted in Dropped`, `Dropped is per-listener and is not reset by Drain`). The sample also shows the buffer empty before the first update, filled by one update of overlapping bodies, and emptied by `Drain` (`the listener has no pending event before the first update`, `one update with overlapping bodies records one Added event`, `Drain empties the buffer and Pending reaches zero`). That deterministic half of the between-updates rule is **Verified against the package**. Calling `Drain`, `Clear`, or `Pending` during an update and the native callback thread identity are race- and implementation-dependent and remain **Unverified**.

#### `ContactManifold` hand-written members

```csharp
public partial struct ContactManifold
{
    public readonly float3 GetWorldSpaceContactPointOn1(uint index);
    public readonly float3 GetWorldSpaceContactPointOn2(uint index);
}
```

- **Parameters:** `index` selects a live contact point.
- **Returns:** The world-space contact point on the named shape.
- **Behavior:** Adds `BaseOffset` to the point stored at `index` in `RelativeContactPointsOn1` or `RelativeContactPointsOn2`. The bound is the `Size` of the fixed-capacity array, not its 64-slot capacity.
- **Threading or ordering:** Reads the struct's own fields. No native call and no lock.
- **Exceptions:** `ArgumentOutOfRangeException` when `index` is at or past `Size`.
- **Verified** (`Brutal.Jolt/Manual/ContactManifold.cs`, both members, `PointAt`; `Brutal.Jolt/Generated/Structs/ContactManifold.gen.cs`, `BaseOffset`, `RelativeContactPointsOn1`, `RelativeContactPointsOn2`)

#### `ConvexObject`

```csharp
[StructLayout(LayoutKind.Sequential)]
public readonly struct ConvexObject
{
    public static ConvexObject Box(float3 min, float3 max, float4x4 transform, float convexRadius = 0f);
    public static ConvexObject Box(AABox box, float4x4 transform, float convexRadius = 0f);
    public static ConvexObject Sphere(float3 center, float radius, float4x4 transform);
    public static ConvexObject Sphere(float3 center, float radius);
    public static ConvexObject Point(float3 position, float radius);
}
```

- **Parameters:** `Box` takes the local-space bounds, a transform, and an optional convex radius. `Sphere` takes a centre, radius, and optional transform. `Point` takes a world position and a radius.
- **Returns:** A new `ConvexObject` value.
- **Behavior:** The struct stores a private kind, radius, convex radius, transform, centre, and local bounds. `Box` uses kind 0, `Sphere` kind 1, and `Point` kind 2. A sphere and a point with a radius describe the same volume, but a point hands its radius to GJK as a convex radius.
- **Threading or ordering:** Immutable value. No synchronization.
- **Exceptions:** None.
- **Verified** (`Brutal.Jolt/Manual/ConvexObject.cs`, all factories and the private constructor; `samples/Docs/DocsJolt.cs` printed `ConvexObject is 112 bytes`). The GJK difference between a sphere and a point is a source remark and is **Unverified**.

#### `NativeArray<T>`

```csharp
public sealed class NativeArray<T> : IDisposable, INullable
    where T : unmanaged
{
    public bool IsNull();
    public int Length { get; }
    [return: Brutal.Attributes.Fixed]
    public unsafe ReadOnlySpan<T> AsSpan();
    public void Dispose();
}
```

- **Parameters:** Not applicable. The constructor is internal.
- **Returns:** `Length` is the element count, or 0 after disposal. `AsSpan` returns a span over the block, or `default` after disposal.
- **Behavior:** The constructor reads the block header once through the internal `NativeArrayBlock` and keeps the data pointer and count. The header layout is `Data`, `Count`, `Owner`, `Destroy`, `Stride`. `Dispose` swaps the block pointer to zero and calls `Jolt.PInvoke.NativeArrayDestroy` once.
- **Threading or ordering:** `Dispose` is atomic and idempotent. Every span handed out dangles after it, so never dispose while a span is in use. There is no finalizer.
- **Unverified:** The source states that a container of `Ref<T>` is copied with its references intact while a container of raw pointers is copied as pointers only, and that the block is freed through Jolt's allocator. No run exercised either rule (`Brutal.Jolt/Manual/NativeArray.cs`, the class remarks).
- **Exceptions:** None. A disposed instance returns empty results.
- **Verified** (`Brutal.Jolt/Manual/NativeArray.cs`, `_block`, `_data`, `_length`, `IsNull`, `Length`, `AsSpan`, `Dispose`; `Brutal.Jolt/Manual/NativeArrayBlock.cs`, the five fields; `Brutal.Jolt/Generated/PInvoke/Jolt.gen.cs`, `NativeArrayDestroy`; `samples/Docs/DocsJolt.cs`, `GetBodies()` returned an empty owned buffer). The reference-versus-pointer ownership rule is a source remark and is **Unverified**.

#### `NativeHandleArray<T>`

```csharp
public sealed class NativeHandleArray<T> : IDisposable, INullable
    where T : unmanaged
{
    public bool IsNull();
    public int Length { get; }
    public T this[int index] { get; }
    public NativeHandleSpan<T> AsSpan();
    public NativeHandleSpan<T>.Enumerator GetEnumerator();
    public void Dispose();
}
```

- **Parameters:** The indexer takes an element index.
- **Returns:** `AsSpan` returns a borrowed view over the block. The indexer returns the borrowed handle at the index.
- **Behavior:** Reads `Data`, `Count`, and `Stride` from the block header once. The handles it hands out point inside the block and must never be disposed individually. `Dispose` frees the block once.
- **Threading or ordering:** `Dispose` is idempotent. Do not use a handle after the buffer is disposed. There is no finalizer.
- **Unverified:** The source states that the block owns its elements and whatever they reference (`Brutal.Jolt/Manual/NativeHandleArray.cs`, the class remarks). No run exercised that ownership rule.
- **Exceptions:** The indexer throws `ArgumentOutOfRangeException` through `NativeHandleSpan<T>`.
- **Verified** (`Brutal.Jolt/Manual/NativeHandleArray.cs`, all members; `Brutal.Jolt/Manual/NativeArrayBlock.cs`, `Stride`; `Brutal.Jolt/Generated/Classes/Shape.gen.cs`, `CollectTransformedShapes`, `TransformShape` return `NativeHandleArray<TransformedShape>`). The element ownership rule is a source remark and is **Unverified**.

#### `NativeHandleSpan<T>` and `NativeHandleSpan<T>.Enumerator`

```csharp
public readonly ref struct NativeHandleSpan<T>
    where T : unmanaged
{
    public int Count { get; }
    public bool IsEmpty { get; }
    public T this[int index] { get; }
    public Enumerator GetEnumerator();

    public ref struct Enumerator
    {
        public readonly T Current { get; }
        public bool MoveNext();
    }
}
```

- **Parameters:** The indexer takes an element index.
- **Returns:** The indexer returns a borrowed handle formed as `base + index * stride`. `Count` is the native element count.
- **Behavior:** Keeps the storage base, count, and native element stride. The indexer bounds-checks against `Count` and forms the handle with `Unsafe.BitCast<nint, T>`. This is why a `Span<T>` of handles cannot be used: the storage holds native objects laid end to end, not an array of pointers. An edit through the returned handle reaches the container's own element.
- **Threading or ordering:** A `ref struct`, so it stays on the stack. Take the view again after a container mutation instead of reusing it. The source states that a handle dangles when the container is resized or its owner is destroyed; that lifetime rule is **Unverified**.
- **Exceptions:** `ArgumentOutOfRangeException` when the index is outside the count.
- **Verified** (`Brutal.Jolt/Manual/NativeHandleSpan.cs`, both constructors, `Count`, `IsEmpty`, the indexer, `Enumerator`; `Brutal.Jolt/Manual/NativeHandleArray.cs`, `AsSpan`; `Brutal.Jolt/Generated/Classes/PhysicsScene.gen.cs`, `GetBodies` returns this view directly). The resize and owner-lifetime rules are source remarks and are **Unverified**.

#### `Jolt.PInvoke` hand-written members

```csharp
public static unsafe partial class PInvoke
{
    public static partial nint BodyInterface_PrepareAddBodies(BodyInterface self, uint* bodyIDs, nuint bodyIDsCount);
    public static partial void BodyAddBatchCommit(nint batch, Activation activation);
    public static partial void BodyAddBatchDestroy(nint batch);

    public static partial Brutal.Bool8 ClosestPointGetBaryCentricCoordinates(float3 a, float3 b, out float u, out float v);
    public static partial Brutal.Bool8 ClosestPointGetBaryCentricCoordinates_2(float3 a, float3 b, float3 c, out float u, out float v, out float w);
    public static partial float3 ClosestPointGetClosestPointOnLine(float3 a, float3 b, out uint set);
    public static partial float3 ClosestPointGetClosestPointOnTriangle(float3 a, float3 b, float3 c, out uint set);
    public static partial float3 ClosestPointGetClosestPointOnTetrahedron(float3 a, float3 b, float3 c, float3 d, out uint set);

    public static partial nint ContactEventListenerCreate(uint capacity, uint mask);
    public static partial void ContactEventListenerDestroy(nint listener);
    public static partial ContactListener ContactEventListenerGetBase(nint listener);
    public static partial uint ContactEventListenerDrain(nint listener, ContactEvent* events, uint capacity, uint* remaining);
    public static partial void ContactEventListenerClear(nint listener);
    public static partial uint ContactEventListenerGetPending(nint listener);
    public static partial uint ContactEventListenerGetDropped(nint listener);
    public static partial uint ContactEventListenerGetCapacity(nint listener);

    public static partial Brutal.Bool8 GetPenetrationDepth(
        ref ConvexObject a,
        ref ConvexObject b,
        float collisionToleranceSq,
        float penetrationTolerance,
        ref float3 v,
        out float3 pointA,
        out float3 pointB
    );
}
```

- **Parameters:** The shim signatures above. `bodyIDs` and `events` are caller-owned buffers whose lengths are passed separately.
- **Returns:** Native return values unchanged. `Brutal.Bool8` becomes `bool` at the wrapper.
- **Behavior:** Each declaration is a `[LibraryImport("jolt", EntryPoint = "...")]` import of the hand-written shim. The shim functions are named `BodyInterface_PrepareAddBodies`, `Jolt_BodyAddBatchCommit`, `Jolt_BodyAddBatchDestroy`, `Jolt_ClosestPoint*`, `Jolt_ContactEventListener*`, and `Jolt_GetPenetrationDepth`.
- **Threading or ordering:** A batch commit is serialized by `BodyAddBatch`'s lock. The contact listener members use the caller's pointer and add no synchronization.
- **Exceptions:** A missing native entry point raises `EntryPointNotFoundException`.
- **Verified** (`Brutal.Jolt/Manual/PInvoke.BodyAddBatch.cs`, three imports; `Brutal.Jolt/Manual/PInvoke.ClosestPoint.cs`, five imports; `Brutal.Jolt/Manual/PInvoke.ContactEvents.cs`, eight imports; `Brutal.Jolt/Manual/PInvoke.PenetrationDepth.cs`, `GetPenetrationDepth`; `samples/Docs/DocsJolt.cs`, the batch path called through these imports)

## Generated bindings

Generator: `Brutal.Jolt.Generate`, named in every generated file header as `// Generated by Brutal.Jolt.Generate; do not edit by hand.` **Verified** (`Brutal.Jolt/Generated/Classes/PhysicsSystem.gen.cs`, file header).

Native source: Jolt Physics at commit `e77f175595e64cb44218cc9d9d56fc365ad0e36a`. The generated summaries link every declaration to its Jolt header and line at that commit. **Verified** (`Brutal.Jolt/Generated/Classes/PhysicsSystem.gen.cs`, the `Jolt/Physics/PhysicsSystem.h` links). The native binaries are the `Ahwoo.BRUTAL.Jolt.Native@2026.10.4` dependency: `jolt.dll` for `win-x64`, `libjolt.so` for `linux-x64`, and `libjolt.dylib` for `osx-arm64`. **Verified** (restored package layout and `ahwoo.brutal.jolt.nuspec`). The import name is the bare `jolt`, and the checkout contains no custom `DllImportResolver`, so the runtime resolves it from the package's `runtimes` folder. **Verified** (`[LibraryImport("jolt", ...)]` in every generated and hand-written import; `grep` for a resolver in `Brutal.Jolt/` finds none).

The generated layer is the mechanical binding: 623 `.gen.cs` files, split into 284 class files, 33 struct files, 27 enum files, 276 `PInvoke` files with 3,220 `[LibraryImport]` declarations, one root `Jolt.gen.cs` file, one inline-array file, and one global-usings file. **Verified** (`Brutal.Jolt/Generated/` file counts and `grep -c 'LibraryImport("jolt"'`). Of the 284 class files, 269 carry `[InteropHandle]` and 15 are the `Managed*` listener base classes. **Verified** (`grep -rl '\[InteropHandle\]' Brutal.Jolt/Generated/Classes` returns 269; the 15 remaining names begin with `Managed`).

The generated code covers the type layouts, the handle structs, the enum values, the static `Create()` factories, the instance wrappers over native methods, the managed listener proxies, and the raw imports. It emits no extension classes: 0 extension blocks in this library. **Verified** (`grep` for `this`-parameter static methods under `Brutal.Jolt/Generated/` returns 0). Every generated method is either a static factory or an instance member of a handle or value struct.

| Generated group | Contents | Source |
| --- | --- | --- |
| P/Invoke | `Jolt.PInvoke` holds 3,220 generated `[LibraryImport("jolt", ...)]` declarations in 276 files, plus the 17 hand-written shim imports documented above. | **Verified** (`Brutal.Jolt/Generated/PInvoke/`, 276 files and 3,220 `LibraryImport` attributes; `Brutal.Jolt/Manual/PInvoke.*.cs`). |
| Root helpers | `Jolt` static class: `RegisterDefaultAllocator`, `RegisterTypes`, `UnregisterTypes`, `VerifyJoltVersionID`, `GetLastError`, `SetTraceHandler`, `SetAssertHandler`, hash and math helpers, ray tests, and collision-estimation helpers. | **Verified** (`Brutal.Jolt/Generated/Jolt.gen.cs`, those members) |
| Physics system and scheduling | `PhysicsSystem`, `PhysicsSettings`, `PhysicsScene`, `BodyManager`, `BroadPhase`, `BroadPhaseQuadTree`, `BroadPhaseBruteForce`, `BodyLockInterface*`, `BodyLockRead`/`Write`, `BodyLockMultiRead`/`Write`, the job systems, and the temp allocators. | **Verified** (`Brutal.Jolt/Generated/Classes/PhysicsSystem.gen.cs`, `Create`, `Init`, `Update`, `GetBodyInterface`, `GetBodies`, `Dispose`; `PhysicsScene.gen.cs`, `GetBodies`; `JobSystemThreadPool.gen.cs`, `Create`; `TempAllocatorImpl.gen.cs`, `Create`) |
| Bodies | `Body`, `BodyInterface`, `BodyCreationSettings`, `BodyActivationListener`, `BodyFilter`, `BodyDrawFilter`, `MotionProperties`, `MassProperties`, `CollisionGroup`, the `MotionType` and `Activation` enums. | **Verified** (`Brutal.Jolt/Generated/Classes/Body.gen.cs`, `GetID`, `GetMotionType`, `GetShape`, `AddImpulse`; `BodyInterface.gen.cs`, `CreateBody`, `AddBody`, `CreateAndAddBody`, `RemoveBody`, `DestroyBody`; `BodyCreationSettings.gen.cs`, `Create` overloads) |
| Shapes and settings | `Shape`, `ShapeSettings`, `ConvexShape`, `Sphere`, `Box`, `Capsule`, `TaperedCapsule`, `Cylinder`, `TaperedCylinder`, `Triangle`, `Plane`, `ConvexHull`, `Mesh`, `HeightField`, `Compound`, `MutableCompound`, `StaticCompound`, `Decorated`, `RotatedTranslated`, `Scaled`, `OffsetCenterOfMass`, `Empty`, and their settings types. | **Verified** (`Brutal.Jolt/Generated/Classes/SphereShape.gen.cs`, `Create(float, PhysicsMaterial)`, `GetRadius`; `BoxShapeSettings.gen.cs`, `Create`; `Shape.gen.cs`, the `As*Shape` casts) |
| Collision queries | `NarrowPhaseQuery`, `BroadPhaseQuery`, `RayCastSettings`, `ShapeCastSettings`, `CollideShapeSettings`, `CollideShapeResult`, `ShapeCastResult`, `RayCastResult`, `TransformedShape`, the shape filters, and the collision collectors. | **Verified** (`Brutal.Jolt/Generated/Classes/NarrowPhaseQuery.gen.cs`; `Brutal.Jolt/Generated/Structs/CollideShapeResult.gen.cs`, `RayCastResult.gen.cs`; `Brutal.Jolt/Generated/Classes/Shape.gen.cs`, `CastRay`, `CollectTransformedShapes`) |
| Constraints | `Constraint`, `TwoBodyConstraint`, `ConstraintSettings`, `ConstraintManager`, `Fixed`, `Point`, `Distance`, `Hinge`, `Slider`, `Cone`, `SwingTwist`, `SixDOF`, `Path`, `Pulley`, `Gear`, `RackAndPinion`, their settings and constraint-part types, `MotorSettings`, and `SpringSettings`. | **Verified** (`Brutal.Jolt/Generated/Classes/HingeConstraintSettings.gen.cs`, `Create`; `BodyInterface.gen.cs`, `CreateConstraint`; `PhysicsSystem.gen.cs`, `AddConstraint`, `RemoveConstraint`; `Constraint.gen.cs`, `GetSubType`, `AddRef`, `Release`, `Dispose`) |
| Soft bodies | `SoftBodySharedSettings`, `SoftBodyCreationSettings`, `SoftBodyShape`, `SoftBodyMotionProperties`, `SoftBodyContactListener`, `SoftBodyManifold`, `SoftBodyVertex`, and the soft-body constraint enums. | **Verified** (`Brutal.Jolt/Generated/Classes/SoftBodySharedSettings.gen.cs`, `CreateCube`, `CreateConstraints`; `SoftBodyCreationSettings.gen.cs`, `Create`; `SoftBodyMotionProperties.gen.cs`) |
| Vehicles | `VehicleConstraint`, `VehicleConstraintSettings`, `WheeledVehicleController`, `TrackedVehicleController`, `MotorcycleController`, the `Wheel*` and `Vehicle*` settings types, and the `VehicleCollisionTester*` types. | **Verified** (`Brutal.Jolt/Generated/Classes/VehicleConstraint.gen.cs`, `Create(Body, VehicleConstraintSettings)`, `GetController`, `GetWheels`; `VehicleConstraintSettings.gen.cs`, `Create`, `GetWheels`; `WheeledVehicleController.gen.cs`) |
| Characters | `Character`, `CharacterVirtual`, `CharacterSettings`, `CharacterVirtualSettings`, `CharacterContactListener`, and `CharacterVsCharacterCollision*`. | **Verified** (`Brutal.Jolt/Generated/Classes/CharacterVirtual.gen.cs`, `Create` overloads; `Character.gen.cs`, `Create`; `CharacterVirtualSettings.gen.cs`, `Create`) |
| Contact events | `ContactListener`, `ContactSettings`, `ContactManifold`, `SubShapeIDPair`, and `BodyInterface.WereBodiesInContact`. | **Verified** (`Brutal.Jolt/Generated/Classes/ContactListener.gen.cs`, `Create`, `OnContactValidate`, `OnContactAdded`, `OnContactPersisted`, `OnContactRemoved`; `Brutal.Jolt/Generated/Structs/ContactManifold.gen.cs`, `ContactSettings.gen.cs`, `SubShapeIDPair.gen.cs`) |
| Managed listener bases | 15 abstract `Managed*` classes, one per callback interface, that own a native proxy and forward virtuals to C#. Each records the first callback exception in `LastCallbackException` and returns it through `TakeCallbackException`. | **Verified** (`Brutal.Jolt/Generated/Classes/ManagedContactListener.gen.cs`, the class summary, `LastCallbackException`, `TakeCallbackException`, `Dispose`; the other 14 `Managed*` files follow the same generated shape) |
| Utility and serialization | `Factory`, `RTTI`, `PhysicsMaterial`, `PhysicsMaterialSimple`, `StreamIn`/`StreamOut` and their wrappers, the `*ToIDMap` types, `StateRecorder`, `DebugRenderer*`, `SkeletalAnimation`, and the inline-array helpers. | **Verified** (`Brutal.Jolt/Generated/Classes/Factory.gen.cs`, `Create`, `Register`, `GetAllClasses`; `StateRecorder.gen.cs`; `DebugRenderer.gen.cs`; `Brutal.Jolt/Generated/InlineArrays.gen.cs`, 15 helper structs) |

`ManagedContactListener` declares these `protected virtual` callbacks. They are protected, so the public symbol index does not list them; override them with `protected override`, not `public override`.

```csharp
protected virtual ValidateResult OnContactValidate(Body body1, Body body2, float3 baseOffset, in CollideShapeResult collisionResult);
protected virtual void OnContactAdded(Body body1, Body body2, in ContactManifold manifold, ref ContactSettings settings);
protected virtual void OnContactPersisted(Body body1, Body body2, in ContactManifold manifold, ref ContactSettings settings);
protected virtual void OnContactRemoved(in SubShapeIDPair subShapePair);
```

**Verified** (source declarations; a package compile probe overriding `OnContactAdded` with `in ContactManifold` succeeded, while `public override` and `ref ContactManifold` both fail).

Representative generated signatures:

```csharp
public static PhysicsSystem Create();
public void Init(
    uint maxBodies,
    uint numBodyMutexes,
    uint maxBodyPairs,
    uint maxContactConstraints,
    BroadPhaseLayerInterface broadPhaseLayerInterface,
    ObjectVsBroadPhaseLayerFilter objectVsBroadPhaseLayerFilter,
    ObjectLayerPairFilter objectLayerPairFilter
);
public PhysicsUpdateError Update(float deltaTime, int collisionSteps, TempAllocator tempAllocator, JobSystem jobSystem);
public BodyInterface GetBodyInterface();
public NativeArray<uint> GetBodies();
public void Dispose();

public Body CreateBody(BodyCreationSettings settings);
public void AddBody(uint bodyID, Activation activationMode);
public uint CreateAndAddBody(BodyCreationSettings settings, Activation activationMode);
public void RemoveBody(uint bodyID);
public void DestroyBody(uint bodyID);
public TwoBodyConstraint CreateConstraint(TwoBodyConstraintSettings settings, uint bodyID1, uint bodyID2);

public static SphereShape Create(float radius, PhysicsMaterial material = default);
public static BoxShapeSettings Create(float3 halfExtent, float convexRadius = 0.05f, PhysicsMaterial material = default);
public Shape AsBoxShape();

public static CharacterVirtual Create(CharacterVirtualSettings settings, float3 position, floatQuat rotation, PhysicsSystem system);
public static VehicleConstraint Create(Body vehicleBody, VehicleConstraintSettings settings);
```

- **Verified** (`Brutal.Jolt/Generated/Classes/PhysicsSystem.gen.cs`, `Create`, `Init`, `Update`, `GetBodyInterface`, `GetBodies`, `Dispose`; `BodyInterface.gen.cs`, `CreateBody`, `AddBody`, `CreateAndAddBody`, `RemoveBody`, `DestroyBody`, `CreateConstraint`; `SphereShape.gen.cs`, `Create`; `BoxShapeSettings.gen.cs`, `Create`; `Shape.gen.cs`, `AsBoxShape`; `CharacterVirtual.gen.cs`, `Create`; `VehicleConstraint.gen.cs`, `Create`; `samples/Docs/DocsJolt.cs` exercised `PhysicsSystem.Create`/`Init`/`Update`/`GetNumBodies`/`GetBodies`/`GetBodyLockInterface`/`SetContactListener`/`Dispose`, `BodyInterface.CreateBody`/`CreateSoftBody`/`PrepareAddBodies`/`AddBody`/`SetUserData`/`RemoveBody`/`DestroyBody`, `SphereShape.Create`, `BoxShape.Create`, `BoxShapeSettings.Create`, `SoftBodySharedSettings.CreateCube`, `SoftBodyCreationSettings.Create`, `BodyLockInterface.GetBodyStates`, and `ContactEventListener.Drain`)

Naming follows the rules in [`LARGE_LIBS_PLAN.md`](../LARGE_LIBS_PLAN.md): types and members are PascalCase, and generated imports keep the `Type_Method` form with `_<n>` overload suffixes. `docs/tools/check_names.py` reports 10,125 of 10,142 symbols covered (99.83%), with 17 exceptions: 15 inline-array type names (`byte_4288`, `float3_3`, `StaticArrayVec3_64`, and the like), the field `SoftBodySharedSettings.mInvBind`, and the method `TransformedShape.sGetBodyID`. **Verified** (`docs/api/jolt.exceptions.md`). The exception list is authoritative and is not repeated here.

## Skipped public types

Rows give the reason a type has no entry of its own above. Generated types are covered by the generated bindings table and by the generated reference pages.

| Type | Reason |
| --- | --- |
| `Jolt.PInvoke` generated imports | 3,220 raw `[LibraryImport]` declarations in 276 files; documented as the P/Invoke row and represented by the hand-written members above. |
| 269 `[InteropHandle]` structs | One generated handle struct per native object. `Pointer`, `IsNull`, `AddRef`/`Release`/`Dispose`, the `Create` factories, and the instance wrappers are generated. Their nested `Handle` types are package-only and listed in [`jolt.generated-types.md`](jolt.generated-types.md). |
| 33 generated struct files | Explicit or sequential native layouts with generated fields and accessors; the hand-written `BodyState`, `ContactEvent`, and `ConvexObject` are documented above. |
| 52 generated enums (27 files plus nested enums) | None has hand-written members except `BodyStateFlags`, `ContactEventKind`, and `ContactEventMask`, which are documented above. Declarations and all 228 members are in the enum appendix. |
| 15 `Managed*` listener bases | Generated callback proxies. `ManagedContactListener` demonstrates the shared shape: virtual callbacks, `LastCallbackException`, `TakeCallbackException`, and `Dispose`. |
| 15 inline-array helpers | Generated `[InlineArray]` and static-array layouts; their names are the 15 naming exceptions. |
| `NativeArrayBlock` | Internal shim header read in place by `NativeArray<T>` and `NativeHandleArray<T>`; not public. |

## Full type index

[`jolt.index.md`](jolt.index.md) — generated by `python docs/tools/gen_type_index.py Brutal.Jolt --output docs/api/jolt.index.md --enums-output docs/api/jolt.enums.md`.

Full enum member list with values: [`jolt.enums.md`](jolt.enums.md).

Package-only generated types: [`jolt.generated-types.md`](jolt.generated-types.md).

Naming exceptions: [`jolt.exceptions.md`](jolt.exceptions.md).

## Inferences

Triage: the closest-point/penetration geometry, soft-body cast, threaded `PrepareAddBodies`, `BodyState`, `ContactEvent.Removed`, and contact drain/`Dropped` claims were converted to sample assertions and removed from this table. The allocator/factory/type-registration ordering claim stays Unverified because the failure is a native abort.

| Claim | Evidence | Confidence |
| --- | --- | --- |
| `BodyInterface.PrepareAddBodies` returns a null batch when the native prepare fails, so the caller sees `IsNull()` instead of an exception. | The wrapper has no null check and no exception path; the generated `SphereShape.Create(SphereShapeSettings)` converts a null return into `JoltException`, so the two failure paths differ. | medium |
| The `NativeArray<T>` and `NativeHandleArray<T>` block header offsets match the shim's `JoltArrayBlock`, because the constructor reads `Data`, `Count`, and `Stride` directly. | `NativeArrayBlock` is `LayoutKind.Sequential` with the same field order; the shim header that asserts the layout is not in the checkout. | medium |
| Disposing a `PhysicsSystem` while bodies are still added leaks those bodies rather than destroying them. | `PhysicsSystem.Dispose` calls only `PhysicsSystem_Destroy`; the generated documentation puts body destruction on `BodyInterface`. The sample removes and destroys its body before disposal, so the leak path was not run. | medium |
| Contact callbacks arrive on Jolt worker threads when `PhysicsSystem.Update` uses a thread-pool job system. | The `Managed*` and `ContactEventListener` remarks state this; the sample records contacts and verifies the deterministic buffer boundary, but its job system has one thread, the callback thread identity is not asserted, and concurrent drains are not exercised. | medium |
