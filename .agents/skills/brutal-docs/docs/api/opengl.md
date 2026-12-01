# Brutal.OpenGl API

**Namespace:** `Brutal.OpenGlApi`
**Library:** `Brutal.OpenGl`
**Package version:** `2026.10.2` (sample only)

**Verification scope:** both (source and `Ahwoo.Brutal.OpenGl@2026.10.2`)
**Package differences:** Pinned `Ahwoo.Brutal.OpenGl@2026.10.2`: None found.

## Hand-written types

### Namespace `Brutal.OpenGlApi`

#### `Glad`
```csharp
public static partial class Glad
{
    public static unsafe bool Initialize(GlGetProcAddressFunc loader);
}
```
- **Parameters:** `loader` is the proc-address callback the caller's window or platform layer provides.
- **Returns:** `true` when `LoadGlLoader` returns non-zero, otherwise `false`.
- **Behavior:** Converts the delegate to a function pointer, calls `LoadGlLoader`, and on success calls `OpenGl.LoadPointers`. Each name is resolved through `loader` and stored in `OpenGl.Native`. On failure no pointers are loaded and the method returns `false`.
- **Threading or ordering:** Must run after an OpenGL context is current on the calling thread. The project calls it once before any `OpenGl` wrapper.
- **Verified** (`Brutal.OpenGl/Glad.cs`, `Glad.Initialize`)

#### `GlGetProcAddressFunc`
```csharp
[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
public unsafe delegate nint GlGetProcAddressFunc(byte* program);
```
- **Parameters:** `program` is a null-terminated UTF-8 entry-point name.
- **Returns:** The native function address, or zero when the entry point is missing.
- **Behavior:** The delegate type accepted by `Glad.Initialize`. `Glfw.PInvoke.GetProcAddress(byte*)` has the same unmanaged signature.
- **Verified** (`Brutal.OpenGl/Types/GlGetProcAddressFunc.cs`, `GlGetProcAddressFunc`)

#### `GlEnum`
```csharp
public record struct GlEnum(uint Id)
```
- **Parameters:** `Id` is the raw GL enum value.
- **Behavior:** Implicit conversions exist from `GlEnum` to `uint` and from `uint` to `GlEnum`. The `OpenGl.GL_*` constants are `uint`, so they pass directly to parameters typed `GlEnum`.
- **Verified** (`Brutal.OpenGl/Types/GlEnum.cs`, `GlEnum`)

#### `GlBitfield`
```csharp
public record struct GlBitfield(uint Id)
```
- **Parameters:** `Id` is the raw bitfield value.
- **Behavior:** Implicit conversions exist in both directions between `GlBitfield` and `uint`.
- **Verified** (`Brutal.OpenGl/Types/GlBitfield.cs`, `GlBitfield`)

#### `GlBuffer`
```csharp
public readonly record struct GlBuffer(uint Id)
{
    public unsafe GlBuffer Bind(GlBindTarget target);
}
```
- **Parameters:** `target` selects the buffer binding point.
- **Returns:** The same handle, for chaining.
- **Behavior:** Calls `glBindBuffer((uint)target, this)`.
- **Verified** (`Brutal.OpenGl/Types/GlBuffer.cs`, `GlBuffer.Bind`)

#### `GlVertexArray`
```csharp
public readonly record struct GlVertexArray(uint Id)
{
    public unsafe GlVertexArray Bind();
}
```
- **Returns:** The same handle, for chaining.
- **Behavior:** Calls `glBindVertexArray(this)`.
- **Verified** (`Brutal.OpenGl/Types/GlVertexArray.cs`, `GlVertexArray.Bind`)

#### `GlPipeline`
```csharp
public record struct GlPipeline(uint Id)
```
- **Parameters:** `Id` is the GL program-pipeline name.
- **Behavior:** Handle only. Used by pipeline entry points such as `glBindProgramPipeline`.
- **Verified** (`Brutal.OpenGl/Types/GlPipeline.cs`, `GlPipeline`)

#### `GlTexture`
```csharp
public record struct GlTexture(uint Id)
```
- **Parameters:** `Id` is the GL texture name.
- **Behavior:** Handle only.
- **Verified** (`Brutal.OpenGl/Types/GlTexture.cs`, `GlTexture`)

#### `GlFramebuffer`
```csharp
public record struct GlFramebuffer(uint Id)
```
- **Parameters:** `Id` is the GL framebuffer name.
- **Behavior:** Handle only.
- **Verified** (`Brutal.OpenGl/Types/GlFramebuffer.cs`, `GlFramebuffer`)

#### `GlRenderbuffer`
```csharp
public record struct GlRenderbuffer(uint Id)
```
- **Parameters:** `Id` is the GL renderbuffer name.
- **Behavior:** Handle only.
- **Verified** (`Brutal.OpenGl/Types/GlRenderbuffer.cs`, `GlRenderbuffer`)

#### `GlSampler`
```csharp
public record struct GlSampler(uint Id)
```
- **Parameters:** `Id` is the GL sampler name.
- **Behavior:** Handle only.
- **Verified** (`Brutal.OpenGl/Types/GlSampler.cs`, `GlSampler`)

#### `GlQuery`
```csharp
public record struct GlQuery(uint Id)
```
- **Parameters:** `Id` is the GL query name.
- **Behavior:** Handle only.
- **Verified** (`Brutal.OpenGl/Types/GlQuery.cs`, `GlQuery`)

#### `GlSync`
```csharp
public unsafe struct GlSync(void* ptr)
```
- **Parameters:** `ptr` is the native `GLsync` pointer.
- **Behavior:** Stores the pointer in the internal `Pointer` field. No public member exposes it, so a `GlSync` value is only useful when passed back to a generated wrapper.
- **Verified** (`Brutal.OpenGl/Types/GlSync.cs`, `GlSync`)

#### `GlAttribute`
```csharp
public record struct GlAttribute(
    uint Location,
    int Count,
    GlEnum Type,
    GlScaling Behavior,
    int Stride,
    int Offset);
```
- **Parameters:** `Location` is the attribute index. `Count` is the component count. `Type` is the component GL type, for example `OpenGl.GL_FLOAT`. `Behavior` selects float, normalized, or integer upload. `Stride` is the byte stride. `Offset` is the byte offset.
- **Behavior:** Data passed to `OpenGl.VertexAttribute` or `OpenGl.VertexAttributes`.
- **Verified** (`Brutal.OpenGl/Types/GlAttribute.cs`, `GlAttribute`, `Brutal.OpenGl/OpenGl.cs`, `VertexAttribute`)

#### `GlShader`
```csharp
public readonly record struct GlShader(uint Id) : IDisposable
{
    public class CompileException(GlShader shader) : Exception(shader.GetInfoLog());

    public bool IsDeleted();
    public int GetShaderType();
    public string GetSource();
    public GlShader SetSource(string source);
    public GlShader SetSource(ReadOnlySpan<byte> source);
    public GlShader Compile();
    public void Dispose();
}
```
- **Parameters:** `Id` is the GL shader name, normally from `OpenGl.CreateShader(GlShaderType)`.
- **Returns:** `SetSource` and `Compile` return the same shader for chaining. `GetShaderType` returns the raw `GL_SHADER_TYPE` value, not `GlShaderType`.
- **Behavior:** `SetSource(string)` UTF-8 encodes the string into a temporary unmanaged buffer, calls `glShaderSource` with one string, then frees the buffer. `SetSource(ReadOnlySpan<byte>)` pins the span instead. `Compile` calls `glCompileShader` and throws `CompileException` when `GL_COMPILE_STATUS` is false. `GetSource` and `GetInfoLog` read the native length and copy the text through a stack buffer.
- **Threading or ordering:** Requires a current context. Compile after setting source. Dispose after the shader is detached or no longer used.
- **Exceptions:** `Compile` throws `CompileException`. Its message is the shader info log.
- **Verified** (`Brutal.OpenGl/Types/GlShader.cs`, `GlShader`)

#### `GlShader.CompileException`
```csharp
public class CompileException(GlShader shader) : Exception(shader.GetInfoLog())
```
- **Parameters:** `shader` supplies the info log used as the message.
- **Behavior:** Raised by `GlShader.Compile` when compilation fails.
- **Verified** (`Brutal.OpenGl/Types/GlShader.cs`, `GlShader.CompileException`, `Compile`)

#### `GlProgram`
```csharp
public readonly record struct GlProgram(uint Id) : IDisposable
{
    public class LinkException(GlProgram program) : Exception(program.GetProgramInfoLog());

    public GlProgram Use();
    public GlProgram Attach(GlShader shader);
    public GlProgram Attach(params Span<GlShader> shaders);
    public GlProgram Link();
    public int GetUniformLocation(ReadOnlySpan<byte> name);
    public void Dispose();
}
```
- **Parameters:** `Id` is the GL program name, normally from `OpenGl.CreateProgram()`.
- **Returns:** `Use`, `Attach`, and `Link` return the same program for chaining.
- **Behavior:** `Use` calls `glUseProgram`. `Attach` calls `glAttachShader` once per shader. `Link` calls `glLinkProgram` and throws `LinkException` when `GL_LINK_STATUS` is not `GL_TRUE`. `Dispose` calls `glDeleteProgram`. The type also declares `Uniform` and `UniformArray` overloads that call the `glProgramUniform*` family, and `GetUniform` overloads that call `glGetUniform*` after resolving a location.
- **Threading or ordering:** Requires a current context. Attach shaders before `Link`. Dispose after the program is no longer in use.
- **Exceptions:** `Link` throws `LinkException`. Its message is the program info log.
- **Verified** (`Brutal.OpenGl/Types/GlProgram.cs`, `GlProgram.Use`, `Attach`, `Link`, `Dispose`, `LinkException`)

#### `GlProgram.LinkException`
```csharp
public class LinkException(GlProgram program) : Exception(program.GetProgramInfoLog())
```
- **Parameters:** `program` supplies the info log used as the message.
- **Behavior:** Raised by `GlProgram.Link` when linking fails.
- **Verified** (`Brutal.OpenGl/Types/GlProgram.cs`, `GlProgram.LinkException`, `Link`)

#### `GlBehavior`
```csharp
public enum GlBehavior : uint
```
- **Members:** `Fastest`, `Nicest`, `DontCare`. Full list with values in the enum appendix.
- **Verified** (`Brutal.OpenGl/Types/GlBehavior.cs`, `GlBehavior`)

#### `GlBindTarget`
```csharp
public enum GlBindTarget : uint
```
- **Members:** 15 buffer targets, from `ArrayBuffer` to `UniformBuffer`. Full list with values in the enum appendix.
- **Verified** (`Brutal.OpenGl/Types/GlBindTarget.cs`, `GlBindTarget`)

#### `GlBufferUsage`
```csharp
public enum GlBufferUsage : uint
```
- **Members:** the nine `Stream`, `Static`, and `Dynamic` draw/read/copy usages. Full list with values in the enum appendix.
- **Verified** (`Brutal.OpenGl/Types/GlBufferUsage.cs`, `GlBufferUsage`)

#### `GlCapability`
```csharp
public enum GlCapability : uint
```
- **Members:** the capabilities accepted by `OpenGl.Enable` and `OpenGl.Disable`, including `Blend`, `CullFace`, `DepthTest`, `ScissorTest`, the eight clip distances, and the sample and primitive-restart capabilities. Full list with values in the enum appendix.
- **Verified** (`Brutal.OpenGl/Types/GlCapability.cs`, `GlCapability`)

#### `GlClearBit`
```csharp
[Flags]
public enum GlClearBit : uint
```
- **Members:** `Color`, `Depth`, `Stencil`. Full list with values in the enum appendix.
- **Behavior:** `OpenGl.Clear` casts the value to `uint` and passes it to `glClear`, so combined flags clear several buffers in one call.
- **Verified** (`Brutal.OpenGl/Types/GlClearBit.cs`, `GlClearBit`, `Brutal.OpenGl/OpenGl.cs`, `Clear`)

#### `GlDeleteStatus`
```csharp
public enum GlDeleteStatus : uint
```
- **Members:** `NotDeleted = GL_FALSE`, `Deleted = GL_TRUE`. Full list with values in the enum appendix.
- **Verified** (`Brutal.OpenGl/Types/GlShader.cs`, `GlDeleteStatus`)

#### `GlFace`
```csharp
public enum GlFace : uint
```
- **Members:** `Front`, `Back`, `FrontAndBack`. Full list with values in the enum appendix.
- **Verified** (`Brutal.OpenGl/Types/GlFace.cs`, `GlFace`)

#### `GlFrontFace`
```csharp
public enum GlFrontFace : uint
```
- **Members:** `Clockwise`, `CounterClockwise`. Full list with values in the enum appendix.
- **Verified** (`Brutal.OpenGl/Types/GlFrontFace.cs`, `GlFrontFace`)

#### `GlFunc`
```csharp
public enum GlFunc : uint
```
- **Members:** the eight depth and stencil comparison functions, from `Never` to `Always`. Full list with values in the enum appendix.
- **Verified** (`Brutal.OpenGl/Types/GlFunc.cs`, `GlFunc`)

#### `GlHint`
```csharp
public enum GlHint : uint
```
- **Members:** `LineSmooth`, `PolygonSmooth`, `TextureCompression`, `FragmentShaderDerivative`. Full list with values in the enum appendix.
- **Verified** (`Brutal.OpenGl/Types/GlHint.cs`, `GlHint`)

#### `GlIndexType`
```csharp
[Flags]
public enum GlIndexType : uint
```
- **Members:** `Byte`, `UShort`, `UInt`. Full list with values in the enum appendix.
- **Behavior:** Used by `OpenGl.DrawIndexed`. The `[Flags]` attribute does not change the values and the members are alternative index widths, not combinable bits.
- **Verified** (`Brutal.OpenGl/Types/GlIndexType.cs`, `GlIndexType`, `Brutal.OpenGl/OpenGl.cs`, `DrawIndexed`)

#### `GlLogicOp`
```csharp
public enum GlLogicOp : uint
```
- **Members:** the 16 logic operations. Full list with values in the enum appendix.
- **Verified** (`Brutal.OpenGl/Types/GlLogicOp.cs`, `GlLogicOp`)

#### `GlScaling`
```csharp
public enum GlScaling
```
- **Members:** `Float`, `Normalized`, `Integer`. The underlying type is the default `int`.
- **Behavior:** `OpenGl.VertexAttribute` selects `glVertexAttribIPointer` for `Integer` and `glVertexAttribPointer` otherwise, passing `normalized: true` only for `Normalized`.
- **Verified** (`Brutal.OpenGl/Types/GlScaling.cs`, `GlScaling`, `Brutal.OpenGl/OpenGl.cs`, `VertexAttribute`)

#### `GlShaderType`
```csharp
public enum GlShaderType : uint
```
- **Members:** `Vertex`, `Fragment`, `Geometry`, `TessControl`, `TessEvaluation`, `Compute`. Full list with values in the enum appendix.
- **Verified** (`Brutal.OpenGl/Types/GlShaderType.cs`, `GlShaderType`)

#### `GlStencilOp`
```csharp
public enum GlStencilOp : uint
```
- **Members:** `Keep`, `Zero`, `Replace`, `Incr`, `IncrWrap`, `Decr`, `DecrWrap`, `Invert`. Full list with values in the enum appendix.
- **Verified** (`Brutal.OpenGl/Types/GlStencilOp.cs`, `GlStencilOp`)

#### `GlTopology`
```csharp
[Flags]
public enum GlTopology : uint
```
- **Members:** the 12 primitive topologies, from `Points` to `Patches`. Full list with values in the enum appendix.
- **Behavior:** Used by the `OpenGl.Draw` family. The `[Flags]` attribute does not change the values and the members are alternative topologies, not combinable bits.
- **Verified** (`Brutal.OpenGl/Types/GlTopology.cs`, `GlTopology`)

#### `GlVertexAttribute`
```csharp
public enum GlVertexAttribute : uint
```
- **Members:** the 12 vertex-attribute queries accepted by `OpenGl.GetVertexAttribute`, such as `ArrayBufferBinding`, `ArrayEnabled`, `ArraySize`, and `Current`. Full list with values in the enum appendix.
- **Verified** (`Brutal.OpenGl/Types/GlVertexAttribute.cs`, `GlVertexAttribute`)

#### `OpenGl`
```csharp
public static partial class OpenGl
```
- **Behavior:** Holds the 1399 `GL_*` constants, the 510 generated function wrappers, and the hand-written helpers. The helpers fall into these groups:

| Group | Members | Behavior | Evidence |
| --- | --- | --- | --- |
| Clear | `ClearColor(float4)`, `Clear(GlClearBit)` | Splits `float4` into four `glClearColor` arguments and casts the clear bits to `uint` for `glClear`. | **Verified** (`Brutal.OpenGl/OpenGl.cs`, `ClearColor`, `Clear`) |
| Shader program | `CreateShaderProgram(GlEnum, ReadOnlySpan<string>)` | UTF-8 encodes every source string, calls `glCreateShaderProgramv`, frees the buffers, and returns the program without checking its link status. | **Verified** (`Brutal.OpenGl/OpenGl.cs`, `CreateShaderProgram`) |
| Vertex attribute setters | `VertexAttributeFloat(uint, T)`, `VertexAttributeNormalize(uint, T)`, `VertexAttributeInt(uint, T)`, `VertexAttributeUInt(uint, T)` | Overloads for scalar, `float2`, `float3`, `float4`, `double2` to `double4`, `int2` to `int4`, `uint2` to `uint4`, and the packed 4-component integer vectors. Each forwards to the matching `glVertexAttrib*` call. | **Verified** (`Brutal.OpenGl/OpenGl.cs`, `VertexAttributeFloat`, `VertexAttributeNormalize`, `VertexAttributeInt`, `VertexAttributeUInt`) |
| Vertex attribute arrays | `VertexAttribute(GlAttribute)` and `VertexAttributes(ReadOnlySpan<GlAttribute>)` | Selects the integer or float pointer call from `GlScaling` and applies each attribute in span order. | **Verified** (`Brutal.OpenGl/OpenGl.cs`, `VertexAttribute`, `VertexAttributes`) |
| Vertex attribute getters | `GetVertexAttribute(uint, GlVertexAttribute)`, `GetVertexAttributeFloat`, `GetVertexAttributeDouble`, `GetVertexAttributeInt`, `GetVertexAttributeUInt` | Reads an `int4` with `glGetVertexAttribiv` and returns the requested scalar or vector component. The `GlVertexAttribute` query selects the property. | **Verified** (`Brutal.OpenGl/OpenGl.cs`, `GetVertexAttribute`, `GetVertexAttributeFloat`) |
| Buffer creation | `GenBuffer()`, `GenVertexArray()` | Allocate one name through the span-based generated call and return the first handle. | **Verified** (`Brutal.OpenGl/OpenGl.cs`, `GenBuffer`, `GenVertexArray`) |
| Buffer upload | `BufferData<T>(GlBindTarget, T, GlBufferUsage)`, plus `T[]`, `Span<T>`, and `ReadOnlySpan<T>` overloads where `T : unmanaged` | Calls `glBufferData` with `sizeof(T) * length` bytes and the selected usage. The scalar overload wraps the value in a one-element array. | **Verified** (`Brutal.OpenGl/OpenGl.cs`, `BufferData`) |
| Fragment output | `BindFragDataLocation(GlProgram, uint, ReadOnlySpan<byte>)` | Pins the UTF-8 name and calls `glBindFragDataLocation`. | **Verified** (`Brutal.OpenGl/OpenGl.cs`, `BindFragDataLocation`) |
| Attached shader query | `GetAttachedShaders(GlProgram, out int, ReadOnlySpan<GlShader>)` | Writes the shader names into the caller's span and reports the count through `out`. | **Verified** (`Brutal.OpenGl/OpenGl.cs`, `GetAttachedShaders`) |
| Texture parameters | `TexParameterFloat`, `TexParameterInt`, `TextureParameterFloat`, `TextureParameterInt`, the matching `Get*` members | Scalar and span overloads that route to the `glTexParameter*`, `glTextureParameter*`, and `glGet*` variants by value type. | **Verified** (`Brutal.OpenGl/OpenGl.cs`, `TexParameterFloat`, `TexParameterInt`, `TextureParameterFloat`, `GetTexParameterFloat`) |
| Draw | `Draw(GlTopology, int, int, int, int)`, `DrawIndexed(...)`, `MultiDraw`, `MultiDrawIndexed`, the indirect variants, and the transform-feedback variants | Chooses the base-instance, instanced, or plain native call from the arguments and forwards the remaining values unchanged. | **Verified** (`Brutal.OpenGl/OpenGl.cs`, `Draw`, `DrawIndexed`, `MultiDrawIndirect`) |
| Uniforms | `Uniform(int, T)` and `UniformArray(int, ReadOnlySpan<T>)` for scalar, vector, and matrix types | Forwards to the `glUniform*` family. Matrix overloads take `in` matrices and a `Bool8 transpose`. | **Verified** (`Brutal.OpenGl/OpenGl.cs`, `Uniform`, `UniformArray`) |

- **Threading or ordering:** All members require a current OpenGL context on the calling thread. Generated wrappers perform no validation.
- **Verified** (`Brutal.OpenGl/OpenGl.cs`, `OpenGl`, `Brutal.OpenGl/OpenGl.gen.cs`, `OpenGl`, `Brutal.OpenGl/Constants.gen.cs`, `OpenGl`)

## Generated bindings

Generator: `Brutal.OpenGl.Generate`. The header of each generated file names it.
Native source: the OpenGL entry points and constants exposed through GLAD. `Glad.gen.cs` declares `[LibraryImport("glad")]` for `gladLoadGL` and `gladLoadGLLoader`. `Loader.gen.cs` declares the `gl*` function-pointer aliases and the `OpenGl.Native` fields.

`Loader.gen.cs` defines 699 `global using unsafe` function-pointer aliases, one per loaded OpenGL entry point, plus `OpenGl.LoadPointers`. `OpenGl.gen.cs` defines 510 `public static unsafe` wrappers that forward to `Native`. `Constants.gen.cs` defines 1399 `GL_*` `uint` constants. These counts are from the checkout files. The generated code is not edited by hand. **Verified** (`Brutal.OpenGl/Loader.gen.cs`, `Brutal.OpenGl/OpenGl.gen.cs`, `Brutal.OpenGl/Constants.gen.cs`, `Brutal.OpenGl/Glad.gen.cs`).

The wrapper signatures replace GL integer typedefs with `GlEnum`, `GlBitfield`, `Bool8`, the handle records, `GlTopology`, `GlIndexType`, and `Brutal.Numerics` vector and matrix types. Pointer parameters stay as `void*` or typed pointers, and span overloads exist only where a hand-written helper adds them. **Verified** (`Brutal.OpenGl/OpenGl.gen.cs`, `TexImage2D`, `GetString`, `ColorMask`, `Brutal.OpenGl/OpenGl.cs`, `BufferData`).

## Skipped public types

| Type | Reason |
| --- | --- |
| `OpenGl.Native` | Generated storage for the loaded function pointers. Its public fields are written only by `OpenGl.LoadPointers` and read only by the generated wrappers. | **Verified** (`Brutal.OpenGl/Loader.gen.cs`, `OpenGl.Native`, `OpenGl.LoadPointers`)

## Full type index

[`opengl.index.md`](opengl.index.md) — generated by `python docs/tools/gen_type_index.py Brutal.OpenGl --output docs/api/opengl.index.md --enums-output docs/api/opengl.enums.md`.

Full enum member list with values: [`opengl.enums.md`](opengl.enums.md).

## Inferences

None
