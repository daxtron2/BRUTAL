/*
 * DocsSdl
 *
 * Initializes the SDL3 video subsystem, reads the video drivers and displays,
 * creates a hidden window and a renderer, clears the target and fills one
 * rectangle, pushes and polls a user event through an event watch, then
 * disposes the renderer and window and quits SDL.
 *
 * Also compares WasInit(0) with the union of every per-subsystem query and
 * destroys a second window to check that its handle is invalid immediately.
 *
 * Two more probes: a failing native call runs on a joined worker so the SDL
 * error text can be compared across threads, and the event watch is added on
 * one joined worker and removed on another while the main thread pumps.
 *
 * Prints SKIPPED and exits 0 when the native library, a video driver, a display,
 * or a window/renderer is unavailable. Those branches can be forced
 * deterministically: remove SDL3.dll from the run output for the native branch,
 * or set SDL_VIDEODRIVER / SDL_RENDER_DRIVER to an unavailable name for the
 * init and renderer branches.
 */

#:property AllowUnsafeBlocks=true
#:package Ahwoo.Brutal.Sdl@2026.10.3

using Brutal.SdlApi;

static void Check(string name, bool condition)
{
    Console.WriteLine($"{(condition ? "PASS" : "FAIL")} {name}");
    if (!condition)
        Environment.ExitCode = 1;
}

static bool IsWindowListed(uint id)
{
    foreach (var listed in Sdl.Video.GetWindows())
    {
        if (listed.GetID() == id)
            return true;
    }
    return false;
}

// --- Native load and video init -------------------------------------------

try
{
    Sdl.Init.Initialize(SdlInitFlags.Video);
}
catch (DllNotFoundException ex)
{
    Console.WriteLine($"SKIPPED: the SDL3 native library is not loadable: {ex.Message}");
    return;
}
catch (SdlException ex)
{
    Console.WriteLine($"SKIPPED: SDL video subsystem init failed: {ex.Message}");
    return;
}

SdlWindow window = default;
try
{
    Check("WasInit(Video) reports Video", Sdl.Init.WasInit(SdlInitFlags.Video) == SdlInitFlags.Video);

    var allInitialized = Sdl.Init.WasInit((SdlInitFlags)0);
    var perFlagUnion = (SdlInitFlags)0;
    foreach (var flag in Enum.GetValues<SdlInitFlags>())
    {
        if (Sdl.Init.WasInit(flag) == flag)
            perFlagUnion |= flag;
    }
    Console.WriteLine($"Initialized subsystems: {allInitialized}");
    Check("WasInit(0) includes Video", (allInitialized & SdlInitFlags.Video) == SdlInitFlags.Video);
    Check("WasInit(0) equals the union of the per-subsystem queries", allInitialized == perFlagUnion);

    var driverCount = Sdl.Video.GetNumVideoDrivers();
    var currentDriver = Sdl.Video.GetCurrentVideoDriver();
    Console.WriteLine($"Video drivers: {driverCount}");
    Console.WriteLine($"Current video driver: {currentDriver ?? "<null>"}");
    for (var i = 0; i < driverCount; i++)
        Console.WriteLine($"  driver[{i}]: {Sdl.Video.GetVideoDriver(i) ?? "<null>"}");
    Check("at least one video driver is built in", driverCount > 0);
    Check("the current video driver is named", !string.IsNullOrEmpty(currentDriver));

    uint[] displays;
    try
    {
        displays = Sdl.Video.GetDisplays();
    }
    catch (SdlException ex)
    {
        Console.WriteLine($"SKIPPED: no video display is available: {ex.Message}");
        return;
    }

    Console.WriteLine($"Displays: {displays.Length}");
    foreach (var display in displays)
    {
        var name = Sdl.Video.GetDisplayName(display);
        var orientation = Sdl.Video.GetNaturalDisplayOrientation(display);
        Console.WriteLine($"  display {display}: {name ?? "<null>"} orientation={orientation}");
        Check($"display {display} has a name", !string.IsNullOrEmpty(name));
    }

    if (displays.Length == 0)
    {
        Console.WriteLine("SKIPPED: no video display is available");
        return;
    }

    // --- Window -----------------------------------------------------------

    window = Sdl.Video.CreateWindow("DocsSdl", 320, 240, SdlWindowFlags.Hidden);
    Check("CreateWindow returned a non-null handle", !window.IsNull());

    var title = Sdl.Video.GetWindowTitle(window);
    Console.WriteLine($"Window title: {title ?? "<null>"}");
    Check("GetWindowTitle round-trips the UTF-8 title", title == "DocsSdl");

    Check("GetWindowSize succeeds", window.GetSize(out var windowWidth, out var windowHeight));
    Console.WriteLine($"Window size: {windowWidth}x{windowHeight}");
    Check("window size is 320x240", windowWidth == 320 && windowHeight == 240);
    Console.WriteLine($"Window ID: {window.GetID()}");
    Console.WriteLine($"Window flags: {window.GetFlags()}");

    // A second window isolates Destroy from the renderer target. SDL documents
    // the handle as invalid immediately; the visible window may leave the
    // screen only when the event loop is pumped again.
    var probeWindow = Sdl.Video.CreateWindow("DocsSdl probe", 64, 64, SdlWindowFlags.Hidden);
    var probeId = probeWindow.GetID();
    Check("GetWindowFromID resolves the probe before Destroy", !Sdl.Video.GetWindowFromID(probeId).IsNull());
    Check("GetWindows lists the probe before Destroy", IsWindowListed(probeId));

    probeWindow.Destroy();
    Check("Destroy invalidates the window handle immediately", Sdl.Video.GetWindowFromID(probeId).IsNull());
    var listedImmediately = IsWindowListed(probeId);
    var windowsAfterDestroy = Sdl.Video.GetWindows().Length;
    Sdl.Events.PumpEvents();
    var windowsAfterPump = Sdl.Video.GetWindows().Length;
    Console.WriteLine($"Probe listed after Destroy: {listedImmediately}; window count after Destroy/PumpEvents: {windowsAfterDestroy}/{windowsAfterPump}");
    Check("the destroyed window is absent from GetWindows after PumpEvents", !IsWindowListed(probeId));
    Check("PumpEvents did not change the window count", windowsAfterPump == windowsAfterDestroy);

    // --- Error state is per-thread ---------------------------------------

    // SDL keeps its error text in thread-local storage, so SdlException.FromError
    // is only meaningful on the thread that made the failing call. A worker and
    // the main thread each fail a different call and then compare their text.
    Sdl.PInvoke.ClearError();

    var workerError = "";
    var workerErrorAfterMainCall = "";
    var workerExceptionMessage = "";
    using var workerFailed = new ManualResetEventSlim();
    using var mainFailed = new ManualResetEventSlim();

    var errorThread = new Thread(() =>
    {
        Sdl.PInvoke.ClearError();
        unsafe
        {
            var width = 0;
            var height = 0;
            // A default handle is not a live window, so the native call fails.
            Sdl.PInvoke.GetWindowSize(default, &width, &height);
        }
        workerError = Sdl.PInvoke.GetError() ?? "";
        workerExceptionMessage = SdlException.FromError("probe").Message;

        workerFailed.Set();
        mainFailed.Wait();
        workerErrorAfterMainCall = Sdl.PInvoke.GetError() ?? "";
    });
    errorThread.Start();
    workerFailed.Wait();

    var mainErrorBefore = Sdl.PInvoke.GetError() ?? "";

    unsafe
    {
        var width = 0;
        var height = 0;
        Check("GetWindowSize on a default handle fails on the main thread", Sdl.PInvoke.GetWindowSize(default, &width, &height) == 0);
    }

    Sdl.PInvoke.ClearError();
    var mainDisplayName = Sdl.PInvoke.GetDisplayName(uint.MaxValue);
    Check("GetDisplayName on an unknown display returns null", mainDisplayName is null);
    var mainError = Sdl.PInvoke.GetError() ?? "";
    var mainExceptionMessage = SdlException.FromError("probe").Message;

    mainFailed.Set();
    errorThread.Join();
    Check("the error-state worker thread joined", !errorThread.IsAlive);

    Console.WriteLine($"Main-thread SDL error: '{mainError}'");
    Console.WriteLine($"Worker-thread SDL error: '{workerError}'");
    Check("a failing SDL call sets error text on the worker thread", workerError.Length > 0);
    Check("a failing SDL call sets error text on the main thread", mainError.Length > 0);
    Check("the worker thread's error text is not visible on the main thread", mainErrorBefore.Length == 0);
    Check("each thread keeps its own error text", mainError != workerError);
    Check("SdlException.FromError copies the worker thread's error text", workerExceptionMessage == $"probe: {workerError}");
    Check("SdlException.FromError copies the main thread's error text", mainExceptionMessage == $"probe: {mainError}");
    Check(
        "a failing call on the main thread left the worker thread's error text unchanged",
        workerErrorAfterMainCall == workerError && workerError.Length > 0
    );

    // --- Renderer and draw ------------------------------------------------

    SdlRenderer renderer = default;
    try
    {
        renderer = Sdl.Render.CreateRenderer(window, null!);
    }
    catch (SdlException ex)
    {
        Console.WriteLine($"SKIPPED: no SDL renderer is available for this window: {ex.Message}");
        return;
    }

    try
    {
        Check("CreateRenderer returned a non-null handle", !renderer.IsNull());
        Console.WriteLine($"Renderer: {Sdl.Render.GetRendererName(renderer) ?? "<null>"}");
        Check("GetRenderOutputSize succeeds", renderer.GetRenderOutputSize(out var outWidth, out var outHeight));
        Console.WriteLine($"Render output size: {outWidth}x{outHeight}");

        Check("SetRenderDrawColor succeeds", renderer.SetRenderDrawColor(32, 64, 128, 255));
        Check("RenderClear succeeds", renderer.RenderClear());
        unsafe
        {
            var rect = new SdlFRect { x = 16, y = 16, w = 64, h = 64 };
            Check("RenderFillRect succeeds", renderer.RenderFillRect(&rect));
        }
        Check("RenderPresent succeeds", renderer.RenderPresent());

        // --- Event pump and event watch ----------------------------------

        var watched = 0;
        SdlEventWatch watch = (ref SdlEvent watchedEvent) =>
        {
            if (watchedEvent.type == SdlEventType.User)
                Interlocked.Increment(ref watched);
            return true;
        };

        // SDL permits adding and removing an event watch from any thread, while
        // the callback itself runs on the thread that pumps. Add on a joined
        // worker, then remove on a second joined worker.
        var mainThreadId = Environment.CurrentManagedThreadId;
        var addThreadId = 0;
        var addThread = new Thread(() =>
        {
            addThreadId = Environment.CurrentManagedThreadId;
            Sdl.Events.AddEventWatch(watch);
        });
        addThread.Start();
        addThread.Join();
        Check("AddEventWatch on a worker thread joined", !addThread.IsAlive);
        Check("the event watch was added on a different thread", addThreadId != mainThreadId);
        Console.WriteLine($"Event watch added on managed thread {addThreadId}; pumping on {mainThreadId}");

        unsafe
        {
            var userEvent = new SdlEvent();
            userEvent.type = SdlEventType.User;
            userEvent.user.code = 42;
            Check("PushEvent succeeds", Sdl.Events.PushEvent(&userEvent));
        }

        Sdl.Events.PumpEvents();

        var sawUserEvent = false;
        while (Sdl.Events.PollEvent(out var polledEvent))
        {
            Console.WriteLine($"  polled event type={polledEvent.type}");
            if (polledEvent.type == SdlEventType.User && polledEvent.user.code == 42)
                sawUserEvent = true;
        }
        Check("PollEvent returned the pushed user event", sawUserEvent);
        Check("the event watch added by another thread observed the user event", watched > 0);

        var watchedBeforeRemoval = Volatile.Read(ref watched);
        var removeThreadId = 0;
        var removeThread = new Thread(() =>
        {
            removeThreadId = Environment.CurrentManagedThreadId;
            Sdl.Events.RemoveEventWatch(watch);
        });
        removeThread.Start();
        removeThread.Join();
        Check("RemoveEventWatch on a worker thread joined", !removeThread.IsAlive);
        Check("the event watch was removed on a different thread", removeThreadId != mainThreadId);
        Console.WriteLine("RemoveEventWatch completed");

        unsafe
        {
            var secondEvent = new SdlEvent();
            secondEvent.type = SdlEventType.User;
            secondEvent.user.code = 43;
            Check("PushEvent succeeds after the watch was removed", Sdl.Events.PushEvent(&secondEvent));
        }

        Sdl.Events.PumpEvents();

        var sawSecondEvent = false;
        while (Sdl.Events.PollEvent(out var polledEvent))
        {
            Console.WriteLine($"  polled event type={polledEvent.type}");
            if (polledEvent.type == SdlEventType.User && polledEvent.user.code == 43)
                sawSecondEvent = true;
        }
        Check("PollEvent returned the second user event after the watch was removed", sawSecondEvent);
        Check(
            "the removed event watch observed no further events",
            Volatile.Read(ref watched) == watchedBeforeRemoval
        );
    }
    finally
    {
        renderer.Dispose();
        Console.WriteLine("Renderer.Dispose completed");
    }

    // A handle is a copyable value type, so Dispose cannot clear the caller's
    // copy. A default handle owns nothing and Dispose on it is a safe no-op.
    default(SdlRenderer).Dispose();
    Check("Dispose on a default handle is a no-op", default(SdlRenderer).IsNull());
}
catch (SdlException ex)
{
    Console.WriteLine($"FAIL: an SDL call failed: {ex.Message}");
    Environment.ExitCode = 1;
}
finally
{
    if (!window.IsNull())
    {
        window.Dispose();
        Console.WriteLine("Window.Dispose completed");
    }

    Sdl.Init.Quit();
    Console.WriteLine("Sdl.Init.Quit completed");
}

Check("WasInit(Video) is empty after Quit", Sdl.Init.WasInit(SdlInitFlags.Video) == 0);
Check("WasInit(0) is empty after Quit", Sdl.Init.WasInit((SdlInitFlags)0) == 0);

Console.WriteLine(Environment.ExitCode == 0 ? "ALL CHECKS PASSED" : "CHECKS FAILED");
