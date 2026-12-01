/*
 * DocsRenderDocImGui
 *
 * Exercises Brutal.RenderDoc.ImGui without requiring RenderDoc to be installed.
 * Checks the exported type surface of the pinned package, the singleton and
 * construction behavior, the per-instance Visible flag, and the drawing of
 * frames of the window in a headless ImGui context.
 *
 * OnImGui is only ever called between NewFrame and Render. Calling it without a
 * frame crashes the process inside the native imgui library.
 *
 * When the imgui native library is missing, the sample prints SKIPPED and
 * exits 0 after the construction checks. When the RenderDoc API cannot be
 * loaded, the sample still draws the "(not loaded)" and "(loading failed)"
 * branches and skips only the checks that need a loaded API.
 */

#:property AllowUnsafeBlocks=true
#:package Ahwoo.BRUTAL.RenderDoc.ImGui@2026.10.3

using System.Reflection;
using Brutal.ImGuiApi;
using Brutal.Numerics;
using Brutal.RenderDocApi;

Console.WriteLine("== construction ==");

var type = typeof(RenderDocWindow);
Console.WriteLine($"type={type.FullName} assembly={type.Assembly.GetName().Name}");
Check(type.IsPublic, "RenderDocWindow is public");
Check(!type.IsSealed && !type.IsAbstract, "RenderDocWindow is an unsealed, non-abstract class");
Check(type.BaseType == typeof(object), "RenderDocWindow derives from object");
Check(type.Namespace == "Brutal.RenderDocApi", "RenderDocWindow is in namespace Brutal.RenderDocApi");
Check(type.Assembly.GetName().Name == "Brutal.RenderDoc.ImGui", "RenderDocWindow lives in Brutal.RenderDoc.ImGui");

var exported = type.Assembly.GetExportedTypes();
Console.WriteLine($"exported types: {string.Join(", ", exported.Select(t => t.FullName))}");
Check(exported.Length == 1 && exported[0] == type, "the package exports exactly one public type");
Check(!exported.Any(t => t.IsEnum), "the package exports no public enum");

var singletonField = type.GetField(nameof(RenderDocWindow.Instance));
Check(singletonField is not null && singletonField.IsStatic && singletonField.IsInitOnly, "Instance is a static readonly field");
Check(singletonField!.FieldType == type, "Instance is typed RenderDocWindow");

var visibleField = type.GetField(nameof(RenderDocWindow.Visible));
Check(visibleField is not null && !visibleField.IsStatic && visibleField.FieldType == typeof(bool), "Visible is an instance bool field");

var publicMethods = type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly);
Console.WriteLine($"public methods: {string.Join(", ", publicMethods.Select(m => m.Name))}");
Check(publicMethods.Length == 1 && publicMethods[0].Name == "OnImGui", "OnImGui is the only declared public method");
Check(publicMethods[0].ReturnType == typeof(void) && publicMethods[0].GetParameters().Length == 0, "OnImGui takes no arguments and returns void");
Check(type.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static).Length == 0, "the type declares no public property");
Check(type.GetEvents(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static).Length == 0, "the type declares no public event");
Check(type.GetNestedTypes(BindingFlags.Public).Length == 0, "the type declares no public nested type");

var publicConstructors = type.GetConstructors();
Console.WriteLine($"public constructors: {publicConstructors.Length}");
Check(publicConstructors.Length == 1 && publicConstructors[0].GetParameters().Length == 0, "the type has one public parameterless constructor");

var singleton = RenderDocWindow.Instance!;
Check(RenderDocWindow.Instance is not null, "Instance is not null");
Check(ReferenceEquals(singleton, RenderDocWindow.Instance), "Instance returns the same reference every time");
Check(!singleton.Visible, "Instance starts hidden");

var first = new RenderDocWindow();
var second = new RenderDocWindow();
Check(!ReferenceEquals(first, RenderDocWindow.Instance), "a new instance is not the singleton");
Check(!ReferenceEquals(first, second), "each new instance is a distinct object");
Check(!first.Visible && !second.Visible, "new instances start hidden");
first.Visible = true;
Check(first.Visible && !second.Visible && !singleton.Visible, "Visible is per instance");
first.Visible = false;

Check(!RenderDoc.ApiLoaded, "constructing the window does not attempt a RenderDoc load");
Check(!RenderDoc.IsAvailable, "constructing the window does not make RenderDoc available");
Check(RenderDoc.State == RenderDoc.ControllerState.NotLoaded, "constructing the window leaves State NotLoaded");

Console.WriteLine("== native prerequisites ==");

ImGuiContextPtr context;
try
{
    context = ImGui.CreateContext();
}
catch (DllNotFoundException ex)
{
    Console.WriteLine($"SKIPPED: the imgui native library is not loadable: {ex.Message}");
    return;
}
catch (EntryPointNotFoundException ex)
{
    Console.WriteLine($"SKIPPED: the imgui native library is missing an entry point: {ex.Message}");
    return;
}
catch (BadImageFormatException ex)
{
    Console.WriteLine($"SKIPPED: the imgui native library has the wrong architecture: {ex.Message}");
    return;
}

if (context.IsNull())
{
    Console.WriteLine("SKIPPED: ImGui.CreateContext returned a null context");
    return;
}

Console.WriteLine($"RenderDoc.IsAvailable={RenderDoc.IsAvailable} State={RenderDoc.State}");

try
{
    var io = ImGui.GetIO();
    io.DisplaySize = new float2(320f, 240f);
    io.DeltaTime = 1f / 60f;
    io.IniFilename = null; // Do not write imgui.ini.
    // Claim a texture-capable renderer so ImGui builds the font atlas during the frame.
    io.BackendFlags |= ImGuiBackendFlags.RendererHasTextures;
    if (io.Fonts.Fonts.Count == 0)
        io.Fonts.AddFontDefault();

    var window = new RenderDocWindow();

    Console.WriteLine("== hidden frame ==");

    window.Visible = false;
    ImGui.NewFrame();
    ImString.SharedStorage.Reset();
    window.OnImGui();
    ImGui.Render();

    var hidden = ImGui.GetDrawData();
    Check(!hidden.IsNull() && hidden.Valid, "OnImGui produced valid draw data");
    var hiddenVertices = hidden.TotalVtxCount;
    Console.WriteLine($"hidden draw data: verts={hiddenVertices} idx={hidden.TotalIdxCount}");
    Check(hiddenVertices > 0, "the main menu bar draws vertices even when the window is hidden");
    Check(ImGui.Internal.FindWindowByName("RenderDoc (not loaded)###RenderDoc"u8).IsNull(), "a hidden window is not created");

    Console.WriteLine("== visible frame ==");

    // The first visible frame measures an auto-sized window with no content yet,
    // so the size settles on the second frame.
    window.Visible = true;
    ImGui.NewFrame();
    ImString.SharedStorage.Reset();
    window.OnImGui();
    ImGui.Render();
    var warmup = ImGui.GetDrawData();
    Check(!warmup.IsNull() && warmup.Valid, "the first visible frame produced valid draw data");

    ImGui.NewFrame();
    ImString.SharedStorage.Reset();
    window.OnImGui();
    ImGui.Render();

    var shown = ImGui.GetDrawData();
    Check(!shown.IsNull() && shown.Valid, "a visible window frame produced valid draw data");
    // ImDrawData points into buffers that the next frame reuses, so read the counts now.
    var shownVertices = shown.TotalVtxCount;
    Console.WriteLine($"visible draw data: verts={shownVertices} idx={shown.TotalIdxCount}");
    Check(shownVertices > hiddenVertices, "a visible window draws more vertices than a hidden one");
    Check(window.Visible, "OnImGui leaves Visible true when the close button is not used");

    if (RenderDoc.State == RenderDoc.ControllerState.NotLoaded)
    {
        var notLoadedWindow = ImGui.Internal.FindWindowByName("RenderDoc (not loaded)###RenderDoc"u8);
        Check(!notLoadedWindow.IsNull(), "the window title reports the not-loaded state");
    }
    else
    {
        Console.WriteLine($"SKIPPED: the window title depends on the loaded API version ({RenderDocVerdict()})");
    }

    Console.WriteLine("== hide again ==");

    window.Visible = false;
    ImGui.NewFrame();
    ImString.SharedStorage.Reset();
    window.OnImGui();
    ImGui.Render();

    var rehidden = ImGui.GetDrawData();
    var rehiddenVertices = rehidden.TotalVtxCount;
    Console.WriteLine($"re-hidden draw data: verts={rehiddenVertices} idx={rehidden.TotalIdxCount}");
    Check(rehiddenVertices < shownVertices, "hiding the window again removes its geometry");

    if (!RenderDoc.ApiLoaded)
    {
        Console.WriteLine("== failed-load frame ==");

        var missingPath = Path.Combine(Path.GetTempPath(), $"brutal-renderdoc-imgui-docs-{Guid.NewGuid():N}", "renderdoc.dll");
        Console.WriteLine($"missing search path: {missingPath}");
        Check(!File.Exists(missingPath), "the test search path does not exist");

        var loaded = RenderDoc.LoadApi(ApiVersions.V1_6_0, missingPath);
        Console.WriteLine($"LoadApi={loaded} ApiLoaded={RenderDoc.ApiLoaded} State={RenderDoc.State} Version={RenderDoc.Version}");
        Check(!loaded, "LoadApi fails for a missing path");
        Check(RenderDoc.State == RenderDoc.ControllerState.LoadFail, "State is LoadFail after the failed load");

        window.Visible = true;
        ImGui.NewFrame();
        ImString.SharedStorage.Reset();
        window.OnImGui();
        ImGui.Render();

        var failed = ImGui.GetDrawData();
        Check(!failed.IsNull() && failed.Valid, "the window draws in the failed-load state");
        var failedLoadWindow = ImGui.Internal.FindWindowByName("RenderDoc (loading failed)###RenderDoc"u8);
        Check(!failedLoadWindow.IsNull(), "the window title reports the failed-load state");
    }
    else
    {
        Console.WriteLine("SKIPPED: the RenderDoc API is loaded, so the failed-load frame is not exercised");
    }

}
finally
{
    ImGui.DestroyContext(context);
    Check(ImGui.GetCurrentContext().IsNull(), "DestroyContext cleared the current context");
}

Console.WriteLine("All assertions passed.");

static string RenderDocVerdict() => $"{RenderDoc.State} {RenderDoc.Version}";

static void Check(bool condition, string name)
{
    if (condition)
    {
        Console.WriteLine($"PASS {name}");
        return;
    }

    Console.WriteLine($"FAIL {name}");
    Environment.Exit(1);
}
