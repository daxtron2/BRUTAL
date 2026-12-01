# Brutal.ImGui.Backends public type index

Command: `python docs/tools/gen_type_index.py Brutal.ImGui.Backends --output docs/api/imgui-backends.index.md --enums-output docs/api/imgui-backends.enums.md`

Source: `Brutal.ImGui.Backends/`. Every public type declaration is listed, including nested and generated types. Partial declarations are merged by namespace, kind, and qualified name. Entries not documented individually are marked `skipped` with a reason in the API page, not here.

| Type | Arity | Kind | Namespace | File |
| --- | --- | --- | --- | --- |
| `GlfwBackend` | 0 | class | `Brutal.ImGuiApi.Backends` | `Brutal.ImGui.Backends/PlatformBackends/GlfwBackend.GlfwInterop.cs`<br>`Brutal.ImGui.Backends/PlatformBackends/GlfwBackend.WindowsNative.cs`<br>`Brutal.ImGui.Backends/PlatformBackends/GlfwBackend.cs` |
| `GlfwBackend.ClientApi` | 0 | enum | `Brutal.ImGuiApi.Backends` | `Brutal.ImGui.Backends/PlatformBackends/GlfwBackend.cs` |
| `IPlatformBackend` | 0 | interface | `Brutal.ImGuiApi.Backends` | `Brutal.ImGui.Backends/Interfaces/IPlatformBackend.cs` |
| `IRendererBackend` | 0 | interface | `Brutal.ImGuiApi.Backends` | `Brutal.ImGui.Backends/Interfaces/IRendererBackend.cs` |
| `OpenGlBackend` | 0 | class | `Brutal.ImGuiApi.Backends` | `Brutal.ImGui.Backends/RendererBackends/OpenGlBackend.Helpers.cs`<br>`Brutal.ImGui.Backends/RendererBackends/OpenGlBackend.cs` |
| `VulkanBackend` | 0 | class | `Brutal.ImGuiApi.Backends` | `Brutal.ImGui.Backends/RendererBackends/VulkanBackend.Helpers.cs`<br>`Brutal.ImGui.Backends/RendererBackends/VulkanBackend.cs` |
| `VulkanBackend.CreateInfo` | 0 | struct | `Brutal.ImGuiApi.Backends` | `Brutal.ImGui.Backends/RendererBackends/VulkanBackend.cs` |
