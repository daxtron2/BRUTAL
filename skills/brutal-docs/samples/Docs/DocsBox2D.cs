/*
 * DocsBox2D
 *
 * Creates a world, drops a dynamic box onto a static ground, steps the world at a fixed
 * rate, and asserts the resting height and the contact manifold. Also checks the default
 * world, body, and shape definitions, a revolute joint over the settled pair, the
 * order in which handle ids become invalid as joints, bodies, and the world are destroyed,
 * and the world-owned buffering of body move event arrays across steps.
 *
 * Beyond the simulation it checks that shape factories clone the definition and geometry,
 * that contact and sensor events need the matching shape flags, that a new shape reports
 * no contact until the next step, that the process holds 128 concurrent worlds and rejects
 * the 129th, and that a debug draw frame reaches managed callbacks.
 */

#:property AllowUnsafeBlocks=true
#:package Ahwoo.Brutal.Box2D@2026.10.2
#:package Ahwoo.Brutal.Numerics@2026.10.2

using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Brutal.Box2DApi;
using Brutal.Numerics;

Run();

static void Check(string name, bool condition, string detail)
{
    Console.WriteLine($"{(condition ? "PASS" : "FAIL")} {name}: {detail}");
    if (!condition)
        Environment.ExitCode = 1;
}

// Creates a static sensor circle over a dynamic box and reports the first step's sensor
// begin events. Sensor events need EnableSensorEvents on both the sensor and the visitor.
static unsafe (int BeginCount, bool NamesShapes) RunSensorStep(bool sensorEvents, bool visitorEvents)
{
    var world = Box2D.CreateWorld(B2WorldDef.Default);
    var sensorDef = B2ShapeDef.Default;
    sensorDef.IsSensor = true;
    sensorDef.EnableSensorEvents = sensorEvents;
    var visitorDef = B2ShapeDef.Default;
    visitorDef.EnableSensorEvents = visitorEvents;

    var sensorBody = world.CreateBody(new B2BodyDef { Position = new float2(0, 0) });
    var sensorShape = sensorBody.CreateCircleShape(sensorDef, new B2Circle { Radius = 1f });
    var visitorBody = world.CreateBody(new B2BodyDef { Type = B2BodyType.Dynamic, Position = new float2(0, 0) });
    var visitorShape = visitorBody.CreatePolygonShape(visitorDef, Box2D.MakeBox(0.5f, 0.5f));

    world.Step(1.0f / 60.0f, 4);
    var events = world.GetSensorEvents();
    var namesShapes = events.BeginCount == 1
        && events.BeginEvents[0].SensorShapeId.Equals(sensorShape)
        && events.BeginEvents[0].VisitorShapeId.Equals(visitorShape);
    var result = (events.BeginCount, namesShapes);

    visitorBody.Dispose();
    world.Dispose();
    return result;
}

static unsafe void Run()
{
    var version = Box2D.GetVersion();
    Console.WriteLine($"Box2D version {version.Major}.{version.Minor}.{version.Revision}");
    Check("GetVersion reports major 3", version.Major == 3, $"{version.Major}.{version.Minor}.{version.Revision}");

    // The default definitions come from the native library through B2*Def.Default.
    var worldDef = B2WorldDef.Default;
    Console.WriteLine($"default gravity ({worldDef.Gravity.X}, {worldDef.Gravity.Y})");
    Check(
        "B2WorldDef.Default gravity is (0, -10)",
        worldDef.Gravity.Equals(new float2(0, -10)),
        worldDef.Gravity.ToString()
    );
    Check("B2BodyDef.Default type is Static", B2BodyDef.Default.Type == B2BodyType.Static, B2BodyDef.Default.Type.ToString());
    Check("B2ShapeDef.Default density is 1", B2ShapeDef.Default.Density == 1f, B2ShapeDef.Default.Density.ToString());
    Check(
        "B2Rot.Identity is (0, 1)",
        B2Rot.Identity.S == 0f && B2Rot.Identity.C == 1f,
        $"s {B2Rot.Identity.S}, c {B2Rot.Identity.C}"
    );

    var world = Box2D.CreateWorld(worldDef);
    bool worldValid = world.IsValid();
    Check("created world is valid", worldValid, $"valid {worldValid}");

    // A static ground whose top surface is at y = 0.
    var ground = world.CreateBody(new B2BodyDef { Position = new float2(0, -0.5f) });
    var groundShape = ground.CreatePolygonShape(B2ShapeDef.Default, Box2D.MakeBox(10, 0.5f));
    Check("ground body type is Static", ground.GetBodyType() == B2BodyType.Static, ground.GetBodyType().ToString());
    Check("ground has one shape", ground.GetShapeCount() == 1, ground.GetShapeCount().ToString());

    // A 1x1 dynamic box, five units above the ground.
    var box = world.CreateBody(new B2BodyDef { Type = B2BodyType.Dynamic, Position = new float2(0, 5) });
    var boxShape = box.CreatePolygonShape(B2ShapeDef.Default, Box2D.MakeBox(0.5f, 0.5f));
    Check("box body type is Dynamic", box.GetBodyType() == B2BodyType.Dynamic, box.GetBodyType().ToString());
    Check("box mass is 1 kg", MathF.Abs(box.GetMass() - 1f) < 1e-4f, box.GetMass().ToString("F6"));

    // Five seconds at 60 Hz with four sub-steps.
    const float TimeStep = 1.0f / 60.0f;
    const int SubSteps = 4;
    const int Steps = 300;

    var contactBuffer = new B2ContactData[8];
    var contactCount = 0;
    var touchingSteps = 0;
    for (var step = 0; step < Steps; step++)
    {
        world.Step(TimeStep, SubSteps);
        contactCount = box.GetContactData(in contactBuffer[0], contactBuffer.Length);
        if (contactCount > 0)
            touchingSteps++;
    }

    var position = box.GetPosition();
    Console.WriteLine(
        $"box rests at ({position.X:F4}, {position.Y:F4}) after {Steps * TimeStep:F1} s, touching on {touchingSteps} of {Steps} steps"
    );
    Check("box final height is 0.5", MathF.Abs(position.Y - 0.5f) < 0.01f, position.Y.ToString("F4"));
    Check("box did not drift sideways", MathF.Abs(position.X) < 0.01f, position.X.ToString("F4"));

    Check("box reports a contact after settling", contactCount > 0, contactCount.ToString());
    var manifold = contactBuffer[0].Manifold;
    Console.WriteLine($"contact normal ({manifold.Normal.X:F4}, {manifold.Normal.Y:F4}) with {manifold.PointCount} point(s)");
    Check("contact normal is vertical", MathF.Abs(manifold.Normal.Y) > 0.9f, manifold.Normal.Y.ToString("F4"));
    Check("contact manifold has at least one point", manifold.PointCount >= 1, manifold.PointCount.ToString());
    var involvesBox = contactBuffer[0].ShapeIdA.Equals(boxShape) || contactBuffer[0].ShapeIdB.Equals(boxShape);
    Check("contact names the box shape", involvesBox, $"{contactBuffer[0].ShapeIdA} / {contactBuffer[0].ShapeIdB}");

    // A revolute joint over the settled pair, so the joint path is exercised after the
    // height and contact measurements are taken.
    var anchor = position;
    var jointDef = new B2RevoluteJointDef
    {
        BodyIdA = ground,
        BodyIdB = box,
        LocalAnchorA = ground.GetLocalPoint(anchor),
        LocalAnchorB = box.GetLocalPoint(anchor),
    };
    var joint = world.CreateRevoluteJoint(jointDef);
    bool jointValid = joint.IsValid();
    Check("joint is valid", jointValid, $"valid {jointValid}");
    Check("joint type is Revolute", joint.GetJointType() == B2JointType.Revolute, joint.GetJointType().ToString());
    Check(
        "joint connects ground and box",
        joint.GetBodyA().Equals(ground) && joint.GetBodyB().Equals(box),
        $"{joint.GetBodyA()} / {joint.GetBodyB()}"
    );

    joint.Dispose();
    bool jointValidAfterDispose = joint.IsValid();
    Check("joint is invalid after Dispose", jointValidAfterDispose == false, $"valid {jointValidAfterDispose}");

    // Destroying a body destroys its shapes.
    box.Dispose();
    bool boxValid = box.IsValid();
    bool boxShapeValid = boxShape.IsValid();
    bool groundValid = ground.IsValid();
    Check("box is invalid after Dispose", boxValid == false, $"valid {boxValid}");
    Check("box shape is invalid after body Dispose", boxShapeValid == false, $"valid {boxShapeValid}");
    Check("ground survives box disposal", groundValid, $"valid {groundValid}");

    // Destroying the world destroys the remaining bodies and shapes.
    world.Dispose();
    bool worldValidAfterDispose = world.IsValid();
    bool groundValidAfterDispose = ground.IsValid();
    bool groundShapeValidAfterDispose = groundShape.IsValid();
    Check("world is invalid after Dispose", worldValidAfterDispose == false, $"valid {worldValidAfterDispose}");
    Check("ground is invalid after world Dispose", groundValidAfterDispose == false, $"valid {groundValidAfterDispose}");
    Check(
        "ground shape is invalid after world Dispose",
        groundShapeValidAfterDispose == false,
        $"valid {groundShapeValidAfterDispose}"
    );

    // Buffered event arrays are owned by the world: the same storage is rewritten by the next Step.
    unsafe
    {
        var eventWorld = Box2D.CreateWorld(B2WorldDef.Default);
        var falling = eventWorld.CreateBody(new B2BodyDef { Type = B2BodyType.Dynamic, Position = new float2(0, 5) });
        falling.CreatePolygonShape(B2ShapeDef.Default, Box2D.MakeBox(0.5f, 0.5f));

        const float EventStep = 1.0f / 60.0f;
        eventWorld.Step(EventStep, 4);
        var firstEvents = eventWorld.GetBodyEvents();
        Check("a step reports one body move event", firstEvents.MoveCount == 1, firstEvents.MoveCount.ToString());
        var firstY = firstEvents.MoveEvents[0].Transform.P.Y;

        eventWorld.Step(EventStep, 4);
        var rereadY = firstEvents.MoveEvents[0].Transform.P.Y;
        Check(
            "the step-one event array no longer holds the step-one value",
            rereadY != firstY,
            $"{firstY:F6} -> {rereadY:F6}"
        );
        var secondEvents = eventWorld.GetBodyEvents();
        Check(
            "the step-two event array reports the value now buffered at the old pointer",
            secondEvents.MoveEvents[0].Transform.P.Y == rereadY,
            secondEvents.MoveEvents[0].Transform.P.Y.ToString("F6")
        );
        Check(
            "the event buffer is reused by the next step",
            firstEvents.MoveEvents == secondEvents.MoveEvents,
            $"{((nint)firstEvents.MoveEvents).ToString("X")} / {((nint)secondEvents.MoveEvents).ToString("X")}"
        );

        falling.Dispose();
        eventWorld.Dispose();
    }

    // A shape factory clones the definition and the geometry. Mutating either source
    // afterwards must not change what the shape stored.
    var cloneWorld = Box2D.CreateWorld(B2WorldDef.Default);
    var cloneBody = cloneWorld.CreateBody(new B2BodyDef { Type = B2BodyType.Dynamic });
    var cloneDef = B2ShapeDef.Default;
    cloneDef.Density = 3f;
    cloneDef.Material.Friction = 0.25f;
    cloneDef.IsSensor = true;
    var sourcePolygon = Box2D.MakeBox(0.5f, 0.5f);
    var sourceVertex = sourcePolygon.Vertices[0];
    var sourceCount = sourcePolygon.Count;
    var clonedPolygon = cloneBody.CreatePolygonShape(cloneDef, sourcePolygon);

    cloneDef.Density = 9f;
    cloneDef.Material.Friction = 0.9f;
    cloneDef.IsSensor = false;
    sourcePolygon.Vertices[0] = new float2(50, 50);
    sourcePolygon.Radius = 0.75f;
    sourcePolygon.Count = 2;

    var storedPolygon = clonedPolygon.GetPolygon();
    Check("shape clone keeps the definition density", MathF.Abs(clonedPolygon.GetDensity() - 3f) < 1e-6f, clonedPolygon.GetDensity().ToString("F4"));
    Check("shape clone keeps the surface friction", MathF.Abs(clonedPolygon.GetFriction() - 0.25f) < 1e-6f, clonedPolygon.GetFriction().ToString("F4"));
    Check("shape clone keeps the sensor flag", (bool)clonedPolygon.IsSensor(), clonedPolygon.IsSensor().ToString());
    Check("shape clone keeps the polygon count", storedPolygon.Count == sourceCount, $"{storedPolygon.Count} / {sourceCount}");
    Check("shape clone keeps the polygon radius", storedPolygon.Radius == 0f, storedPolygon.Radius.ToString("F4"));
    Check("shape clone keeps the first polygon vertex", storedPolygon.Vertices[0].Equals(sourceVertex), $"{storedPolygon.Vertices[0]} / {sourceVertex}");

    var sourceCircle = new B2Circle { Center = new float2(0.25f, 0.1f), Radius = 0.4f };
    var clonedCircle = cloneBody.CreateCircleShape(B2ShapeDef.Default, sourceCircle);
    sourceCircle.Center = new float2(9, 9);
    sourceCircle.Radius = 2f;
    var storedCircle = clonedCircle.GetCircle();
    Check("shape clone keeps the circle center", storedCircle.Center.Equals(new float2(0.25f, 0.1f)), storedCircle.Center.ToString());
    Check("shape clone keeps the circle radius", storedCircle.Radius == 0.4f, storedCircle.Radius.ToString("F4"));

    var sourceCapsule = new B2Capsule { Center1 = new float2(0, 0), Center2 = new float2(0, 1), Radius = 0.25f };
    var clonedCapsule = cloneBody.CreateCapsuleShape(B2ShapeDef.Default, sourceCapsule);
    sourceCapsule.Center1 = new float2(7, 7);
    sourceCapsule.Radius = 3f;
    var storedCapsule = clonedCapsule.GetCapsule();
    Check("shape clone keeps the capsule center", storedCapsule.Center1.Equals(new float2(0, 0)), storedCapsule.Center1.ToString());
    Check("shape clone keeps the capsule radius", storedCapsule.Radius == 0.25f, storedCapsule.Radius.ToString("F4"));

    var sourceSegment = new B2Segment { Point1 = new float2(-1, 0), Point2 = new float2(1, 0) };
    var clonedSegment = cloneBody.CreateSegmentShape(B2ShapeDef.Default, sourceSegment);
    sourceSegment.Point1 = new float2(7, 7);
    var storedSegment = clonedSegment.GetSegment();
    Check("shape clone keeps the segment endpoint", storedSegment.Point1.Equals(new float2(-1, 0)), storedSegment.Point1.ToString());

    cloneBody.Dispose();
    cloneWorld.Dispose();

    // A new shape enables no contact until the world steps, and contact events need the
    // shape flag.
    var contactWorld = Box2D.CreateWorld(B2WorldDef.Default);
    var contactDef = B2ShapeDef.Default;
    Check("EnableContactEvents is off by default", !(bool)contactDef.EnableContactEvents, contactDef.EnableContactEvents.ToString());
    var contactGround = contactWorld.CreateBody(new B2BodyDef { Position = new float2(0, -0.5f) });
    contactGround.CreatePolygonShape(B2ShapeDef.Default, Box2D.MakeBox(10, 0.5f));
    var contactBox = contactWorld.CreateBody(new B2BodyDef { Type = B2BodyType.Dynamic, Position = new float2(0, 0.4f) });
    contactBox.CreatePolygonShape(contactDef, Box2D.MakeBox(0.5f, 0.5f));

    var contactBuffer2 = new B2ContactData[8];
    var preStepContacts = contactBox.GetContactData(in contactBuffer2[0], contactBuffer2.Length);
    Check("a shape factory creates no contact before the next step", preStepContacts == 0, preStepContacts.ToString());

    contactWorld.Step(1.0f / 60.0f, 4);
    var touchingContacts = contactBox.GetContactData(in contactBuffer2[0], contactBuffer2.Length);
    var offEvents = contactWorld.GetContactEvents();
    Check("the overlapping pair touches after one step", touchingContacts > 0, touchingContacts.ToString());
    Check("contact events stay empty with default shape flags", offEvents.BeginCount == 0, offEvents.BeginCount.ToString());

    contactBox.Dispose();
    contactWorld.Dispose();

    var contactEventWorld = Box2D.CreateWorld(B2WorldDef.Default);
    var eventGround = contactEventWorld.CreateBody(new B2BodyDef { Position = new float2(0, -0.5f) });
    eventGround.CreatePolygonShape(B2ShapeDef.Default, Box2D.MakeBox(10, 0.5f));
    var eventBoxDef = B2ShapeDef.Default;
    eventBoxDef.EnableContactEvents = true;
    var eventBox = contactEventWorld.CreateBody(new B2BodyDef { Type = B2BodyType.Dynamic, Position = new float2(0, 0.4f) });
    var eventBoxShape = eventBox.CreatePolygonShape(eventBoxDef, Box2D.MakeBox(0.5f, 0.5f));

    contactEventWorld.Step(1.0f / 60.0f, 4);
    var onEvents = contactEventWorld.GetContactEvents();
    Check("EnableContactEvents produces a begin event", onEvents.BeginCount == 1, onEvents.BeginCount.ToString());
    var beginNamesBox = onEvents.BeginCount == 1
        && (onEvents.BeginEvents[0].ShapeIdA.Equals(eventBoxShape) || onEvents.BeginEvents[0].ShapeIdB.Equals(eventBoxShape));
    Check("the contact begin event names the box shape", beginNamesBox, onEvents.BeginCount.ToString());

    eventBox.Dispose();
    contactEventWorld.Dispose();

    // Sensor events need the flag on both the sensor shape and the visitor shape.
    var neitherFlag = RunSensorStep(false, false);
    Check("sensor events stay empty when neither shape enables them", neitherFlag.BeginCount == 0, neitherFlag.BeginCount.ToString());
    var sensorOnlyFlag = RunSensorStep(true, false);
    Check("sensor events stay empty when only the sensor enables them", sensorOnlyFlag.BeginCount == 0, sensorOnlyFlag.BeginCount.ToString());
    var visitorOnlyFlag = RunSensorStep(false, true);
    Check("sensor events stay empty when only the visitor enables them", visitorOnlyFlag.BeginCount == 0, visitorOnlyFlag.BeginCount.ToString());
    var bothFlags = RunSensorStep(true, true);
    Check("sensor events appear when both shapes enable them", bothFlags.BeginCount == 1, bothFlags.BeginCount.ToString());
    Check("the sensor event names the sensor and visitor shapes", bothFlags.NamesShapes, bothFlags.NamesShapes.ToString());

    // B2DebugDraw carries raw function pointers. Override the polygon and string slots and
    // draw a frame of shape bounds to prove the callbacks arrive.
    var drawWorld = Box2D.CreateWorld(B2WorldDef.Default);
    var drawGround = drawWorld.CreateBody(new B2BodyDef { Position = new float2(0, -0.5f) });
    drawGround.CreatePolygonShape(B2ShapeDef.Default, Box2D.MakeBox(10, 0.5f));
    var drawBox = drawWorld.CreateBody(new B2BodyDef { Type = B2BodyType.Dynamic, Position = new float2(0, 5) });
    drawBox.CreatePolygonShape(B2ShapeDef.Default, Box2D.MakeBox(0.5f, 0.5f));

    var defaultDraw = B2DebugDraw.Default;
    Check("B2DebugDraw.Default installs native callbacks", defaultDraw.DrawPolygonFcn != 0 && defaultDraw.DrawStringFcn != 0, $"{defaultDraw.DrawPolygonFcn} / {defaultDraw.DrawStringFcn}");

    var draw = B2DebugDraw.Default;
    draw.DrawPolygonFcn = (nint)(delegate* unmanaged[Cdecl]<float2*, int, uint, nint, void>)&DrawProbe.Polygon;
    draw.DrawStringFcn = (nint)(delegate* unmanaged[Cdecl]<float2, byte*, uint, nint, void>)&DrawProbe.String;

    DrawProbe.Reset();
    drawWorld.Draw(draw);
    Check("debug draw flags gate the callbacks", DrawProbe.PolygonCalls == 0 && DrawProbe.StringCalls == 0, $"{DrawProbe.PolygonCalls} / {DrawProbe.StringCalls}");

    draw.DrawBounds = true;
    DrawProbe.Reset();
    drawWorld.Draw(draw);
    Check("debug draw invokes the polygon callback", DrawProbe.PolygonCalls == 2, DrawProbe.PolygonCalls.ToString());
    Check("debug draw invokes the string callback", DrawProbe.StringCalls == 2, DrawProbe.StringCalls.ToString());
    Check("debug draw polygon callbacks receive four vertices", DrawProbe.BadVertexCount == 0 && DrawProbe.LastVertexCount == 4, $"{DrawProbe.LastVertexCount}, bad {DrawProbe.BadVertexCount}");

    drawBox.Dispose();
    drawWorld.Dispose();

    // The native library holds at most 128 worlds in one process and returns a null id once
    // the table is full. A freed slot becomes available again.
    var manyWorlds = new B2World[128];
    for (var i = 0; i < manyWorlds.Length; i++)
        manyWorlds[i] = Box2D.CreateWorld(B2WorldDef.Default);

    var validWorlds = 0;
    for (var i = 0; i < manyWorlds.Length; i++)
        if ((bool)manyWorlds[i].IsValid())
            validWorlds++;
    Check("128 concurrent worlds are valid", validWorlds == 128, validWorlds.ToString());

    var overflowWorld = Box2D.CreateWorld(B2WorldDef.Default);
    bool overflowValid = overflowWorld.IsValid();
    Check("the 129th world is rejected", overflowValid == false && overflowWorld.IsNull(), $"valid {overflowValid}, null {overflowWorld.IsNull()}");

    for (var i = 0; i < manyWorlds.Length; i++)
        manyWorlds[i].Dispose();
    var reusedWorld = Box2D.CreateWorld(B2WorldDef.Default);
    bool reusedValid = reusedWorld.IsValid();
    Check("a disposed world slot is reused", reusedValid, $"valid {reusedValid}");
    reusedWorld.Dispose();

    Console.WriteLine(Environment.ExitCode == 0 ? "ALL CHECKS PASSED" : "CHECKS FAILED");
}

// Unmanaged Cdecl draw callbacks for the debug draw probe. The counters are static because
// the native library receives only a function pointer and the caller's context pointer.
static unsafe class DrawProbe
{
    public static int PolygonCalls;
    public static int StringCalls;
    public static int LastVertexCount;
    public static int BadVertexCount;

    public static void Reset()
    {
        PolygonCalls = 0;
        StringCalls = 0;
        LastVertexCount = 0;
        BadVertexCount = 0;
    }

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
    public static void Polygon(float2* vertices, int vertexCount, uint color, nint context)
    {
        _ = vertices;
        _ = color;
        _ = context;
        PolygonCalls++;
        LastVertexCount = vertexCount;
        if (vertexCount != 4)
            BadVertexCount++;
    }

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
    public static void String(float2 position, byte* text, uint color, nint context)
    {
        _ = position;
        _ = text;
        _ = color;
        _ = context;
        StringCalls++;
    }
}
