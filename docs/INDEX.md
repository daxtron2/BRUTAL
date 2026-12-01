# BRUTAL documentation index

Read this page first. It lists every documentation page, what it covers, and when to read it.

> **Preview dependency:** `Brutal.Strings` requires `Microsoft.Extensions.ObjectPool >= 11.0.0-preview.5.26302.115`. Restore resolves to that preview. The dependency is used: `Brutal.Strings/StringBuilder/StringBuilderPool.cs`, `StringBuilderPool<TChar>` derives from `DefaultObjectPool<StringBuilder<TChar>>` and its policy implements `IPooledObjectPolicy<StringBuilder<TChar>>`. The dependents list covers only the 30 checked package entries and is updated each wave. Direct documented dependents: `Brutal.Logging`, `Brutal.NativeFileDialog`, `Brutal.NotCurses`, `Brutal.OpenAl`, `Brutal.RakNet`, `Brutal.RenderDoc`, `Brutal.ShaderC`, `Brutal.Slang`, `Brutal.Stb`. Transitive documented dependents: `Brutal.Glfw`, `Brutal.Gltf`, `Brutal.Localization`, `Brutal.Monitor.Host`, `Brutal.Texture`, `Brutal.Texture.Abstractions`. **Verified** (`docs/PACKAGES.md`, nuspec graph, 2026-10-27).

Agents grep the generated indexes (`*.index.md`, `*.enums.md`, and `symbols/*.symbols.txt`) and do not read them whole. The symbol indexes contain 80,141 public package-assembly symbols across 48 libraries, one line per symbol; `docs/symbols/` is built from the pinned packages, not the checkout.

## Orientation

| Page | Covers | Read when |
| --- | --- | --- |
| [OUTLINE.md](OUTLINE.md) | Subsystem inventory, dependency order, core/non-core classification, page plan, phase decisions and outputs. | You need the documentation scope or the order in which subsystems are documented. |
| [GLOSSARY.md](GLOSSARY.md) | Canonical names for framework terms. | You are about to write or interpret a page and need the agreed name for a type or concept. |
| [STATUS.md](STATUS.md) | Per-subsystem state, unverified items, stubs, skipped items, build and run results, blockers. | You are resuming work or checking whether a claim is confirmed. |
| [FINAL_REPORT.md](FINAL_REPORT.md) | Final totals for Verified, Unverified, Inferred, known discrepancies, blockers, package coverage, and what could not be completed. | You need the completion summary. |
| [LICENSE.md](LICENSE.md) | Quoted distribution and attribution terms from `LICENSE.txt` and `NOTICE.txt`. | You are packaging or shipping a product that uses BRUTAL. |
| [TEMPLATES.md](TEMPLATES.md) | Page templates, tag rules, writing rules, enum and index rules, sample rules. | You are writing or reviewing a documentation page or sample. |
| [INFERENCES.md](INFERENCES.md) | Kept inferences that no deterministic sample can settle. | You need to review or resolve an untestable claim. |
| [PACKAGES.md](PACKAGES.md) | Latest published version of every documented package, nuspec dependency ranges, excluded-range check, and `compare_types.py` coverage limits. | You need package versions, dependency ranges, or to know what the comparison tool cannot detect. |
| [SIZES.md](SIZES.md) | Per-library type, enum, member, and method counts, package comparison, and split strategy for the five largest libraries. | You are planning a generated-library page split. |
| [LARGE_LIBS_PLAN.md](LARGE_LIBS_PLAN.md) | Detailed plan for Vulkan, Jolt, ImGui, Fmod, and Sdl, including symbol-index format and size estimates. | You are about to document a large generated library. |
| [COMPARISON.md](COMPARISON.md) | Regeneration and comparison report: all-library type, kind, member, and naming counts, declaration-shape probe, and handle reconciliation. | You changed the scanner or need the current comparison baseline. |
| [NAMING_TESTS.md](NAMING_TESTS.md) | Rule regexes, sampled matches, and mutation tests for the large-library naming validators. | You changed a naming rule or need precision evidence. |
| [PINVOKE_NAMES.md](PINVOKE_NAMES.md) | Full-population check of generated P/Invoke C# names against native entry names. | You need to know whether a name mapping is exact or conventional. |

| [generated-types](concepts/generated-types.md) | Source-generator handles and compiler fixed buffers, trigger attributes, emitted names, and why checkout indexes omit them. | You see a package type that is not in the source. |
| [vulkan generated types](api/vulkan.generated-types.md) | Package-only Vulkan fixed buffers. | You need the exact generated names. |
| [vulkan VMA generated types](api/vulkan-vma.generated-types.md) | Package-only VMA generated types. | You need the exact VMA generated names. |
| [jolt generated types](api/jolt.generated-types.md) | Package-only Jolt handles. | You need the exact generated names. |
| [imgui generated types](api/imgui.generated-types.md) | Package-only ImGui fixed buffers. | You need the exact generated names. |
| [ImPlot generated types](api/implot.generated-types.md) | Package-only ImPlot fixed buffer. | You need the exact generated name. |
| [fmod generated types](api/fmod.generated-types.md) | Package-only Fmod handles and fixed buffers. | You need the exact generated names. |
| [sdl generated types](api/sdl.generated-types.md) | Package-only Sdl handles and fixed buffers. | You need the exact generated names. |
| [fmod naming exceptions](api/fmod.exceptions.md) | Generated FMOD names that do not follow the naming rules. | You are checking whether an FMOD name is intentional. |
| [sdl naming exceptions](api/sdl.exceptions.md) | Generated SDL names that do not follow the naming rules. | You are checking whether an SDL name is intentional. |
| [vulkan naming exceptions](api/vulkan.exceptions.md) | Generated Vulkan names outside the naming rules, with coverage. | You are checking an infrastructure or inline-array name. |
| [jolt naming exceptions](api/jolt.exceptions.md) | Generated Jolt names outside the naming rules, with coverage. | You are checking an inline-array name or generated accessor. |
| [imgui naming exceptions](api/imgui.exceptions.md) | Generated ImGui names outside the naming rules, with coverage. | You are checking an inline-array name. |

## Concepts

| Page | Covers | Read when |
| --- | --- | --- |
| [concurrency](concepts/concurrency.md) | Mental model of `Brutal.Concurrency`: jobs, runners, scheduling, execution, abort, and metrics. | You need to run work across worker threads. |
| [numerics](concepts/numerics.md) | Mental model of `Brutal.Numerics`: vector families, matrices, quaternions, planes, rects, colors, packing, and `RandomExtensions`. | You need vector, matrix, color, or random-shape math. |
| [core](concepts/core.md) | Mental model of `Brutal.Core`: platform detection, byte and element counts, pointers, bit and enum masks, ABI booleans, `[Fixed]` attributes. | You are passing sizes, pointers, masks, or enum metadata across an API boundary. |
| [gli](concepts/gli.md) | Mental model of `Brutal.Gli`: texture creation, format and target metadata, saving, and loading. | You need GLI-backed textures or DDS files. |
| [interop](concepts/interop.md) | Mental model of `Brutal.Interop`: handle structs, the `[InteropHandle]` generator, and UTF-8 string marshalling. | You need to pass native handles or strings across a P/Invoke boundary. |
| [memory](concepts/memory.md) | Mental model of `Brutal.Memory`: `Mem` allocation, copy, realloc and free, `PtrOwner<T>` ownership and transfer, and the size contracts. | You are allocating or owning unmanaged memory. |
| [collections](concepts/collections.md) | Mental model of `Brutal.Collections`: byte list, strided list, typed list, stride spans, scratch buffers, free-list index pool, pooled names. | You need growable storage in unmanaged memory or pooled identifiers. |
| [strings](concepts/strings.md) | Mental model of `Brutal.Strings`: owned and borrowed UTF-8, builders, UTF-8 and UTF-16 conversion, and `Utf8.Path`. | You need to hold or build text as UTF-8 bytes or convert between encodings. |
| [logging](concepts/logging.md) | Mental model of `Brutal.Logging`: categories, level-typed interpolation handlers, switches, and caller info. | You need to add or filter application logging. |
| [localization](concepts/localization.md) | Mental model of `Brutal.Localization`: `LString` templates, registry and provider localization, fixed buffers, and ResX. | You need to localize text or read and write string ResX files. |
| [meshoptimizer](concepts/meshoptimizer.md) | Mental model of `Brutal.MeshOptimizer`: reordering, simplification, meshlets, codecs, analysis, allocator. | You need to prepare or measure mesh data on the CPU. |


| [glfw](concepts/glfw.md) | Mental model of `Brutal.Glfw`: init/terminate, window creation, callback bridging, monitors, cursors, and Vulkan surface interop. | You need a window, input events, or GLFW-Vulkan interop. |
| [sdl](concepts/sdl.md) | Mental model of `Brutal.Sdl`: initialization, native load, window and renderer ownership, event pump order, handle structs, and hardware detection. | You are opening a window, pumping SDL events, using the 2D renderer, or passing a window to Vulkan. |
| [sdl-image](concepts/sdl-image.md) | Mental model of `Brutal.Sdl.Image`: native load, surface/texture ownership, format probes, XPM, and animation encode/decode. | You load, save, or probe images, or encode/decode animations. |
| [sdl-ttf](concepts/sdl-ttf.md) | Mental model of `Brutal.Sdl.Ttf`: native load, font lifecycle, measurement, surfaces, engines, text objects, tags, and descent. | You render or measure TrueType text. |
| [sdl-mixer](concepts/sdl-mixer.md) | Mental model of `Brutal.Sdl.Mixer`: load, mixer types, audio, tracks, groups, tags, callbacks, and quit order. | You play, mix, or stream audio with SDL_mixer. |
| [renderdoc-imgui](concepts/renderdoc-imgui.md) | Mental model of `Brutal.RenderDoc.ImGui`: one window drawing RenderDoc state and controls inside an ImGui frame. | You want in-app RenderDoc controls. |
| [vulkan](concepts/vulkan.md) | Mental model of `Brutal.Vulkan`, `.Abstractions`, and `.Vma`: loader, instance/device/queue lifetime, allocators, descriptors, staging, and VMA. | You create a Vulkan instance or device, allocate memory, or wrap a swapchain. |
| [jolt](concepts/jolt.md) | Mental model of `Brutal.Jolt`: hand-written batch/state/contact/buffer layer, generated handles and shapes, physics-system lifecycle, and ownership. | You create bodies, step a Jolt system, batch adds, or read contacts. |
| [imgui](concepts/imgui.md) | Mental model of the ImGui family: immediate-mode lifecycle, headless frames, the `ImString` arena, backends, console/terminal, FreeType, and ImPlot. | You build an ImGui UI or wire a platform or renderer backend. |
| [opengl](concepts/opengl.md) | Mental model of `Brutal.OpenGl`: loader, GL enum types, shader/program helpers, and generated entry points. | You need an OpenGL context and draw calls. |
| [stb](concepts/stb.md) | Mental model of `Brutal.Stb`: image decode, file encode, buffer ownership, and channel layout. | You are loading or writing image files on the CPU. |
| [ktx](concepts/ktx.md) | Mental model of `Brutal.Ktx`: handle lifetimes, KTX1/KTX2 IO, native buffers, and GPU row padding. | You need to create, load, or save KTX textures. |
| [shaderc](concepts/shaderc.md) | Mental model of `Brutal.ShaderC`: compiler and options handles, SPIR-V compile, preprocessing, assembly, and typed failures. | You compile shaders at runtime. |
| [texture-abstractions](concepts/texture-abstractions.md) | Mental model of `Brutal.Texture.Abstractions`: format descriptors, memory layout, generic textures, and upload regions. | You need to size, allocate, or upload texture data. |
| [texture](concepts/texture.md) | Mental model of `Brutal.Texture`: `ITexture`, format enum, loader/writer dispatch, Stb/KTX/GLI backends, counters, scoped unload. | You are loading, saving, or releasing a texture. |
| [slang](concepts/slang.md) | Mental model of `Brutal.Slang`: global session, session, modules, components, compile request, blobs, and release discipline. | You compile Slang shaders. |
| [render-mesh](concepts/render-mesh.md) | Mental model of `Brutal.Render.Mesh`: vertex and index storage, procedural primitives, tangent calculation, and disposal. | You need to generate or hold triangle mesh data. |
| [openal](concepts/openal.md) | Mental model of `Brutal.OpenAl`: device/context lifetime, buffers and sources, EFX, capture, loopback, and error latches. | You need to play, capture, or render audio. |
| [fmod](concepts/fmod.md) | Mental model of `Brutal.Fmod`: Core and Studio hand-written surface, system lifecycle, native load, hardware detection, result codes, and callback threading. | You are initializing FMOD, creating sounds, or loading banks and events. |
| [raknet](concepts/raknet.md) | Mental model of `Brutal.RakNet`: peer handles, startup, connect/send/receive, address helpers, and streams. | You are writing client-server networking. |
| [box2d](concepts/box2d.md) | Mental model of `Brutal.Box2D`: world, bodies, shapes, joints, stepping, contacts, and destruction. | You are adding a 2D rigid-body simulation. |
| [renderdoc](concepts/renderdoc.md) | Mental model of `Brutal.RenderDoc`: runtime API loading, controller state, version checks, capture and overlay control, path templates, logging. | You need in-application RenderDoc captures. |
| [notcurses](concepts/notcurses.md) | Mental model of `Brutal.NotCurses`: fullscreen and direct contexts, planes, visuals, handle lifetime, and failure results. | You are drawing a TUI, inline colored output, or terminal images. |
| [native-file-dialog](concepts/native-file-dialog.md) | Mental model of `Brutal.NativeFileDialog`: dialog kinds, filter lists, shared text buffer, result codes, multi-select path sets. | You need the OS open, save, or folder picker. |
| [monitor-common](concepts/monitor-common.md) | Mental model of `Brutal.Monitor.Common`: crash-tail ring and snapshot, run file naming, collector and logger options, process helpers. | You need crash logs, dump options, or run file names. |
| [gltf](concepts/gltf.md) | Mental model of `Brutal.Gltf`: glTF/GLB parsing, generated schema, lazy buffers and images, coordinate rewrites, saving, packing. | You are loading, reading, or writing a glTF asset. |
| [monitor-host](concepts/monitor-host.md) | Mental model of `Brutal.Monitor.Host`: host logging, crash-tail recovery, log rotation, and the dump subprocess. | You need file logging, crash logs, or dump collection. |

## API reference

| Page | Covers | Read when |
| --- | --- | --- |
| [numerics API](api/numerics.md) | Family-level API reference for `Brutal.Numerics` and `Brutal.Maths`, with the generated index and enum appendix. | You need the member surface of a numeric type or family. |
| [numerics type index](api/numerics.index.md) | Every public type in `Brutal.Numerics` with namespace, arity, kind, and file. | You need the complete type list or a source location. |
| [numerics enum members](api/numerics.enums.md) | Every public enum member in `Brutal.Numerics` with its value. | You need an exact pack or unpack mode. |
| [core API](api/core.md) | Every public type in `Brutal.Core` across `Brutal`, `Brutal.Attributes`, `Brutal.Enums`, `Brutal.Enums.AdditionOperators`, `Brutal.Extensions`, `Brutal.Numerics`, `Brutal.Pointers`, `Brutal.Pointers.Extensions`, `System.Numerics`, and `System.Text.Unicode`, with an in-page type index. Includes `System.Numerics.BitOperationsEx` and `System.Text.Unicode.Utf8Ex`. | You are calling a size, pointer, mask, or enum helper. |
| [concurrency API](api/concurrency.md) | Public types and members in `Brutal.Concurrency.Jobs` and `Brutal.Concurrency.Statistics`. | You are calling the job scheduler or reading job metrics. |
| [gli API](api/gli.md) | Public types and members in `Brutal.GliApi`, including nested `Gli.Format`, `Gli.Swizzle`, `Gli.Swizzles`, `Gli.Target`, and `Gli.Texture`. | You are creating, saving, or loading GLI textures. |
| [gli type index](api/gli.index.md) | Every public type in `Brutal.Gli` with namespace, arity, kind, and file. Generated by `docs/tools/gen_type_index.py`. | You need the complete type list or a source location. |
| [gli enum members](api/gli.enums.md) | Every member of every public enum in `Brutal.Gli`, with its value. Generated by `docs/tools/gen_type_index.py`. | You need an exact enum value. |
| [interop API](api/interop.md) | Public types and members in `Brutal.Interop`. | You are declaring or consuming a handle struct or custom string marshaller. |
| [memory API](api/memory.md) | Public types and members in `Brutal.Memory`, with an in-page type index. | You are calling `Mem` or `PtrOwner<T>`. |
| [collections API](api/collections.md) | Every public type in `Brutal.Collections` and `Brutal.Collections.Experimental`, with an in-page type index. | You are calling a list, stride span, scratch buffer, index pool, or name pool. |
| [strings API](api/strings.md) | Public types and members in `Brutal.Strings` and `Brutal.Strings.Extensions`, including nested `Utf8.Path`. | You are calling a string type or checking an exact signature. |
| [logging API](api/logging.md) | Public types and members in `Brutal.Logging` and `Brutal.Logging.Internal`, with an in-page type index. | You are initializing logging or calling a category. |
| [localization API](api/localization.md) | Public types and members in `Brutal.Localization`, `Brutal.Localization.FixedBuffers`, and `Brutal.Localization.ResX`. | You are calling localization, formatting into fixed buffers, or using ResX. |
| [meshoptimizer API](api/meshoptimizer.md) | Public types and all 82 methods in `Brutal.MeshOptimizer`, the seven structs, and `MeshOptEncodeExpMode`. | You are calling a meshoptimizer function. |
| [meshoptimizer type index](api/meshoptimizer.index.md) | Every public type in `Brutal.MeshOptimizer` with namespace, arity, kind, and file. | You need the complete type list or a source location. |
| [meshoptimizer enum members](api/meshoptimizer.enums.md) | Every member of `MeshOptEncodeExpMode` with its value. | You need an exact enum value. |
| [glfw API](api/glfw.md) | Hand-written window, monitor, cursor, input, and Vulkan members, plus generated groups. | You are calling a GLFW member. |
| [sdl API](api/sdl.md) | Hand-written `Sdl.Init`, `Events`, `Keyboard`, `Gamepad`, `Log`, `Vulkan`, and `PInvoke` members, exceptions, bindings, and generated groups. | You are calling an SDL member or checking an exact signature. |
| [sdl type index](api/sdl.index.md) | Every public type in `Brutal.Sdl` with namespace, arity, kind, and file. Generated by `docs/tools/gen_type_index.py`. | You need the complete type list or a source location. |
| [sdl enum members](api/sdl.enums.md) | Every member of the 108 SDL enums with its value. | You need an exact init flag, window flag, event type, or scancode. |
| [sdl-image API](api/sdl-image.md) | Hand-written resolver, 102 raw imports, 29 constants, animation handles, `ImgAnimation`, decoder status. | You call SDL_image. |
| [sdl-image type index](api/sdl-image.index.md) | Every public SDL_image type. | You need the complete type list. |
| [sdl-image enum members](api/sdl-image.enums.md) | `ImgAnimationDecoderStatus` values. | You need an exact decoder status. |
| [sdl-ttf API](api/sdl-ttf.md) | Hand-written root/resolver, 115 ergonomic methods, `TtfFont`, text structs, enums. | You call SDL_ttf. |
| [sdl-ttf type index](api/sdl-ttf.index.md) | Every public SDL_ttf type. | You need the complete type list. |
| [sdl-ttf enum members](api/sdl-ttf.enums.md) | Every SDL_ttf enum member. | You need an exact style or hinting value. |
| [sdl-mixer API](api/sdl-mixer.md) | Hand-written mixer state, callback aggregator, resolver, delegates, generated groups. | You call SDL_mixer. |
| [sdl-mixer type index](api/sdl-mixer.index.md) | Every public SDL_mixer type. | You need the complete type list. |
| [sdl-mixer enum members](api/sdl-mixer.enums.md) | Empty appendix; the package declares no enums. | You are confirming enum absence. |
| [renderdoc-imgui API](api/renderdoc-imgui.md) | `RenderDocWindow`: `Instance`, `Visible`, `OnImGui`. | You embed the RenderDoc window. |
| [renderdoc-imgui type index](api/renderdoc-imgui.index.md) | The single public package type. | You need the type list. |
| [renderdoc-imgui enum members](api/renderdoc-imgui.enums.md) | Empty appendix; no enums. | You are confirming enum absence. |
| [vulkan API](api/vulkan.md) | Core hand-written API, generated binding overview, skipped types, and links to the abstractions and VMA splits. | You need a Vulkan member, exception, or lifetime rule. |
| [vulkan abstractions API](api/vulkan-abstractions-api.md) | Allocator interfaces, buffers, images, staging, descriptors, helpers, presets. | You need the usage-layer Vulkan API. |
| [vulkan abstractions partitioners API](api/vulkan-abstractions-partitioners-api.md) | Buffer, image-view, atlas, quadtree, and texture-array partitioners. | You need memory or image partitioners. |
| [vulkan VMA API](api/vulkan-vma-api.md) | VMA allocator wrapper and the generated 71-method extension block. | You use Vulkan Memory Allocator. |
| [vulkan type index](api/vulkan.index.md) | 2,782 public types with kind, namespace, arity, and file. | You need the complete type list. |
| [vulkan enum members](api/vulkan.enums.md) | Every `Brutal.Vulkan` enum member with value. | You need an exact flag or ordinal. |
| [vulkan abstractions type index](api/vulkan-abstractions.index.md) | 103 public types in `Brutal.VulkanApi.Abstractions`. | You need an allocator, partitioner, or helper type. |
| [vulkan abstractions enum members](api/vulkan-abstractions.enums.md) | Every abstractions enum member with value. | You need `Behavior`, `MemoryPreference`, or `VertexInput.Error` values. |
| [vulkan VMA type index](api/vulkan-vma.index.md) | 44 declared types in `Brutal.VulkanApi.Vma`. | You use the VMA allocator. |
| [vulkan VMA enum members](api/vulkan-vma.enums.md) | Every VMA enum member with value. | You need `VmaMemoryUsage` or VMA flag values. |
| [jolt API](api/jolt.md) | Hand-written `Brutal.JoltApi` types, generated handles/listeners, and skipped types. | You call Jolt or check a signature, refcount, or borrow rule. |
| [jolt type index](api/jolt.index.md) | 447 public types with kind, namespace, arity, and file. | You need the complete Jolt type list. |
| [jolt enum members](api/jolt.enums.md) | Every Jolt enum member with value. | You need an exact motion, activation, or shape value. |
| [imgui API](api/imgui.md) | Core hand-written types, generated groups, skipped types, and links to the add-on API split. | You need a core ImGui signature, lifetime rule, or layout contract. |
| [imgui add-on API](api/imgui-addons-api.md) | Console/terminal abstractions, backends, extensions, FreeType, and ImPlot. | You need an ImGui add-on signature. |
| [imgui type index](api/imgui.index.md) | 428 public types in `Brutal.ImGui`. | You need the complete core type list. |
| [imgui enum members](api/imgui.enums.md) | Every `Brutal.ImGui` enum member with value. | You need an exact ImGui flag or enum value. |
| [imgui abstractions type index](api/imgui-abstractions.index.md) | 20 public types. | You need console, terminal, or utility types. |
| [imgui abstractions enum members](api/imgui-abstractions.enums.md) | Every abstractions enum member. | You need a console color or output-mode value. |
| [imgui backends type index](api/imgui-backends.index.md) | 7 public types. | You need the backend interfaces or classes. |
| [imgui backends enum members](api/imgui-backends.enums.md) | Every backends enum member. | You need a backend enum value. |
| [imgui extensions type index](api/imgui-extensions.index.md) | 2 public types. | You need the widget or compatibility helper types. |
| [imgui extensions enum members](api/imgui-extensions.enums.md) | Empty appendix for the package. | You are checking enum presence. |
| [imgui FreeType type index](api/imgui-freetype.index.md) | 3 public types. | You need the FreeType loader surface. |
| [imgui FreeType enum members](api/imgui-freetype.enums.md) | Every FreeType enum member. | You need a loader flag value. |
| [ImPlot type index](api/implot.index.md) | 115 public types. | You need the complete ImPlot type list. |
| [ImPlot enum members](api/implot.enums.md) | Every ImPlot enum member with value. | You need an exact plot flag or bin value. |
| [glfw type index](api/glfw.index.md) | Every public type in `Brutal.Glfw` with namespace, arity, kind, and file. | You need a complete GLFW type list. |
| [glfw enum members](api/glfw.enums.md) | Every public enum member in `Brutal.Glfw` with its value. | You need an exact hint, key, or attribute value. |
| [opengl API](api/opengl.md) | Hand-written GL helper types and generated entry-point summary. | You are calling an OpenGL member. |
| [opengl type index](api/opengl.index.md) | Every public type in `Brutal.OpenGl`. | You need a complete OpenGL type list. |
| [opengl enum members](api/opengl.enums.md) | Every public enum member in `Brutal.OpenGl`. | You need an exact GL enum value. |
| [stb API](api/stb.md) | `Stb`, `Stb.DataType`, and the three image structs. | You are calling a decode or encode entry point. |
| [stb type index](api/stb.index.md) | Every public type in `Brutal.Stb`. | You need a complete stb type list. |
| [stb enum members](api/stb.enums.md) | Every member of `Stb.DataType`. | You need an exact data-type value. |
| [ktx API](api/ktx.md) | Hand-written KTX helpers and generated bindings. | You are calling a KTX member. |
| [ktx type index](api/ktx.index.md) | Every public type in `Brutal.Ktx`. | You need a complete KTX type list. |
| [ktx enum members](api/ktx.enums.md) | Every public enum member in `Brutal.Ktx`. | You need an exact format or error value. |
| [shaderc API](api/shaderc.md) | Hand-written compiler helpers, options, callbacks, and exceptions, plus generated groups. | You are compiling a shader. |
| [shaderc type index](api/shaderc.index.md) | Every public type in `Brutal.ShaderC`. | You need a complete shaderc type list. |
| [shaderc enum members](api/shaderc.enums.md) | Every public enum member in `Brutal.ShaderC`. | You need an exact shader-kind or status value. |
| [texture abstractions API](api/texture-abstractions.md) | `GenericTexture`, format descriptors, layout, and upload regions. | You are sizing or allocating a texture. |
| [texture abstractions type index](api/texture-abstractions.index.md) | Every public type in `Brutal.Texture.Abstractions`. | You need a complete type list. |
| [texture abstractions enum members](api/texture-abstractions.enums.md) | Every public enum member in `Brutal.Texture.Abstractions`. | You need an exact descriptor or upload mode. |
| [texture API](api/texture.md) | `Brutal.TextureApi`, `.Stb`, `.Ktx`, `.Gli` members. | You are calling a loader or writer. |
| [texture type index](api/texture.index.md) | Every public type in `Brutal.Texture`. | You need a complete texture type list. |
| [texture enum members](api/texture.enums.md) | Every enum member in `Brutal.Texture`. | You need an exact `TextureFormat` value. |
| [slang API](api/slang.md) | Slang session, compile-request, blob, result, and exception helpers plus generated groups. | You are calling a Slang interface. |
| [slang type index](api/slang.index.md) | Every public type in `Brutal.Slang`. | You need a complete Slang type list. |
| [slang enum members](api/slang.enums.md) | Every public enum member in `Brutal.Slang`. | You need an exact Slang enum value. |
| [render-mesh API](api/render-mesh.md) | `Brutal.Render.Mesh` members and primitive counts. | You are generating or editing a mesh. |
| [render-mesh type index](api/render-mesh.index.md) | Every public type in `Brutal.Render.Mesh`. | You need a complete mesh type list. |
| [render-mesh enum members](api/render-mesh.enums.md) | Enum appendix for `Brutal.Render.Mesh`. | You are checking enum presence. |
| [openal API](api/openal.md) | `Brutal.OpenAlApi` and `.Params` members. | You are calling an audio member. |
| [fmod API](api/fmod.md) | Hand-written types in `Brutal.FmodApi` and `Brutal.FmodApi.Studio`, the `TryX`/`X` wrapper convention, generated groups, and skipped types. | You need an exact FMOD signature, lifetime rule, or exception contract. |
| [fmod type index](api/fmod.index.md) | Every public type in `Brutal.Fmod` with namespace, arity, kind, and file. Generated by `docs/tools/gen_type_index.py`. | You need the complete type list or a source location. |
| [fmod enum members](api/fmod.enums.md) | Every member of every public FMOD enum with its value. Generated by `docs/tools/gen_type_index.py`. | You need an exact result code, mode flag, or init flag value. |
| [openal type index](api/openal.index.md) | Every public type in `Brutal.OpenAl`. | You need a complete OpenAL type list. |
| [openal enum members](api/openal.enums.md) | Every public enum member in `Brutal.OpenAl`. | You need an exact audio enum value. |
| [raknet API](api/raknet.md) | RakNet address, socket, stream, and generated peer members. | You are calling a peer or formatting an address. |
| [raknet type index](api/raknet.index.md) | Every public type in `Brutal.RakNet`. | You need a complete RakNet type list. |
| [raknet enum members](api/raknet.enums.md) | Every public enum member in `Brutal.RakNet`. | You need an exact message id or reliability value. |
| [box2d API](api/box2d.md) | Box2D world, body, shape, joint, and definition members. | You are calling a Box2D member. |
| [box2d type index](api/box2d.index.md) | Every public type in `Brutal.Box2D`. | You need a complete Box2D type list. |
| [box2d enum members](api/box2d.enums.md) | Every public enum member in `Brutal.Box2D`. | You need an exact body or shape value. |
| [renderdoc API](api/renderdoc.md) | `Brutal.RenderDocApi` load, version, option, capture, and path-template members plus generated groups. | You are calling the in-application API. |
| [renderdoc type index](api/renderdoc.index.md) | Every public type in `Brutal.RenderDoc`. | You need a complete RenderDoc type list. |
| [renderdoc enum members](api/renderdoc.enums.md) | Every enum member and value in `Brutal.RenderDoc`. | You need an exact API version, capture option, key, or overlay bit. |
| [notcurses API](api/notcurses.md) | Hand-written factories, `Dispose` contracts, `Blit`, exceptions, plus generated handles, structs, constants, and enums. | You are calling a notcurses member. |
| [notcurses type index](api/notcurses.index.md) | Every public type in `Brutal.NotCurses` with namespace, arity, kind, and file. | You need the complete type list or a source location. |
| [notcurses enum members](api/notcurses.enums.md) | Every member of the 21 notcurses enums with its value. | You need an exact flag, blitter, style, or key value. |
| [native-file-dialog API](api/native-file-dialog.md) | Every public type in `Brutal.NativeFileDialogApi`, plus internal `nfd` entry points and x64 argument structs. | You need a dialog signature or result value. |
| [native-file-dialog type index](api/native-file-dialog.index.md) | Every public type in `Brutal.NativeFileDialog`. | You need the complete type list. |
| [native-file-dialog enum members](api/native-file-dialog.enums.md) | Every member of `NativeFileDialog.Result`. | You need an exact result value. |
| [monitor-common API](api/monitor-common.md) | Public types and members in `Brutal.Monitor.Common`, with an in-page type index. | You are constructing options or recovering a crash tail. |
| [gltf API](api/gltf.md) | Hand-written loader and utility surface, plus the generated glTF schema summary and all 55 generated-only types. | You are calling the loader or reading a schema type. |
| [gltf type index](api/gltf.index.md) | Every public type in `Brutal.Gltf`. | You need the complete type list. |
| [gltf enum members](api/gltf.enums.md) | Every member of every public enum in `Brutal.Gltf`. | You need an exact accessor, mode, or filter value. |
| [monitor-host API](api/monitor-host.md) | Public types and members in `Brutal.Monitor.Host`: `Monitor`, `MonitorLoggerProvider`, `MonitorLoggingStats`. | You are configuring the monitor or its logging. |
| [monitor-host type index](api/monitor-host.index.md) | Every public type in `Brutal.Monitor.Host`. | You need the complete type list. |
