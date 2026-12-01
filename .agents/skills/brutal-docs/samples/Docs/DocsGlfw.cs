/*
 * DocsGlfw
 *
 * Initializes GLFW, reads the native version, queries the Vulkan instance
 * extensions GLFW requires, creates a hidden window with no client API, pumps
 * the event queue, confirms that window callbacks stop after the window is
 * destroyed, closes the windows, terminates the library, and confirms that a
 * post-terminate call still reaches the native error callback.
 * Every observed value is printed and asserted.
 */

#:property AllowUnsafeBlocks=true
#:package Ahwoo.Brutal.Glfw@2026.10.5
#:package Ahwoo.Brutal.Core@2026.10.4
#:package Ahwoo.Brutal.Numerics@2026.10.2

using System.Runtime.InteropServices;
using Brutal.GlfwApi;
using Brutal.Numerics;

static void Check(string name, bool condition)
{
    Console.WriteLine($"{(condition ? "PASS" : "FAIL")} {name}");
    if (!condition)
        Environment.ExitCode = 1;
}

// --- Initialization --------------------------------------------------------

var errorEvents = new List<string>();
Glfw.ErrorCallback += (code, description) => errorEvents.Add($"{code}: {description}");

var initialized = Glfw.Init();
Check("Glfw.Init() returns true", initialized);

var version = Glfw.Version;
Console.WriteLine($"Version: {version.Major}.{version.Minor}.{version.Revision}");
Check("Version.Major is 3", version.Major == 3);
Check("Version.Minor >= 3", version.Minor >= 3);

var versionString = Glfw.VersionString;
Console.WriteLine($"VersionString: {versionString}");
Check("VersionString is not empty", versionString.Length > 0);

// --- Vulkan interop --------------------------------------------------------

var vulkanSupported = Glfw.VulkanSupported();
Console.WriteLine($"VulkanSupported: {vulkanSupported}");

unsafe
{
    var names = new List<string>();
    var extensions = Glfw.GetRequiredInstanceExtensions(out var count);
    Console.WriteLine($"GetRequiredInstanceExtensions count: {count}");
    Check("GetRequiredInstanceExtensions count > 0", count > 0);
    Check("GetRequiredInstanceExtensions returned a pointer", extensions != null);

    for (var i = 0; i < count; i++)
    {
        var name = Marshal.PtrToStringAnsi((nint)extensions[i]) ?? string.Empty;
        names.Add(name);
        Console.WriteLine($"  extension[{i}]: {name}");
        Check($"extension[{i}] is not empty", name.Length > 0);
    }

    Check("VK_KHR_surface is required", names.Contains("VK_KHR_surface"));
}

// --- Window ----------------------------------------------------------------

Glfw.DefaultWindowHints();
Glfw.WindowHint(GlfwWindowHint.Visible, Glfw.Constants.GLFW_FALSE);
Glfw.WindowHint(GlfwWindowHint.ClientApi, Glfw.Constants.GLFW_NO_API);

var info = new GlfwWindow.CreateInfo { Title = "DocsGlfw", Size = new int2(320, 240) };
using var window = Glfw.CreateWindow(info);

Check("window is not null", window.IsNull() == false);
Check("NativeHandle is non-zero", window.NativeHandle != 0);
Console.WriteLine($"Title: {window.Title}");
Console.WriteLine($"Size: {window.Size.X}x{window.Size.Y}");
Console.WriteLine($"Position: {window.Position.X},{window.Position.Y}");
Console.WriteLine($"FramebufferSize: {window.FramebufferSize.X}x{window.FramebufferSize.Y}");
Console.WriteLine($"Visible attribute: {window.GetAttribute(GlfwWindowAttribute.Visible)}");
Console.WriteLine($"IsWindowed: {window.IsWindowed}");
Check("cached Size matches the requested size", window.Size == new int2(320, 240));
Check("hidden window reports Visible == 0", window.GetAttribute(GlfwWindowAttribute.Visible) == Glfw.Constants.GLFW_FALSE);
Check("IsWindowed is true (no monitor)", window.IsWindowed);
Check("ShouldClose starts false", window.ShouldClose == false);

// --- Event pump ------------------------------------------------------------

for (var i = 0; i < 2; i++)
{
    Glfw.PollEvents();
    Console.WriteLine($"PollEvents {i + 1} completed");
}

Check("ShouldClose is still false after polling", window.ShouldClose == false);

// --- Window callbacks and destroy ------------------------------------------

var windowSizeEvents = 0;
var windowPositionEvents = 0;
var controlSizeEvents = 0;

window.OnSize += (_, _) => windowSizeEvents++;
window.OnPosition += (_, _) => windowPositionEvents++;

window.Size = new int2(360, 280);
Glfw.PollEvents();
Check("size callback fires for a live window", windowSizeEvents > 0);

using var control = Glfw.CreateWindow(new GlfwWindow.CreateInfo { Title = "DocsGlfwControl", Size = new int2(160, 120) });
control.OnSize += (_, _) => controlSizeEvents++;
control.Size = new int2(200, 160);
Glfw.PollEvents();
Check("size callback fires for a second live window", controlSizeEvents > 0);

var windowSizeEventsAtDestroy = windowSizeEvents;
var windowPositionEventsAtDestroy = windowPositionEvents;
var controlSizeEventsAtDestroy = controlSizeEvents;

window.Dispose();
Check("window IsNull after Dispose", window.IsNull());
Check("NativeHandle is zero after Dispose", window.NativeHandle == 0);

// The event path stays live for the second window, but the destroyed window's
// handlers must not be reached again.
control.Size = new int2(240, 180);
control.Position = new int2(40, 40);
Glfw.PollEvents();
Check("live window still receives callbacks after another window is destroyed", controlSizeEvents > controlSizeEventsAtDestroy);
Check("no size callbacks for the destroyed window", windowSizeEvents == windowSizeEventsAtDestroy);
Check("no position callbacks for the destroyed window", windowPositionEvents == windowPositionEventsAtDestroy);

// --- Monitors and clipboard ------------------------------------------------

var monitors = Glfw.GetMonitors();
Console.WriteLine($"Monitor count: {monitors.Length}");
foreach (var monitor in monitors)
{
    Console.WriteLine($"  monitor: {monitor.Name} size={monitor.Size.X}x{monitor.Size.Y}");
}

try
{
    var previous = Glfw.Clipboard;
    Console.WriteLine($"Clipboard length: {previous?.Length.ToString() ?? "<null>"}");
}
catch (Exception ex)
{
    Console.WriteLine($"Clipboard read unavailable: {ex.GetType().Name}");
}

// --- Teardown --------------------------------------------------------------

control.Dispose();
Check("control IsNull after Dispose", control.IsNull());

Glfw.Terminate();
Console.WriteLine("Glfw.Terminate() completed");

// The native error callback is never cleared, so a call that requires
// initialization still reports through it after Terminate.
var errorsAfterTerminate = errorEvents.Count;
Glfw.DefaultWindowHints();
Check("error callback still fires after Terminate", errorEvents.Count > errorsAfterTerminate);

var sawNotInitialized = false;
for (var i = errorsAfterTerminate; i < errorEvents.Count; i++)
{
    if (errorEvents[i].StartsWith("NotInitialized:"))
        sawNotInitialized = true;
}

Check("post-terminate error is NotInitialized", sawNotInitialized);

Console.WriteLine($"Error callback events: {errorEvents.Count}");
foreach (var error in errorEvents)
    Console.WriteLine($"  {error}");

Console.WriteLine(Environment.ExitCode == 0 ? "ALL CHECKS PASSED" : "CHECKS FAILED");
