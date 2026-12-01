/*
 * DocsJolt
 *
 * Exercises the deterministic, CPU-only surface of Brutal.Jolt: the native load, the
 * hand-written shape and batch wrappers, handle defaults, shape refcounts, closest-point
 * and penetration geometry, soft-body motion casts, body-state snapshots, contact events,
 * and an initialized PhysicsSystem. Prints PASS/FAIL for each check.
 *
 * Jolt requires no GPU. Prints SKIPPED and exits 0 when the native library cannot load.
 */

#:property AllowUnsafeBlocks=true
#:package Ahwoo.BRUTAL.Jolt@2026.10.4

using Brutal.JoltApi;
using Brutal.Numerics;

static void Check(string name, bool condition, string? detail = null)
{
    Console.WriteLine($"{(condition ? "PASS" : "FAIL")} {name}{(detail is null ? "" : $": {detail}")}");
    if (!condition)
        Environment.ExitCode = 1;
}

static bool Near(float actual, float expected, float tolerance = 1e-4f) =>
    MathF.Abs(actual - expected) <= tolerance;

static bool Near3(float3 actual, float3 expected, float tolerance = 1e-4f) =>
    MathF.Abs(actual.X - expected.X) <= tolerance
    && MathF.Abs(actual.Y - expected.Y) <= tolerance
    && MathF.Abs(actual.Z - expected.Z) <= tolerance;

static bool Involves(in ContactEvent contactEvent, uint body1, uint body2) =>
    (contactEvent.Body1 == body1 && contactEvent.Body2 == body2)
    || (contactEvent.Body1 == body2 && contactEvent.Body2 == body1);

static int IndexOf(ContactEvent[] events, int count, Func<ContactEvent, bool> predicate)
{
    for (var index = 0; index < count; index++)
        if (predicate(events[index]))
            return index;
    return -1;
}

// --- Native load -----------------------------------------------------------

try
{
    Jolt.RegisterDefaultAllocator();
}
catch (DllNotFoundException ex)
{
    Console.WriteLine($"SKIPPED: the jolt native library is not loadable: {ex.Message}");
    return;
}

// The allocator, factory, and type registration are installed before any object exists. Omitting
// one of them aborts natively or corrupts the allocator, so the negative ordering cannot be
// asserted in-process; the sample exercises only the supported order.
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

static void Run()
{
    // --- Default handles ---------------------------------------------------

    Check("default(PhysicsSystem).IsNull()", default(PhysicsSystem).IsNull());
    Check("default(SphereShape).IsNull()", default(SphereShape).IsNull());
    default(SphereShape).Dispose(); // must be a no-op on a default handle
    Check("Dispose on a default SphereShape did not throw", true);

    // --- Hand-written struct layouts ---------------------------------------

    Check("BodyState is 64 bytes", System.Runtime.InteropServices.Marshal.SizeOf<BodyState>() == 64);
    Check("ContactEvent is 64 bytes", System.Runtime.InteropServices.Marshal.SizeOf<ContactEvent>() == 64);
    Check("ConvexObject is 112 bytes", System.Runtime.InteropServices.Marshal.SizeOf<ConvexObject>() == 112);
    Check("default(BodyState) is not valid", !default(BodyState).IsValid && !default(BodyState).IsActive);

    // --- Closest-point geometry --------------------------------------------

    var segmentA = new float3(2f, -1f, 0f);
    var segmentB = new float3(2f, 1f, 0f);
    Check(
        "segment barycentric coordinates put the origin projection at the midpoint",
        Jolt.GetBaryCentricCoordinates(segmentA, segmentB, out var segmentU, out var segmentV)
            && Near(segmentU, 0.5f)
            && Near(segmentV, 0.5f),
        $"u={segmentU.ToString("R")}, v={segmentV.ToString("R")}"
    );
    Check(
        "a degenerate segment reports no barycentric result",
        !Jolt.GetBaryCentricCoordinates(segmentA, segmentA, out _, out _)
    );

    var triangleA = new float3(1f, 0f, 0f);
    var triangleB = new float3(0f, 1f, 0f);
    var triangleC = new float3(0f, 0f, 1f);
    Check(
        "triangle barycentric coordinates project the origin to the centroid",
        Jolt.GetBaryCentricCoordinates(triangleA, triangleB, triangleC, out var triangleU, out var triangleV, out var triangleW)
            && Near(triangleU, 1f / 3f)
            && Near(triangleV, 1f / 3f)
            && Near(triangleW, 1f / 3f),
        $"u={triangleU.ToString("R")}, v={triangleV.ToString("R")}, w={triangleW.ToString("R")}"
    );
    Check(
        "a degenerate triangle reports no barycentric result",
        !Jolt.GetBaryCentricCoordinates(new float3(0f, 0f, 0f), new float3(1f, 0f, 0f), new float3(2f, 0f, 0f), out _, out _, out _)
    );

    var linePoint = Jolt.GetClosestPointOnLine(new float3(1f, -1f, 0f), new float3(1f, 2f, 0f), out var lineSet);
    Check(
        "the closest point on a segment is the interior projection",
        Near3(linePoint, new float3(1f, 0f, 0f)) && lineSet == 3,
        $"point={linePoint}, set={lineSet}"
    );

    var trianglePoint = Jolt.GetClosestPointOnTriangle(triangleA, triangleB, triangleC, out var triangleSet);
    Check(
        "the closest point on a triangle is the centroid projection",
        Near3(trianglePoint, new float3(1f / 3f, 1f / 3f, 1f / 3f)) && triangleSet == 7,
        $"point={trianglePoint}, set={triangleSet}"
    );

    var tetrahedronPoint = Jolt.GetClosestPointOnTetrahedron(
        new float3(1f, 0f, 0f),
        new float3(0f, 1f, 0f),
        new float3(0f, 0f, 1f),
        new float3(-1f, -1f, -1f),
        out var tetrahedronSet
    );
    Check(
        "the closest point on a tetrahedron enclosing the origin is the origin",
        Near3(tetrahedronPoint, float3.Zero) && tetrahedronSet == 15,
        $"point={tetrahedronPoint}, set={tetrahedronSet}"
    );

    // --- Penetration-depth geometry ----------------------------------------

    var deepestDirection = new float3(1f, 0f, 0f);
    var overlaps = Jolt.GetPenetrationDepth(
        ConvexObject.Sphere(float3.Zero, 1f),
        ConvexObject.Sphere(new float3(1.5f, 0f, 0f), 1f),
        0f,
        1e-4f,
        ref deepestDirection,
        out var deepestOnA,
        out var deepestOnB
    );
    Check("two overlapping spheres report an intersection", overlaps);
    Check(
        "the penetration depth between the spheres is 0.5",
        Near(float3.Distance(deepestOnA, deepestOnB), 0.5f, 1e-3f),
        $"{deepestOnA}..{deepestOnB}"
    );
    Check(
        "the refined penetration vector points along the centres with the penetration length",
        Near(deepestDirection.Length(), 0.5f, 1e-3f) && Near(MathF.Abs(deepestDirection.X), 0.5f, 1e-3f),
        deepestDirection.ToString()
    );

    var separatedDirection = new float3(1f, 0f, 0f);
    var separates = Jolt.GetPenetrationDepth(
        ConvexObject.Sphere(float3.Zero, 1f),
        ConvexObject.Sphere(new float3(3f, 0f, 0f), 1f),
        0f,
        1e-4f,
        ref separatedDirection,
        out var separatedOnA,
        out var separatedOnB
    );
    Check("two separated spheres report no intersection", !separates);
    Check(
        "a separated pair writes zero contact points",
        separatedOnA == float3.Zero && separatedOnB == float3.Zero,
        $"{separatedOnA}..{separatedOnB}"
    );

    // --- Created shape and refcount ---------------------------------------

    using var sphere = SphereShape.Create(2f);
    Check("SphereShape.Create(2f) is not null", !sphere.IsNull());
    Check("SphereShape.GetRadius() is 2", sphere.GetRadius() == 2f, sphere.GetRadius().ToString("R"));

    var bounds = sphere.GetLocalBounds();
    Check(
        "SphereShape.GetLocalBounds() is [-2,-2,-2]..[2,2,2]",
        bounds.Min == new float3(-2f, -2f, -2f) && bounds.Max == new float3(2f, 2f, 2f),
        $"{bounds.Min}..{bounds.Max}"
    );

    var initialRefCount = sphere.GetRefCount();
    Check("a new shape holds one reference", initialRefCount == 1, initialRefCount.ToString());
    sphere.AddRef();
    Check("AddRef raises the reference count", sphere.GetRefCount() == initialRefCount + 1);
    sphere.Release();
    Check("Release drops the reference count", sphere.GetRefCount() == initialRefCount);

    // Shape settings round-trip through the created shape.
    using var boxSettings = BoxShapeSettings.Create(new float3(1f, 2f, 3f), 0.05f, default);
    Check(
        "BoxShapeSettings stores its half extent",
        boxSettings.GetHalfExtent() == new float3(1f, 2f, 3f)
    );
    Check("BoxShapeSettings stores its convex radius", boxSettings.GetConvexRadius() == 0.05f);
    using var boxShape = boxSettings.CreateShape();
    Check("BoxShapeSettings.CreateShape() returns a shape", !boxShape.IsNull());
    Check("the created shape reports the box subtype", boxShape.GetSubType() == ShapeSubType.Box);

    // --- Empty physics system ---------------------------------------------

    var emptySystem = PhysicsSystem.Create();
    Check("PhysicsSystem.Create() is not null", !emptySystem.IsNull());
    Check("a new system has no bodies", emptySystem.GetNumBodies() == 0, emptySystem.GetNumBodies().ToString());
    emptySystem.Dispose();
    Check("PhysicsSystem.Dispose() ran on an empty system", true);

    // --- Prepared batch add ------------------------------------------------

    using var tempAllocator = TempAllocatorImpl.Create(1024 * 1024);
    using var jobSystem = JobSystemThreadPool.Create(256, 4, 1);
    using var broadPhaseLayers = BroadPhaseLayerInterfaceTable.Create(1, 1);
    broadPhaseLayers.MapObjectToBroadPhaseLayer(0, 0);
    using var pairFilter = ObjectLayerPairFilterTable.Create(1);
    pairFilter.EnableCollision(0, 0);
    using var broadPhaseFilter = ObjectVsBroadPhaseLayerFilterTable.Create(broadPhaseLayers, 1, pairFilter, 1);

    using var system = PhysicsSystem.Create();
    system.Init(16, 0, 128, 128, broadPhaseLayers, broadPhaseFilter, pairFilter);
    Check("an initialized system has no bodies", system.GetNumBodies() == 0);

    using (var bodies = system.GetBodies())
    {
        Check("GetBodies() returns an empty owned buffer", !bodies.IsNull() && bodies.Length == 0);
    }

    var bodyInterface = system.GetBodyInterface();
    using var bodySettings = BodyCreationSettings.Create(
        sphere,
        new float3(0f, 5f, 0f),
        floatQuat.Identity,
        MotionType.Dynamic,
        0
    );
    var body = bodyInterface.CreateBody(bodySettings);
    Check("CreateBody returns a body with the prepared ID", body.GetID() != 0);

    using var batch = bodyInterface.PrepareAddBodies(new[] { body.GetID() });
    Check("a prepared batch is not committed yet", !batch.IsCommitted);
    batch.Commit(Activation.Activate);
    Check("Commit marks the batch committed", batch.IsCommitted);
    batch.Commit(); // committing again does nothing
    Check("a second Commit leaves one body in the system", system.GetNumBodies() == 1, system.GetNumBodies().ToString());
    Check("IsCommitted stays true after a second Commit", batch.IsCommitted);

    batch.Dispose();
    Check("Dispose marks the batch empty", batch.IsNull());

    // PrepareAddBodies copies the IDs and may run off the main thread: prepare two bodies on a
    // worker, overwrite the caller's array, then commit the batch.
    var copyBodyA = bodyInterface.CreateBody(bodySettings);
    var copyBodyB = bodyInterface.CreateBody(bodySettings);
    var copyBodyAId = copyBodyA.GetID();
    var copyBodyBId = copyBodyB.GetID();
    var copyIds = new[] { copyBodyAId, copyBodyBId };
    BodyAddBatch? threadedBatch = null;
    Exception? threadedFailure = null;
    var preparer = new System.Threading.Thread(() =>
    {
        try
        {
            threadedBatch = bodyInterface.PrepareAddBodies(copyIds);
        }
        catch (Exception ex)
        {
            threadedFailure = ex;
        }
    });
    preparer.Start();
    preparer.Join();

    Check(
        "PrepareAddBodies can run on a background thread",
        threadedBatch is not null && threadedFailure is null,
        threadedFailure?.Message
    );
    Check(
        "a background prepare does not add the bodies yet",
        !bodyInterface.IsAdded(copyBodyAId)
            && !bodyInterface.IsAdded(copyBodyBId)
            && system.GetNumBodies() == 3,
        system.GetNumBodies().ToString()
    );
    if (threadedBatch is not null)
    {
        Array.Fill(copyIds, 0u);
        threadedBatch.Commit(Activation.Activate);
        Check(
            "reusing the ID array after prepare still adds both bodies",
            bodyInterface.IsAdded(copyBodyAId) && bodyInterface.IsAdded(copyBodyBId)
        );
        threadedBatch.Dispose();
    }

    if (bodyInterface.IsAdded(copyBodyAId))
        bodyInterface.RemoveBody(copyBodyAId);
    bodyInterface.DestroyBody(copyBodyAId);
    if (bodyInterface.IsAdded(copyBodyBId))
        bodyInterface.RemoveBody(copyBodyBId);
    bodyInterface.DestroyBody(copyBodyBId);
    Check("destroying the batch-created bodies restores one body", system.GetNumBodies() == 1);

    // A batch disposed before Commit aborts the add: the body stays out of the system.
    var pendingBody = bodyInterface.CreateBody(bodySettings);
    Check("a created body is not added yet", !bodyInterface.IsAdded(pendingBody.GetID()));
    Check("GetNumBodies counts created bodies, not only added ones", system.GetNumBodies() == 2, system.GetNumBodies().ToString());
    var abortedBatch = bodyInterface.PrepareAddBodies(new[] { pendingBody.GetID() });
    abortedBatch.Dispose();
    Check("an uncommitted batch leaves the body unadded", !bodyInterface.IsAdded(pendingBody.GetID()));
    bodyInterface.DestroyBody(pendingBody.GetID());

    // --- BodyState: live static body and stale ID --------------------------

    using var stateShape = SphereShape.Create(0.5f);
    using var stateSettings = BodyCreationSettings.Create(
        stateShape,
        new float3(1f, 2f, 3f),
        floatQuat.Identity,
        MotionType.Static,
        0
    );
    var stateBody = bodyInterface.CreateBody(stateSettings);
    var stateBodyId = stateBody.GetID();
    bodyInterface.AddBody(stateBodyId, Activation.DontActivate);
    const ulong stateUserData = 0x5A5A5A5A5A5A5A5AUL;
    bodyInterface.SetUserData(stateBodyId, stateUserData);

    BodyLockInterface bodyLock = system.GetBodyLockInterface();
    Span<BodyState> states = stackalloc BodyState[1];
    bodyLock.GetBodyStates(new[] { stateBodyId }, states);
    Check(
        "BodyState reads a live static body as valid and inactive",
        states[0].IsValid && !states[0].IsActive
    );
    Check(
        "BodyState reports the static body's position",
        Near3(states[0].Position, new float3(1f, 2f, 3f)),
        states[0].Position.ToString()
    );
    Check(
        "a static body reads zero linear and angular velocity",
        states[0].LinearVelocity == float3.Zero && states[0].AngularVelocity == float3.Zero,
        $"{states[0].LinearVelocity} / {states[0].AngularVelocity}"
    );
    Check(
        "BodyState carries the body's user data",
        states[0].UserData == stateUserData,
        $"0x{states[0].UserData:X16}"
    );
    Check(
        "a static body's rotation is the identity",
        states[0].Rotation == floatQuat.Identity,
        states[0].Rotation.ToString()
    );

    bodyInterface.RemoveBody(stateBodyId);
    bodyInterface.DestroyBody(stateBodyId);

    // Pre-fill the slot so the zeroing is observed, not the buffer's previous contents.
    states[0] = new BodyState
    {
        Position = new float3(9f, 9f, 9f),
        Flags = BodyStateFlags.Valid | BodyStateFlags.Active,
        Rotation = new floatQuat(1f, 2f, 3f, 4f),
        LinearVelocity = new float3(9f),
        AngularVelocity = new float3(9f),
        UserData = 0xDEADBEEFDEADBEEFUL,
    };
    bodyLock.GetBodyStates(new[] { stateBodyId }, states);
    Check(
        "a stale body ID reads back invalid and inactive",
        !states[0].IsValid && !states[0].IsActive
    );
    Check(
        "a stale body ID zeroes position, velocities, and user data",
        states[0].Position == float3.Zero
            && states[0].LinearVelocity == float3.Zero
            && states[0].AngularVelocity == float3.Zero
            && states[0].UserData == 0,
        $"{states[0].Position} / {states[0].LinearVelocity} / {states[0].AngularVelocity} / 0x{states[0].UserData:X16}"
    );
    Check(
        "a stale body ID reads the identity rotation",
        states[0].Rotation == floatQuat.Identity,
        states[0].Rotation.ToString()
    );

    bodyInterface.RemoveBody(body.GetID());
    bodyInterface.DestroyBody(body.GetID());
    Check("removing and destroying the body empties the system", system.GetNumBodies() == 0);

    // --- Soft-body motion properties cast ---------------------------------

    using var softSharedSettings = SoftBodySharedSettings.CreateCube(2, 0.2f);
    var softVertexCount = softSharedSettings.GetVertices().Length;
    Check("SoftBodySharedSettings.CreateCube(2, 0.2f) builds a vertex list", softVertexCount > 0, softVertexCount.ToString());

    using var softCreationSettings = SoftBodyCreationSettings.Create(
        softSharedSettings,
        new float3(20f, 10f, 0f),
        floatQuat.Identity,
        0
    );
    softCreationSettings.SetGravityFactor(0f);
    var softBody = bodyInterface.CreateSoftBody(softCreationSettings);
    var softBodyId = softBody.GetID();
    bodyInterface.AddBody(softBodyId, Activation.Activate);
    Check(
        "CreateSoftBody creates and AddBody adds a live soft body",
        !softBody.IsNull() && !softBodyId.Equals(0u) && bodyInterface.IsAdded(softBodyId),
        softBodyId.ToString()
    );

    var motionProperties = softBody.GetMotionProperties();
    var softMotionProperties = motionProperties.AsSoftBodyMotionProperties();
    Check(
        "AsSoftBodyMotionProperties returns a non-null soft-body motion view",
        !softMotionProperties.IsNull()
    );
    Check(
        "the soft-body view reaches its first and last vertices",
        softVertexCount > 0
            && softMotionProperties.GetVertex(0).InvMass > 0f
            && softMotionProperties.GetVertex((uint)(softVertexCount - 1)).InvMass > 0f
    );
    Check(
        "the soft-body view reports the creation vertex radius",
        Near(softMotionProperties.GetVertexRadius(), softCreationSettings.GetVertexRadius()),
        $"{softMotionProperties.GetVertexRadius().ToString("R")} vs {softCreationSettings.GetVertexRadius().ToString("R")}"
    );

    bodyInterface.RemoveBody(softBodyId);
    bodyInterface.DestroyBody(softBodyId);
    Check("destroying the soft body empties the system", system.GetNumBodies() == 0);

    // --- Contact events: order, Removed fields, drain and Dropped ----------

    using var floorShape = BoxShape.Create(new float3(10f, 0.5f, 10f), 0f);
    using var floorSettings = BodyCreationSettings.Create(
        floorShape,
        float3.Zero,
        floatQuat.Identity,
        MotionType.Static,
        0
    );
    var floorBody = bodyInterface.CreateBody(floorSettings);
    var floorId = floorBody.GetID();
    bodyInterface.AddBody(floorId, Activation.DontActivate);
    bodyInterface.SetUserData(floorId, 0xF100UL);

    using var ballShape = SphereShape.Create(0.5f);
    using var ballASettings = BodyCreationSettings.Create(
        ballShape,
        new float3(-1f, 0.95f, 0f),
        floatQuat.Identity,
        MotionType.Dynamic,
        0
    );
    ballASettings.SetAllowSleeping(false);
    var ballA = bodyInterface.CreateBody(ballASettings);
    var ballAId = ballA.GetID();
    bodyInterface.AddBody(ballAId, Activation.Activate);
    bodyInterface.SetUserData(ballAId, 0xA100UL);
    var ballBId = 0u;

    using (var listener = new ContactEventListener(16, ContactEventMask.AddedAndRemoved))
    {
        system.SetContactListener(listener.Handle);
        try
        {
            var events = new ContactEvent[16];

            // Ball A starts overlapping the floor, and the listener is installed, but no update has
            // run: the callback buffer must still be empty.
            Check(
                "the listener has no pending event before the first update",
                listener.Pending == 0,
                listener.Pending.ToString()
            );

            // One update of overlapping bodies must fill the buffer; the sample does not drain
            // during the update, so this boundary is deterministic.
            system.Update(1f / 60f, 1, tempAllocator, jobSystem);
            Check(
                "one update with overlapping bodies records one Added event",
                listener.Pending == 1,
                listener.Pending.ToString()
            );

            // Ball B starts already overlapping the floor, so its Added event lands in the next
            // update, after ball A's buffered event.
            using var ballBSettings = BodyCreationSettings.Create(
                ballShape,
                new float3(1f, 0.55f, 0f),
                floatQuat.Identity,
                MotionType.Dynamic,
                0
            );
            ballBSettings.SetAllowSleeping(false);
            var ballB = bodyInterface.CreateBody(ballBSettings);
            ballBId = ballB.GetID();
            bodyInterface.AddBody(ballBId, Activation.Activate);
            bodyInterface.SetUserData(ballBId, 0xB200UL);

            system.Update(1f / 60f, 1, tempAllocator, jobSystem);
            Check("ball B records a second, newer Added event", listener.Pending == 2, listener.Pending.ToString());

            var oneEvent = new ContactEvent[1];
            var firstCopied = listener.Drain(oneEvent, out var firstRemaining);
            Check(
                "Drain copies the oldest event and leaves the rest",
                firstCopied == 1
                    && firstRemaining == 1
                    && oneEvent[0].Kind == ContactEventKind.Added
                    && Involves(oneEvent[0], floorId, ballAId),
                $"{oneEvent[0].Kind} {oneEvent[0].Body1}/{oneEvent[0].Body2}"
            );

            var rest = new ContactEvent[4];
            var restCopied = listener.Drain(rest, out var restRemaining);
            Check(
                "the second Drain returns the newer event and empties the buffer",
                restCopied == 1
                    && restRemaining == 0
                    && rest[0].Kind == ContactEventKind.Added
                    && Involves(rest[0], floorId, ballBId),
                $"{rest[0].Kind} {rest[0].Body1}/{rest[0].Body2}"
            );
            Check(
                "Drain empties the buffer and Pending reaches zero",
                listener.Pending == 0,
                listener.Pending.ToString()
            );

            // Lift ball A away from the floor; the next update reports the contact end.
            bodyInterface.SetPositionAndRotation(
                ballAId,
                new float3(-1f, 8f, 0f),
                floatQuat.Identity,
                Activation.Activate
            );
            for (var step = 0; step < 5; step++)
                system.Update(1f / 60f, 1, tempAllocator, jobSystem);

            var removedCount = listener.Drain(events, out _);
            var removedIndex = IndexOf(
                events,
                (int)removedCount,
                contactEvent => contactEvent.Kind == ContactEventKind.Removed
                    && Involves(contactEvent, floorId, ballAId)
            );
            Check("a separated body records a Removed event", removedIndex >= 0, removedCount.ToString());

            if (removedIndex >= 0)
            {
                var removed = events[removedIndex];
                Check(
                    "a Removed event carries the body IDs but zero geometry",
                    removed.PenetrationDepth == 0f
                        && removed.Normal == float3.Zero
                        && removed.Point == float3.Zero,
                    $"depth={removed.PenetrationDepth.ToString("R")}, normal={removed.Normal}, point={removed.Point}"
                );
                Check(
                    "a Removed event zeroes both user-data values",
                    removed.UserData1 == 0 && removed.UserData2 == 0,
                    $"0x{removed.UserData1:X16} / 0x{removed.UserData2:X16}"
                );
            }
        }
        finally
        {
            system.SetContactListener(default(ContactListener));
        }
    }

    // --- Contact listener overflow and Dropped -----------------------------

    // Park ball B just inside the floor so every update produces one Persisted event.
    bodyInterface.SetPositionAndRotation(
        ballBId,
        new float3(1f, 0.45f, 0f),
        floatQuat.Identity,
        Activation.Activate
    );

    using (var overflowListener = new ContactEventListener(2, ContactEventMask.Persisted))
    {
        system.SetContactListener(overflowListener.Handle);
        try
        {
            var overflowGuard = 0;
            while (overflowListener.Pending < overflowListener.Capacity && overflowGuard < 120)
            {
                bodyInterface.SetPositionAndRotation(
                    ballBId,
                    new float3(1f, 0.45f, 0f),
                    floatQuat.Identity,
                    Activation.Activate
                );
                system.Update(1f / 60f, 1, tempAllocator, jobSystem);
                overflowGuard++;
            }
            Check(
                "the listener buffer fills to Capacity when it is not drained",
                overflowListener.Pending == overflowListener.Capacity && overflowListener.Capacity == 2,
                $"{overflowListener.Pending}/{overflowListener.Capacity}"
            );

            var droppedBefore = overflowListener.Dropped;
            for (var step = 0; step < 3; step++)
            {
                bodyInterface.SetPositionAndRotation(
                    ballBId,
                    new float3(1f, 0.45f, 0f),
                    floatQuat.Identity,
                    Activation.Activate
                );
                system.Update(1f / 60f, 1, tempAllocator, jobSystem);
            }
            Check(
                "events past Capacity are lost and counted in Dropped",
                overflowListener.Dropped > droppedBefore && overflowListener.Pending == 2,
                $"{overflowListener.Dropped} after {droppedBefore}"
            );

            var oneEvent = new ContactEvent[1];
            var copied = overflowListener.Drain(oneEvent, out var leftover);
            Check(
                "Drain copies one event and reports the leftover count",
                copied == 1 && leftover == 1 && oneEvent[0].Kind == ContactEventKind.Persisted,
                $"{copied} copied, {leftover} left"
            );

            var droppedAfterDrain = overflowListener.Dropped;
            var drained = overflowListener.Drain(new ContactEvent[8], out leftover);
            Check(
                "Drain empties the buffer and leftover reaches zero",
                drained == 1 && leftover == 0,
                $"{drained} copied, {leftover} left"
            );
            Check(
                "Dropped is per-listener and is not reset by Drain",
                overflowListener.Dropped == droppedAfterDrain,
                overflowListener.Dropped.ToString()
            );
        }
        finally
        {
            system.SetContactListener(default(ContactListener));
        }
    }

    bodyInterface.RemoveBody(ballAId);
    bodyInterface.DestroyBody(ballAId);
    bodyInterface.RemoveBody(ballBId);
    bodyInterface.DestroyBody(ballBId);
    bodyInterface.RemoveBody(floorId);
    bodyInterface.DestroyBody(floorId);
    Check("the contact bodies are cleaned up", system.GetNumBodies() == 0, system.GetNumBodies().ToString());
}

Console.WriteLine(Environment.ExitCode == 0 ? "ALL CHECKS PASSED" : "CHECKS FAILED");
