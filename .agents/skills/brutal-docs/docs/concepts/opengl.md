# OpenGL bindings

**Subsystem:** `opengl`
**Libraries:** `Brutal.OpenGl` (`Brutal.OpenGlApi`)
**Sample:** [`samples/Docs/DocsOpenGl.cs`](../../samples/Docs/DocsOpenGl.cs) pinned to `Ahwoo.Brutal.OpenGl@2026.10.2`

**Verification scope:** both (source and `Ahwoo.Brutal.OpenGl@2026.10.2`)
**Package differences:** Pinned `Ahwoo.Brutal.OpenGl@2026.10.2`: None found.

## Purpose

`Brutal.OpenGl` binds the desktop OpenGL API, with `GL_VERSION_*` constants through 4.6. It stores every native entry point in a `delegate* unmanaged[Cdecl]` field on the generated `OpenGl.Native` class, fills those fields from a caller-supplied proc-address loader, and exposes one managed wrapper per OpenGL function on the static `OpenGl` class. **Verified** (`Brutal.OpenGl/Loader.gen.cs`, `OpenGl.Native`, `OpenGl.LoadPointers`, `Brutal.OpenGl/OpenGl.gen.cs`, `OpenGl`).

The `Glad.Initialize(GlGetProcAddressFunc)` helper loads the GLAD library, asks GLAD to load the function pointers through the callback, then copies them into `OpenGl.Native`. A successful return means the managed wrappers are ready to call. **Verified** (`Brutal.OpenGl/Glad.cs`, `Glad.Initialize`).

The hand-written surface replaces raw integer parameters with enum types, vector and matrix types, and small handle records. Shader and program state is wrapped by `GlShader` and `GlProgram`, which throw on a failed compile or link. **Verified** (`Brutal.OpenGl/Types/GlShader.cs`, `GlShader.Compile`, `Brutal.OpenGl/Types/GlProgram.cs`, `GlProgram.Link`).

The sample in `samples/Docs/DocsOpenGl.cs` builds and runs against the pinned packages. It created a hidden GLFW OpenGL 4.1 core context on Windows, printed `GL_VERSION: 4.1.0 NVIDIA 617.42`, cleared the buffer to `R=64 G=127 B=191 A=255`, and drew a red triangle. Behavior confirmed by that run is verified against the packages, not against this checkout. The checkout has no project files. **Verified** (`dotnet build samples/Docs/DocsOpenGl.cs`, `dotnet run samples/Docs/DocsOpenGl.cs`, exit 0).

## Key types

| Type | Namespace | Role | Evidence |
| --- | --- | --- | --- |
| `Glad` | `Brutal.OpenGlApi` | Static loader. `Initialize` loads GLAD and fills `OpenGl.Native`. | **Verified** (`Brutal.OpenGl/Glad.cs`, `Glad.Initialize`) |
| `OpenGl` | `Brutal.OpenGlApi` | Static partial class holding 510 generated function wrappers, 1399 `GL_*` constants, and the hand-written helpers. | **Verified** (`Brutal.OpenGl/OpenGl.gen.cs`, `OpenGl`, `Brutal.OpenGl/Constants.gen.cs`, `OpenGl`) |
| `OpenGl.Native` | `Brutal.OpenGlApi` | Generated public static class of function-pointer fields, one per GL entry point. | **Verified** (`Brutal.OpenGl/Loader.gen.cs`, `OpenGl.Native`) |
| `GlGetProcAddressFunc` | `Brutal.OpenGlApi` | Cdecl callback `nint (byte*)` used by `Glad.Initialize`. | **Verified** (`Brutal.OpenGl/Types/GlGetProcAddressFunc.cs`, `GlGetProcAddressFunc`) |
| `GlEnum` | `Brutal.OpenGlApi` | Wrapper over `uint` for untyped GL enum parameters, with implicit conversions both ways. | **Verified** (`Brutal.OpenGl/Types/GlEnum.cs`, `GlEnum`) |
| `GlBitfield` | `Brutal.OpenGlApi` | Wrapper over `uint` for bitfield parameters, with implicit conversions both ways. | **Verified** (`Brutal.OpenGl/Types/GlBitfield.cs`, `GlBitfield`) |
| `GlBuffer`, `GlVertexArray`, `GlTexture`, `GlFramebuffer`, `GlRenderbuffer`, `GlSampler`, `GlPipeline`, `GlQuery` | `Brutal.OpenGlApi` | Handle records over `uint Id`. `GlBuffer.Bind` and `GlVertexArray.Bind` call the matching bind function. | **Verified** (`Brutal.OpenGl/Types/GlBuffer.cs`, `GlBuffer.Bind`, `Brutal.OpenGl/Types/GlVertexArray.cs`, `GlVertexArray.Bind`) |
| `GlShader` | `Brutal.OpenGlApi` | Shader handle with source, compile, info log, and delete helpers. | **Verified** (`Brutal.OpenGl/Types/GlShader.cs`, `GlShader`) |
| `GlProgram` | `Brutal.OpenGlApi` | Program handle with attach, link, use, program-uniform, and get-uniform helpers. | **Verified** (`Brutal.OpenGl/Types/GlProgram.cs`, `GlProgram`) |
| `GlAttribute` | `Brutal.OpenGlApi` | Location, component count, type, scaling, stride, and offset for one vertex attribute. | **Verified** (`Brutal.OpenGl/Types/GlAttribute.cs`, `GlAttribute`) |
| `GlSync` | `Brutal.OpenGlApi` | Wrapper over one opaque `void*` sync object. | **Verified** (`Brutal.OpenGl/Types/GlSync.cs`, `GlSync`) |

The enum types are `GlBehavior`, `GlBindTarget`, `GlBufferUsage`, `GlCapability`, `GlClearBit`, `GlDeleteStatus`, `GlFace`, `GlFrontFace`, `GlFunc`, `GlHint`, `GlIndexType`, `GlLogicOp`, `GlScaling`, `GlShaderType`, `GlStencilOp`, `GlTopology`, and `GlVertexAttribute`. Their members and values are in the [enum appendix](../api/opengl.enums.md). **Verified** (`Brutal.OpenGl/Types/`).

## Lifecycle

1. Create or obtain an OpenGL context on the calling thread. The sample uses GLFW: `Glfw.Init`, a hidden 64x64 window with a 4.1 core profile, and `window.MakeContextCurrent()`. **Verified** (`samples/Docs/DocsOpenGl.cs`).
2. Call `Glad.Initialize(loader)` with a proc-address callback. GLFW supplies one through `Glfw.PInvoke.GetProcAddress(byte*)`, wrapped in a matching `GlGetProcAddressFunc`. The call is made from an `unsafe` block because the delegate signature uses a pointer. **Verified** (`Brutal.OpenGl/Glad.cs`, `Glad.Initialize`, `samples/Docs/DocsOpenGl.cs`, `Resolve`).
3. Inside `Initialize`, `LoadGlLoader` receives the callback address. If GLAD reports success, `OpenGl.LoadPointers` resolves each name, such as `glGetString` and `glClear`, and stores the pointer in `Native`. **Verified** (`Brutal.OpenGl/Glad.cs`, `LoadGlLoader`, `OpenGl.LoadPointers`, `Brutal.OpenGl/Loader.gen.cs:2489`).
4. Call `OpenGl` wrappers with the current context. Generated wrappers forward directly to `Native` with no error check. Manual wrappers convert spans and numeric types before forwarding. **Verified** (`Brutal.OpenGl/OpenGl.gen.cs`, `GetString`, `Clear`, `Brutal.OpenGl/OpenGl.cs`, `ClearColor`, `BufferData`).
5. Build pipeline state. `OpenGl.CreateShader` returns a `GlShader`, `SetSource` uploads one string or byte span, `Compile` throws `GlShader.CompileException` on failure, and `Dispose` calls `glDeleteShader`. **Verified** (`Brutal.OpenGl/Types/GlShader.cs`, `GlShader.Compile`, `Dispose`, `samples/Docs/DocsOpenGl.cs`).
6. Link programs. `OpenGl.CreateProgram` returns a `GlProgram`, `Attach` accepts one shader or a span, `Link` throws `GlProgram.LinkException` when `GL_LINK_STATUS` is not true, and `Use` calls `glUseProgram`. **Verified** (`Brutal.OpenGl/Types/GlProgram.cs`, `GlProgram.Attach`, `Link`, `Use`, `samples/Docs/DocsOpenGl.cs`).
7. Release GL objects with the matching delete wrapper, then destroy the context and terminate the window library. The sample calls `OpenGl.DeleteVertexArrays`, disposes the program and shaders, and calls `Glfw.Terminate()`. **Verified** (`samples/Docs/DocsOpenGl.cs`).

`Glad.Initialize` does not accept a null check for the current context and does not verify individual pointers. It returns `false` only when `LoadGlLoader` returns zero. **Verified** (`Brutal.OpenGl/Glad.cs`, `Glad.Initialize`).

## Interactions

| Direction | Detail | Source |
| --- | --- | --- |
| Uses `Brutal.Numerics` | `ClearColor` takes `float4`; vertex attribute setters and getters use `float2`, `float3`, `float4`, `double4`, `int4`, `uint4`, and the `sbyte`/`short`/`byte`/`ushort` four-component vectors; uniforms use the vector and matrix families plus `Bool8` for transpose. | **Verified** (`Brutal.OpenGl/OpenGl.cs`, `ClearColor`, `VertexAttributeFloat`, `GetVertexAttributeFloat`, `Uniform`) |
| Used by `Brutal.Glfw` | GLFW returns the proc-address callback that `Glad.Initialize` consumes, and owns the context the wrappers call into. | **Verified** (`samples/Docs/DocsOpenGl.cs`, `Resolve`, `Glad.Initialize`) |

The [numerics](numerics.md) and [glfw](glfw.md) dependency pages exist.

## Constraints and gotchas

- Calling any wrapper before `Glad.Initialize` succeeds dereferences a null function pointer. The generated wrapper has no guard. **Verified** (`Brutal.OpenGl/OpenGl.gen.cs`, `GetString`, `Clear`, `Brutal.OpenGl/Loader.gen.cs`, `Native` fields default to null).
- Generated wrappers do not check `glGetError`. Query it explicitly with `OpenGl.GetError` and compare `Id` to `OpenGl.GL_NO_ERROR`. **Verified** (`Brutal.OpenGl/OpenGl.gen.cs`, `GetError`, `samples/Docs/DocsOpenGl.cs`).
- `OpenGl.GetString` returns `byte*`, not `string`. Convert with `Marshal.PtrToStringUTF8` or treat it as a UTF-8 span. A null pointer means the enum is unsupported. **Verified** (`Brutal.OpenGl/OpenGl.gen.cs`, `GetString`, `samples/Docs/DocsOpenGl.cs`, `GetString` local function).
- `GlShader` and `GlProgram` are readonly record structs, so `using` disposes a copy of the value. Both stores only the `uint Id`, so the delete call still receives the right name. A copy can still dispose twice. **Verified** (`Brutal.OpenGl/Types/GlShader.cs`, `GlShader.Dispose`, `Brutal.OpenGl/Types/GlProgram.cs`, `GlProgram.Dispose`).
- `GlShader.Compile` throws `CompileException` with the shader info log. `GlProgram.Link` throws `LinkException` with the program info log. Neither validates the source first. **Verified** (`Brutal.OpenGl/Types/GlShader.cs`, `Compile`, `Brutal.OpenGl/Types/GlProgram.cs`, `Link`).
- `GlProgram.Uniform` and `UniformArray` call the `glProgramUniform*` family, so they target the given program and do not require `Use` first. **Verified** (`Brutal.OpenGl/Types/GlProgram.cs`, `GlProgram.Uniform(int, float)` calls `glProgramUniform1f`).
- `GlProgram.GetUniform` and the name-based `Uniform` overloads resolve the location on every call. `GetUniformLocation` takes a UTF-8 byte name. **Verified** (`Brutal.OpenGl/Types/GlProgram.cs`, `GetUniform(ReadOnlySpan<byte>, out float)`, `GetUniformLocation`).
- `GlTopology` and `GlIndexType` carry `[Flags]` although their members are mutually exclusive values. The attribute does not change the values. **Verified** (`Brutal.OpenGl/Types/GlTopology.cs`, `GlTopology`, `Brutal.OpenGl/Types/GlIndexType.cs`, `GlIndexType`).
- `GlShader.GetSource` and `GlShader.GetInfoLog` use `stackalloc` sized by the native length, so a large shader source allocates that many bytes on the stack. **Verified** (`Brutal.OpenGl/Types/GlShader.cs`, `GetSource`, `GetInfoLog`).
- Creating a shader program with `OpenGl.CreateShaderProgram` does not check the link status before returning. **Verified** (`Brutal.OpenGl/OpenGl.cs`, `CreateShaderProgram`).
- `OpenGl.Draw` and `DrawIndexed` choose the base-instance, instanced, or plain native call from their arguments. For example, `firstInstance == 0` and `instanceCount <= 1` reaches `glDrawArrays`. **Verified** (`Brutal.OpenGl/OpenGl.cs`, `Draw`, `DrawIndexed`).
- The sample needs a bound vertex array in a core profile before its first draw. Without one the draw produces `GL_INVALID_OPERATION`. That behavior was observed in the run and the sample now binds `OpenGl.GenVertexArray().Bind()`. **Verified** (`samples/Docs/DocsOpenGl.cs`, observed run).

## Minimal example

```csharp
using var window = Glfw.CreateWindow(new GlfwWindow.CreateInfo
{
    Title = "DocsOpenGl",
    Size = new int2(64, 64),
});
window.MakeContextCurrent();

static unsafe nint Resolve(byte* name) => Glfw.PInvoke.GetProcAddress(name);

bool loaded;
unsafe
{
    loaded = Glad.Initialize(Resolve);
}

if (!loaded)
    throw new InvalidOperationException("Glad.Initialize failed.");

var version = Marshal.PtrToStringUTF8((nint)OpenGl.GetString(OpenGl.GL_VERSION)) ?? string.Empty;

OpenGl.ClearColor(new float4(0.25f, 0.5f, 0.75f, 1.0f));
OpenGl.Clear(GlClearBit.Color);
```

The full sample hides the window, asserts the parsed major version is at least 4, reads the cleared texel, compiles and links a vertex and fragment shader, draws a triangle, and reads the red fragment: [`samples/Docs/DocsOpenGl.cs`](../../samples/Docs/DocsOpenGl.cs). It built and ran with `dotnet build samples/Docs/DocsOpenGl.cs` and `dotnet run samples/Docs/DocsOpenGl.cs`, exit code 0, against `Ahwoo.Brutal.OpenGl@2026.10.2`, `Ahwoo.Brutal.Glfw@2026.10.5`, and `Ahwoo.Brutal.Numerics@2026.10.2`.

## Related pages

- [numerics](numerics.md)
- [opengl API](../api/opengl.md)
- [opengl type index](../api/opengl.index.md)
- [opengl enum members](../api/opengl.enums.md)

## Inferences

None
