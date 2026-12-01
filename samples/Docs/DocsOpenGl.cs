/*
 * DocsOpenGl
 *
 * Creates a hidden GLFW window with an OpenGL 4.1 core context, loads the GLAD
 * entry points through the GLFW proc-address callback, reads the GL version
 * string, clears the back buffer, reads the pixel back, and compiles and links
 * a minimal shader program through the hand-written helpers.
 */

#:property AllowUnsafeBlocks=true
#:package Ahwoo.Brutal.OpenGl@2026.10.2
#:package Ahwoo.Brutal.Glfw@2026.10.5
#:package Ahwoo.Brutal.Numerics@2026.10.2

using System.Runtime.InteropServices;
using Brutal.GlfwApi;
using Brutal.Numerics;
using Brutal.OpenGlApi;

if (!Glfw.Init())
{
    Console.WriteLine("BLOCKED: Glfw.Init() returned false. No display or platform backend is available.");
    return 2;
}

try
{
    Glfw.WindowHint(GlfwWindowHint.Visible, Glfw.Constants.GLFW_FALSE);
    Glfw.WindowHint(GlfwWindowHint.ContextVersionMajor, 4);
    Glfw.WindowHint(GlfwWindowHint.ContextVersionMinor, 1);
    Glfw.WindowHint(GlfwWindowHint.OpenGlProfile, Glfw.Constants.GLFW_OPENGL_CORE_PROFILE);
    Glfw.WindowHint(GlfwWindowHint.OpenGlForwardCompat, Glfw.Constants.GLFW_TRUE);

    using var window = Glfw.CreateWindow(new GlfwWindow.CreateInfo
    {
        Title = "DocsOpenGl",
        Size = new int2(64, 64),
    });
    window.MakeContextCurrent();

    // GLFW resolves the GL entry points; GLAD stores them in OpenGl.Native.
    bool gladLoaded;
    unsafe
    {
        gladLoaded = Glad.Initialize(Resolve);
    }

    if (!gladLoaded)
    {
        Console.WriteLine("BLOCKED: Glad.Initialize returned false.");
        return 3;
    }

    var version = GetString(OpenGl.GL_VERSION);
    var renderer = GetString(OpenGl.GL_RENDERER);
    var vendor = GetString(OpenGl.GL_VENDOR);

    Console.WriteLine($"GL_VERSION: {version}");
    Console.WriteLine($"GL_VENDOR: {vendor}");
    Console.WriteLine($"GL_RENDERER: {renderer}");

    if (string.IsNullOrEmpty(version) || version[0] < '0' || version[0] > '9')
        throw new InvalidOperationException($"Unexpected GL_VERSION: '{version}'.");

    var majorText = version.Split('.')[0];
    if (!int.TryParse(majorText, out var major) || major < 4)
        throw new InvalidOperationException($"Context is older than 4.x: '{version}'.");

    Console.WriteLine($"Parsed major version: {major}");

    // Clear-color path: set a known color, clear, and read the pixel back.
    OpenGl.ClearColor(new float4(0.25f, 0.5f, 0.75f, 1.0f));
    OpenGl.Clear(GlClearBit.Color);

    unsafe
    {
        var pixel = stackalloc byte[4];
        OpenGl.ReadPixels(0, 0, 1, 1, OpenGl.GL_RGBA, OpenGl.GL_UNSIGNED_BYTE, pixel);
        Console.WriteLine($"Cleared pixel: R={pixel[0]} G={pixel[1]} B={pixel[2]} A={pixel[3]}");

        if (pixel[0] != 64 && pixel[0] != 63)
            throw new InvalidOperationException($"Red channel {pixel[0]} is not the cleared 0.25 value.");
        if (pixel[1] != 128 && pixel[1] != 127)
            throw new InvalidOperationException($"Green channel {pixel[1]} is not the cleared 0.5 value.");
        if (pixel[2] != 191 && pixel[2] != 192)
            throw new InvalidOperationException($"Blue channel {pixel[2]} is not the cleared 0.75 value.");
        if (pixel[3] != 255)
            throw new InvalidOperationException($"Alpha channel {pixel[3]} is not 255.");
    }

    var error = OpenGl.GetError();
    Console.WriteLine($"glGetError after clear: {error.Id}");
    if (error.Id != OpenGl.GL_NO_ERROR)
        throw new InvalidOperationException($"GL error 0x{error.Id:X} after clear.");

    // Shader and program helpers: compile, attach, link, use.
    using var vertex = OpenGl.CreateShader(GlShaderType.Vertex)
        .SetSource(
            """
            #version 410 core
            void main()
            {
                vec2 positions[3] = vec2[3](
                    vec2(-1.0, -1.0),
                    vec2(3.0, -1.0),
                    vec2(-1.0, 3.0)
                );
                gl_Position = vec4(positions[gl_VertexID], 0.0, 1.0);
            }
            """u8
        )
        .Compile();

    using var fragment = OpenGl.CreateShader(GlShaderType.Fragment)
        .SetSource(
            """
            #version 410 core
            out vec4 color;
            void main()
            {
                color = vec4(1.0, 0.0, 0.0, 1.0);
            }
            """u8
        )
        .Compile();

    Console.WriteLine($"Vertex shader type: {vertex.GetShaderType()} (expected {OpenGl.GL_VERTEX_SHADER})");
    Console.WriteLine($"Shader deleted: {vertex.IsDeleted()}");

    using var program = OpenGl.CreateProgram().Attach(vertex).Attach(fragment).Link().Use();

    // Core profile requires a bound vertex array even when the shader reads no attributes.
    var vao = OpenGl.GenVertexArray().Bind();
    OpenGl.Viewport(0, 0, 64, 64);
    OpenGl.Draw(GlTopology.Triangles, vertexCount: 3, instanceCount: 1, vertexOffset: 0, firstInstance: 0);

    unsafe
    {
        var pixel = stackalloc byte[4];
        OpenGl.ReadPixels(32, 32, 1, 1, OpenGl.GL_RGBA, OpenGl.GL_UNSIGNED_BYTE, pixel);
        Console.WriteLine($"Triangle pixel: R={pixel[0]} G={pixel[1]} B={pixel[2]} A={pixel[3]}");
        if (pixel[0] != 255 || pixel[1] != 0 || pixel[2] != 0)
            throw new InvalidOperationException("Program did not write the expected red fragment.");
    }

    var drawError = OpenGl.GetError();
    Console.WriteLine($"glGetError after draw: {drawError.Id}");
    if (drawError.Id != OpenGl.GL_NO_ERROR)
        throw new InvalidOperationException($"GL error 0x{drawError.Id:X} after draw.");

    OpenGl.DeleteVertexArrays([vao]);
    Console.WriteLine("DocsOpenGl passed.");
    return 0;
}
finally
{
    Glfw.Terminate();
}

static unsafe nint Resolve(byte* name) => Glfw.PInvoke.GetProcAddress(name);

static unsafe string GetString(uint name)
{
    var pointer = OpenGl.GetString(name);
    return pointer is null ? string.Empty : Marshal.PtrToStringUTF8((nint)pointer) ?? string.Empty;
}
