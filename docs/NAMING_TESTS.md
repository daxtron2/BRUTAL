# Naming-rule precision checks

Generated on 2026-10-28. Mutation = prefix `9`, which every rule rejects.

## Brutal.Vulkan

| Rule | Pattern | Matched | Sampled | Mutations rejected |
| --- | --- | ---: | ---: | ---: |
| constant | `^[A-Z][A-Z0-9_]*$` | 1050 | 30 | 20/20 |

Samples (30): `KHR_MAINTENANCE_2_EXTENSION_NAME`, `AMD_SHADER_CORE_PROPERTIES_SPEC_VERSION`, `ANDROID_EXTERNAL_MEMORY_ANDROID_HARDWARE_BUFFER_EXTENSION_NAME`, `EXT_SHADER_TILE_IMAGE_EXTENSION_NAME`, `MAX_VIDEO_AV1_REFERENCES_PER_FRAME_KHR`, `STD_VIDEO_H265_SCALING_LIST_8X8_NUM_LISTS`, `KHR_SHADER_FLOAT_CONTROLS_2_EXTENSION_NAME`, `KHR_SHADER_SUBGROUP_EXTENDED_TYPES_SPEC_VERSION`, `EXT_TEXTURE_COMPRESSION_ASTC_HDR_EXTENSION_NAME`, `KHR_EXTERNAL_MEMORY_CAPABILITIES_SPEC_VERSION`, `KHR_SHADER_ATOMIC_INT64_EXTENSION_NAME`, `STD_VIDEO_H265_CHROMA_QP_OFFSET_TILE_ROWS_LIST_SIZE`, `KHR_VIDEO_ENCODE_FEEDBACK_2_SPEC_VERSION`, `MAX_DRIVER_INFO_SIZE`, `EXT_PRIMITIVE_TOPOLOGY_LIST_RESTART_EXTENSION_NAME`, `EXT_SURFACE_MAINTENANCE_1_SPEC_VERSION`, `KHR_INTERNALLY_SYNCHRONIZED_QUEUES_EXTENSION_NAME`, `QCOM_TILE_PROPERTIES_EXTENSION_NAME`, `KHR_SURFACE_SPEC_VERSION`, `KHR_PRESENT_WAIT_2_SPEC_VERSION`, `NV_DEVICE_GENERATED_COMMANDS_COMPUTE_SPEC_VERSION`, `EXT_RGBA10X6_FORMATS_SPEC_VERSION`, `MAX_MEMORY_HEAPS`, `EXT_MEMORY_BUDGET_EXTENSION_NAME`, `EXT_DISCARD_RECTANGLES_EXTENSION_NAME`, `ARM_TENSORS_SPEC_VERSION`, `KHR_WIN32_SURFACE_EXTENSION_NAME`, `EXT_LEGACY_VERTEX_ATTRIBUTES_EXTENSION_NAME`, `EXT_ACQUIRE_DRM_DISPLAY_SPEC_VERSION`, `VALVE_DESCRIPTOR_SET_HOST_MAPPING_EXTENSION_NAME`

Mutated violating names (all rejected): `9KHR_MAINTENANCE_10_EXTENSION_NAME`, `9AMD_DISPLAY_NATIVE_HDR_SPEC_VERSION`, `9AMD_MEMORY_OVERALLOCATION_BEHAVIOR_SPEC_VERSION`, `9KHR_SHADER_UNTYPED_POINTERS_SPEC_VERSION`, `9KHR_VULKAN_MEMORY_MODEL_SPEC_VERSION`, `9AMD_ANTI_LAG_EXTENSION_NAME`, `9FALSE`, `9KHR_MAINTENANCE2_EXTENSION_NAME`, `9IMG_FILTER_CUBIC_SPEC_VERSION`, `9KHR_XLIB_SURFACE_SPEC_VERSION`, `9EXT_VALIDATION_FEATURES_EXTENSION_NAME`, `9QCOM_IMAGE_PROCESSING_SPEC_VERSION`, `9EXT_FRAME_BOUNDARY_EXTENSION_NAME`, `9EXT_DEVICE_FAULT_SPEC_VERSION`, `9QCOM_IMAGE_PROCESSING_3_SPEC_VERSION`, `9KHR_DRAW_INDIRECT_COUNT_SPEC_VERSION`, `9QCOM_IMAGE_PROCESSING_EXTENSION_NAME`, `9NV_OPTICAL_FLOW_SPEC_VERSION`, `9MAX_DEVICE_GROUP_SIZE`, `9STD_VIDEO_H264_NO_REFERENCE_PICTURE`

| enum | `^[A-Z][A-Za-z0-9]*(?:_[A-Za-z0-9]+)*$` | 5197 | 30 | 20/20 |

Samples (30): `HorizontalMirrorBitKHR`, `DisplayPowerInfoEXT`, `PhysicalDeviceShaderSmBuiltinsFeaturesNV`, `InstructionPointerUnknownKHR`, `TransformFeedbackWriteBitEXT`, `FlagBitsMaxEnum`, `CopyDstBit`, `Professional`, `SampleMaskEXT`, `ForceOpacityMicromap2StateEXT`, `FlagBitsMaxEnumEXT`, `PresentInfoKHR`, `CommandPreprocessBitNV`, `ImportableBit`, `AllowVaryingSubgroupSizeBitEXT`, `RayTracingDisplacementMicromapBitNV`, `Smpte240`, `OffAMD`, `XorEXT`, `HostImageLayoutTransitionInfo`, `MaxEnum`, `None`, `SampledImageYCbCrConversionSeparateReconstructionFilterBitKHR`, `Iec61966`, `EnableTransferFunctionBitKHR`, `R16G16SInt`, `PhysicalDeviceShaderAtomicInt64FeaturesKHR`, `AllowOverallocationSetsBitNV`, `PhysicalDeviceExternalFenceInfoKHR`, `PerSliceSegmentConstantQpBitKHR`

Mutated violating names (all rejected): `9MaxEnumQCOM`, `9Bottom`, `9FlagBitsMaxEnumKHR`, `9PhysicalDeviceLayeredApiPropertiesListKHR`, `9ApplicationPipelineCacheHitBitEXT`, `9ReferencePatternFlatBitKHR`, `9DataGraphPipelineSessionNeuralStatisticsCreateInfoARM`, `9ResolveImageModeInfoKHR`, `9Etc2R8G8B8A1SRGBBlock`, `9ProceduralHitGroupKHR`, `9UpdateAfterBindBitEXT`, `9SubpassBeginInfo`, `9RasterizerDiscardEnableEXT`, `9AllowDisableOpacityMicromapsNV`, `9PhysicalDeviceMaintenance6Features`, `9MaxEnum`, `9FragmentShaderBitKHR`, `9LinearSweptSpheresNV`, `9G10X6B10X6R10X63Plane420UNorm3Pack16`, `9SyncFdBitKHR`

| field | `^[A-Za-z_][A-Za-z0-9_]*$` | 8159 | 30 | 20/20 |

Samples (30): `Invoke`, `vkCmdBeginRenderPass2`, `GeometryIndexAndFlagsBufferStride`, `HintGridSize`, `VpsNumTicksPocDiffOneMinus1`, `Buffer`, `RayTracingMotionBlurPipelineTraceRaysIndirect`, `Window`, `BaseArrayLayer`, `Next`, `MaxDescriptorSetTotalUniformBuffersDynamic`, `ShaderCount`, `Size`, `Invoke`, `StageCount`, `FullDrawIndexUint32`, `StdSPS`, `Next`, `StoreOp`, `UpdateScratchSize`, `ShaderRecordAddressOffset`, `vkGetPhysicalDeviceMemoryProperties`, `MultiviewGeometryShader`, `DeviceIndex`, `UseDefaultScalingMatrixMask`, `Flags`, `VariablePointers`, `Next`, `Flags`, `Attachments`

Mutated violating names (all rejected): `9Invoke`, `9Layout`, `9MissShaderBindingTableAddress`, `9NumAvailableVgprs`, `9Invoke`, `9Items`, `9VendorBinarySize`, `9vkCreatePipelineLayout`, `9Invoke`, `9DstRect`, `9Invoke`, `9Invoke`, `9DedicatedAllocationImageAliasing`, `9Next`, `9PipelineStatistics`, `9DstStageMask`, `9PipelineBindPoint`, `9TagSize`, `9HasStdPPSOverrides`, `9ShadingRateAttachmentTexelSize`

| member | `^[A-Z][A-Za-z0-9]*(?:_[A-Za-z0-9]+)*$` | 3814 | 30 | 20/20 |

Samples (30): `VkSamplerYCbCrConversion`, `EndQueryIndexedEXT`, `VkPhysicalDevicePipelineBinaryFeaturesKHR`, `VkImageSparseMemoryRequirementsInfo2`, `VkCmdPipelineBarrier`, `VkBindShaderGroupIndirectCommandNV`, `BeginRenderPass`, `VkPhysicalDeviceVulkan12Properties`, `SetPatchControlPointsEXT`, `VkDataGraphPipelineSessionCreateInfoARM`, `GetImageSubresourceLayout`, `GetSwapchainStatusKHR`, `VkVideoEncodeQuantizationMapCapabilitiesKHR`, `VkDeferredOperationJoinKHR`, `SetRepresentativeFragmentTestEnableNV`, `VkCmdSetDescriptorBufferOffsetsEXT`, `VkSubpassSampleLocationsEXT`, `VpsPocProportionalToTimingFlag`, `VkDeviceQueueGlobalPriorityCreateInfo`, `VkImage`, `VkVideoEncodeH265QuantizationMapCapabilitiesKHR`, `VkGetPhysicalDeviceFeatures2`, `VkCmdResolveImage`, `VkSwapchainPresentScalingCreateInfoKHR`, `VkSamplerBlockMatchWindowCreateInfoQCOM`, `EndRenderingKHR`, `GetQueueFamilyDataGraphEngineOperationPropertiesARM`, `DestroyDataGraphPipelineSessionARM`, `NeutralChromaIndicationFlag`, `DestroyDebugReportCallbackEXT`

Mutated violating names (all rejected): `9VkAttachmentFeedbackLoopInfoEXT`, `9VkGetAccelerationStructureBuildSizesKHR`, `9GetMemoryProperties`, `9VkPhysicalDeviceRGBA10X6FormatsFeaturesEXT`, `9StdVideoH265SubLayerHrdParameters`, `9VkPhysicalDeviceAttachmentFeedbackLoopLayoutFeaturesEXT`, `9GetDisplayPlaneCapabilities2KHR`, `9VkSetGpaDeviceClockModeAMD`, `9VkSwapchainCreateInfoKHR`, `9VkVideoFormatAV1QuantizationMapPropertiesKHR`, `9VkCmdDrawIndexedIndirect`, `9CreateSwapchainKHR`, `9UpdateDescriptorSetWithTemplateKHR`, `9VkBindSparseInfo`, `9VkCmdWriteTimestamp2KHR`, `9VkPhysicalDeviceCopyMemoryIndirectFeaturesNV`, `9WeightedPredFlag`, `9GetPipelinePropertiesEXT`, `9GetPipelineExecutableStatisticsKHR_Count`, `9StdVideoEncodeH264WeightTable`

| type | `^(Vk|StdVideo|Vulkan|IVulkan|VK)[A-Za-z0-9]*$|^[A-Z][A-Za-z0-9]*Extensions$|^[A-Z][A-Za-z0-9]*FunctionTable$` | 2723 | 30 | 20/20 |

Samples (30): `VkDataGraphPipelineNeuralStatisticsCreateInfoARM`, `VkPhysicalDeviceAccelerationStructureFeaturesKHR`, `VkGetPastPresentationTimingEXT`, `VkImageBlit2`, `VkDeviceCreateInfo`, `VkPhysicalDeviceComputeOccupancyPriorityFeaturesNV`, `VkSubmitInfo`, `VkCreatePipelineLayout`, `VkDeviceGroupSwapchainCreateInfoKHR`, `VkPhysicalDeviceMultiDrawFeaturesEXT`, `VkPhysicalDeviceImageProcessingPropertiesQCOM`, `VkExternalMemoryFeatureFlagsNV`, `VkCreateQueryPool`, `VkPhysicalDeviceAttachmentFeedbackLoopLayoutFeaturesEXT`, `VkBorderColor`, `VkCmdSetEvent`, `VkGetBufferOpaqueCaptureAddress`, `VkAcquireDrmDisplayEXT`, `VkImportAndroidHardwareBufferInfoANDROID`, `VkTilePropertiesQCOM`, `VkResolveImageFlagsKHR`, `VkBuildAccelerationStructureModeKHR`, `StdVideoDecodeH264ReferenceInfoFlags`, `VkShaderInstrumentationARM`, `VkCmdDispatch`, `VkGetWinrtDisplayNV`, `VkPhysicalDeviceMemoryDecompressionPropertiesEXT`, `VkCmdCopyMemoryToAccelerationStructureKHR`, `VkDataGraphOpticalFlowImageFormatInfoARM`, `VkGetDescriptorSetLayoutSupport`

Mutated violating names (all rejected): `9VkCmdSetBlendConstants`, `9VkDestroyIndirectExecutionSetEXT`, `9VkDeviceQueueGlobalPriorityCreateInfo`, `9VkGetPrivateData`, `9VkPipelineRobustnessBufferBehavior`, `9VkSurfacePresentScalingCapabilitiesKHR`, `9VkDestroyOpticalFlowSessionNV`, `9VkGetMicromapBuildSizesEXT`, `9VkDataGraphPipelinePropertyARM`, `9VkInitializePerformanceApiInfoINTEL`, `9VkCmdDrawIndexedIndirect`, `9VkClusterAccelerationStructureBuildTriangleClusterTemplateInfoNV`, `9VkRayTracingLssPrimitiveEndCapsModeNV`, `9VkBaseInStructure`, `9VkDeviceAddressBindingCallbackDataEXT`, `9VkCmdSetVertexInputEXT`, `9VkExternalMemoryBufferCreateInfo`, `9VkMemoryAllocateInfo`, `9VkCmdInsertDebugUtilsLabelEXT`, `9VkXlibSurfaceCreateInfoKHR`

## Brutal.Jolt

| Rule | Pattern | Matched | Sampled | Mutations rejected |
| --- | --- | ---: | ---: | ---: |
| constant | `^[A-Z][A-Za-z0-9]*$` | 12 | 12 | 12/12 |

Samples (12): `Length`, `Length`, `Length`, `Length`, `Length`, `Length`, `Length`, `Length`, `Length`, `Length`, `Length`, `Length`

Mutated violating names (all rejected): `9Length`, `9Length`, `9Length`, `9Length`, `9Length`, `9Length`, `9Length`, `9Length`, `9Length`, `9Length`, `9Length`, `9Length`

| enum | `^[A-Z][A-Za-z0-9]*(?:_[A-Za-z0-9]+)*$` | 216 | 30 | 20/20 |

Samples (30): `User6`, `SoftBody`, `TranslationX`, `CalculateInertia`, `Triangle`, `CollideWithAll`, `SwingYLocked`, `TaperedCylinder`, `LocalToBodyCOM`, `UserConvex8`, `User2`, `AllBatchesDone`, `Pyramid`, `Contacts`, `SwingYZFree`, `Distance`, `Box`, `MassAndInertiaProvided`, `FullyConstrained`, `Plane2D`, `Dynamic`, `TranslationY`, `RotationX`, `PositionAndVelocity`, `FLAGS_MATERIAL_MASK`, `ConstraintOrder`, `User4`, `AcceptContact`, `Convex`, `All`

Mutated violating names (all rejected): `9Indeterminate`, `9Cylinder`, `9FullyConstrained`, `9TranslationY`, `9Colliding`, `9PositionAndVelocity`, `9TwistXLocked`, `9CreateBatchIndexed`, `9InAir`, `9Static`, `9UserConvex2`, `9User1`, `9IgnoreBackFaces`, `9UserConvex3`, `9RigidBody`, `9MutableCompound`, `9CanSleep`, `9MaterialColor`, `9Plane`, `9Hinge`

| member | `^[A-Z][A-Za-z0-9]*(?:_[A-Za-z0-9]+)*$` | 9478 | 30 | 20/20 |

Samples (30): `CreateBodyWithID`, `GetDensity`, `HingeConstraintSettings_SetMaxFrictionTorque`, `VehicleCollisionTesterRay_Create`, `Create`, `GetNumPositionStepsOverride`, `GetUserData`, `HasStiffnessOrDamping`, `AddJoint`, `Dispose`, `GetRefCount`, `BodyCreationSettings_GetMaxAngularVelocity`, `CharacterVirtual_GetMaxStrength`, `Ragdoll_GetPose`, `Create`, `SetLeanSpringConstant`, `GetBroadPhaseLayerFilter`, `FixedConstraintSettings_GetPoint2`, `SetLimitsSpringSettings`, `PolyhedronSubmergedVolumeCalculator_AreAllBelow`, `SimShapeFilter_Create`, `GetMaxRPM`, `Create`, `OnStep`, `TaperedCapsuleShape_Create`, `SetLimitsSpringSettings`, `RestoreFromBinaryState`, `Scale`, `JobSystemThreadPool_Create`, `GetDrawSupportingVolume`

Mutated violating names (all rejected): `9GetCharacterPadding`, `9Set`, `9CastRayClosest`, `9Release`, `9MeshShape_GetMaterialIndex`, `9GetEnableSuspensionForcePoint`, `9VehicleTransmissionSettings_GetShiftDownRPM`, `9SwingTwistConstraintSettings_Create`, `9BodyCreationSettings_SetRotation`, `9HingeConstraintSettings_GetMaxFrictionTorque`, `9SaveWithChildren`, `9DecomposePrincipalMomentsOfInertia`, `9GetScale`, `9GetConstraintToBody1Matrix`, `9GetSuspensionForcePoint`, `9VehicleConstraint_GetLocalUp`, `9Create`, `9Create`, `9GetDensity`, `9IsSphere`

| type | `^[A-Z][A-Za-z0-9]*$` | 419 | 30 | 20/20 |

Samples (30): `ManagedStateRecorderFilter`, `RayCastSettings`, `ShapeFilter`, `VehicleConstraint`, `IDToSharedSettingsMap`, `CollisionCollectorTraitsCastShape`, `LinearCurve`, `QuadTree`, `VehicleController`, `TransmissionMode`, `MutableCompoundShape`, `PhysicsStepListenerContext`, `BuildQuality`, `FPFlushDenormals`, `CompoundShapeSettings`, `OffsetCenterOfMassShape`, `DualAxisConstraintPart`, `NativeSpanView`, `Skeleton`, `RotationFlags`, `BroadPhaseBruteForce`, `CharacterVsCharacterCollisionSimple`, `SubShapeSettings`, `StreamOutWrapper`, `JobSystemSingleThreaded`, `ContactListener`, `SoftBodyContactListener`, `TaperedCylinderShape`, `DrawSettings`, `RodStretchShear`

Mutated violating names (all rejected): `9BroadPhaseLayerInterfaceMask`, `9TaperedCapsuleShapeSettings`, `9ManagedBodyDrawFilter`, `9RayInvDirection`, `9SubShape`, `9Mapping`, `9ConvexShapeSettings`, `9ManagedShapeFilter`, `9VertexAttributes`, `9PointConstraintPart`, `9FixedConstraint`, `9VehicleTrack`, `9TaperedCapsuleShape`, `9CharacterBase`, `9Edge`, `9SwingTwistConstraintSettings`, `9DistanceConstraint`, `9ManagedSoftBodyContactListener`, `9ListenerContactValue`, `9LargeIslandSplitter`

## Brutal.ImGui

| Rule | Pattern | Matched | Sampled | Mutations rejected |
| --- | --- | ---: | ---: | ---: |
| constant | `^[A-Z][A-Z0-9_]*$` | 4 | 4 | 4/4 |

Samples (4): `IMGUI_PAYLOAD_TYPE_COLOR_4F`, `IMGUI_VERSION_NUM`, `IMGUI_PAYLOAD_TYPE_COLOR_3F`, `IMGUI_VERSION`

Mutated violating names (all rejected): `9IMGUI_VERSION_NUM`, `9IMGUI_VERSION`, `9IMGUI_PAYLOAD_TYPE_COLOR_3F`, `9IMGUI_PAYLOAD_TYPE_COLOR_4F`

| enum | `^[A-Za-z_][A-Za-z0-9_]*$` | 691 | 30 | 20/20 |

Samples (30): `None`, `ViewportsEnable`, `NoHeaderWidth`, `NoBordersInBodyUntilResize`, `NoPreview`, `Keypad1`, `None`, `HeightLarge`, `DrawLinesFull`, `Selected`, `GamepadL1`, `TabBarBorderSize`, `F22`, `RendererHasVtxOffset`, `None`, `ResizeNS`, `ScrollLock`, `HighlightHoveredColumn`, `V`, `ChildWindow`, `OwnedByApp`, `NoSavedSettings`, `ClearOnClickVoid`, `PreferSortAscending`, `NoHeaderLabel`, `F17`, `PopupBorderSize`, `F1`, `NoAssumedClosure`, `Button`

Mutated violating names (all rejected): `9NoNavInputs`, `9Logarithmic`, `9Ascending`, `9MenuBar`, `9S8`, `9Hand`, `9AlphaPreviewHalf`, `9ResizeGrip`, `9TextDisabled`, `9DownArrow`, `9NoTitleBar`, `9GamepadR3`, `9_6`, `9R`, `9PlotHistogram`, `9RightShift`, `9AlwaysAutoResize`, `9TextSelectedBg`, `9TextInput`, `9CallbackEdit`

| field | `^[A-Za-z_][A-Za-z0-9_]*$` | 858 | 30 | 20/20 |

Samples (30): `DownDuration`, `Items`, `TabCloseButtonMinWidthUnselected`, `DragDropSourceFrameCount`, `X0`, `DisplayStart`, `TexRef`, `WheelingWindow`, `PackId`, `Renderer_SwapBuffers`, `DebugLocateId`, `FontLoaderData`, `TempBuffer`, `Codepoint`, `LastItemData`, `NavLayer`, `ItemsCount`, `UserData`, `InputEventsNextMouseSource`, `SettingsDirtyTimer`, `_VtxWritePtr`, `NavWindow`, `DataTypeZeroValue`, `PlatformHandle`, `BackendRendererUserData`, `DragDropMouseButton`, `DisplayPos`, `HoveredWindowUnderMovingWindow`, `Platform_ShowWindow`, `LogNextSuffix`

Mutated violating names (all rejected): `9AppFocusLost`, `9GlyphMinAdvanceX`, `9EventFlag`, `9FramePadding`, `9DisplaySafeAreaPadding`, `9SettingsHandlers`, `9WorkSize`, `9x`, `9BackendRendererName`, `9BytesPerPixel`, `9NavInputSource`, `9ParentViewportId`, `9WantCaptureMouse`, `9GlyphExcludeRanges`, `9ConfigDebugBeginReturnValueLoop`, `9BeginComboDepth`, `9PreserveOrder`, `9TexRef`, `9HoveredIdPreviousFrameItemCount`, `9TableAngledHeadersAngle`

| member | `^[A-Z][A-Za-z0-9]*(?:_[A-Za-z0-9]+)*$` | 1261 | 30 | 20/20 |

Samples (30): `TreePop`, `EndListBox`, `IsNull`, `IsItemDeactivatedAfterEdit`, `DestroyContext`, `GetScrollY`, `SetNextItemStorageID`, `SliderFloat4`, `ImGuiSelectionExternalStorage_ApplyRequests`, `ShowIDStackToolWindow`, `EndDragDropSource`, `GetColorU32`, `PushID_0`, `CheckboxFlags_0`, `SliderFloat4`, `GetStyleColorName`, `EndDragDropSource`, `PathFillConcave`, `InputScalar`, `Begin`, `InvisibleButton`, `Value_1`, `AddFontFromMemoryCompressedBase85TTF`, `GetCursorPos`, `TableGetHoveredColumn`, `ImDrawCmdPtr`, `BeginTable`, `SetNextFrameWantCaptureKeyboard`, `ImDrawList_PathLineTo`, `SetWindowCollapsed`

Mutated violating names (all rejected): `9ImDrawList_AddQuadFilled`, `9EndTabBar`, `9IsNull`, `9ImFontGlyphRangesBuilder_AddText`, `9SetTexID`, `9SetNextFrameWantCaptureKeyboard`, `9NextColumn`, `9SetScrollFromPosY`, `9PopID`, `9Clear`, `9IsNull`, `9SetNextWindowSize`, `9InputInt`, `9SetWindowFocus`, `9BeginDragDropTarget`, `9BeginMenu`, `9PopItemFlag`, `9ImDrawData_AddDrawList`, `9ImDrawList_OnChangedTexture`, `9ColorButton`

| property | `^[A-Za-z_][A-Za-z0-9_]*$` | 887 | 30 | 20/20 |

Samples (30): `FontBakedDestroy`, `Platform_SetWindowTitle`, `NavMoveResultLocal`, `Platform_GetWindowSize`, `LockDisableResize`, `ActiveIdUsingNavDirMask`, `Name`, `RasterizerDensity`, `IniFilename`, `FramerateSecPerFrame`, `Ptr`, `NavInputSource`, `ComboPreviewData`, `Height`, `NavFocusScopeId`, `ItemFlagsStack`, `_Current`, `DrawListSharedDatas`, `ItemSpacing`, `TreeLinesFlags`, `ColorEditSavedID`, `Size`, `Ptr`, `SpecsDirty`, `FramebufferScale`, `GlyphMaxAdvanceX`, `Textures`, `_TextureStack`, `GlyphOffset`, `DragDropWithinTarget`

Mutated violating names (all rejected): `9FontSizeBase`, `9WantCaptureMouseUnlessPopupClose`, `9DragDropAcceptIdCurrRectSurface`, `9CmdListsCount`, `9FontBakedLoadGlyph`, `9U0`, `9Platform_GetWindowSize`, `9MouseClicked`, `9FontDefault`, `9GlyphOffset`, `9DockNodeWindowMenuHandler`, `9PlatformRequestMove`, `9uv1`, `9DragDropPayloadBufHeap`, `9CircleTessellationMaxError`, `9Flags`, `9AntiAliasedFill`, `9U1`, `9DisplayPos`, `9PackContext`

| type | `^(Im|stb|stbrp)[A-Za-z0-9]*(?:_[0-9]+)?$|^[A-Z][A-Za-z0-9]*(?:_[0-9]+)?$` | 156 | 30 | 20/20 |

Samples (30): `ImFontAtlasRectPtr`, `ImFontFlags`, `ImFontAtlas`, `ImFontAtlasBuilderPtr`, `ImGuiMouseSource`, `ImDrawCmdHeaderPtr`, `ImGuiItemFlags`, `ImGuiStyle`, `ImDrawList`, `ImFontPtr`, `ImGuiStorageExtensions`, `ImGuiViewport`, `ImGuiConfigFlags`, `ImGuiTableBgTarget`, `ImGuiPlatformIO`, `ImGuiDir`, `ImTextureRefPtr`, `ImFontGlyphRangesBuilderPtr`, `ImDrawListExtensions`, `ImGuiListClipperPtr`, `ImGuiColorEditFlags`, `ImGuiTableColumnFlags`, `ImGuiBackendFlags`, `ImGuiComboFlags`, `ImGuiTableSortSpecs`, `ImGuiStoragePair`, `ImDrawChannel`, `Bool8_5`, `ImFontBaked`, `ImFontAtlasRect`

Mutated violating names (all rejected): `9ImFontLoader`, `9ImGuiTableSortSpecsPtr`, `9ImGuiKey`, `9ImFontConfig`, `9ImDrawCallback`, `9ImGuiMemAllocFunc`, `9ImGuiStyle`, `9ImGuiDir`, `9ImGuiPayload`, `9ImGuiSelectionExternalStorage`, `9ImGuiHoveredFlags`, `9ImGuiStyleExtensions`, `9ImTextureDataPtr`, `9ImGuiContextPtr`, `9ImGuiCol`, `9ImFontGlyphRangesBuilderExtensions`, `9ImGuiListClipper`, `9ImDrawFlags`, `9ImFontPtr`, `9ImGuiTableFlags`

## Brutal.Fmod

| Rule | Pattern | Matched | Sampled | Mutations rejected |
| --- | --- | ---: | ---: | ---: |
| enum | `^[A-Z][A-Za-z0-9]*$` | 889 | 30 | 20/20 |

Samples (30): `Cutoff`, `TypeTrace`, `Normal`, `GeometryUseClosest`, `Standard`, `Profiler`, `TopFrontRight`, `GainCh7`, `ErrInternal`, `ChannelControlDspHead`, `Id`, `Default`, `Cutoff`, `Ch8`, `Mixer`, `Current`, `ErrStudioNotLoaded`, `AThreshold`, `ErrPluginMissing`, `OverallGain`, `Connecting`, `Core4`, `TopBackRight`, `Winsonic`, `Core13`, `Rect`, `Rate`, `OverallGain`, `Default`, `AMode`

Mutated violating names (all rejected): `9SkipBankLoad`, `9Analyzing`, `9OggVorbis`, `9Mod`, `9ErrDspNotFound`, `9Diffusion`, `9Mono`, `9Pitch`, `9MultibandEq`, `9BackRight`, `9Flange`, `9UseSidechain`, `9WavWriter`, `9LoadMemoryPoint`, `9AFrequency`, `9GainCh5`, `9SoundGroup`, `9OutputCh1`, `9Threshold`, `9PostMix`

| member | `^[A-Z][A-Za-z0-9]*$` | 2153 | 30 | 20/20 |

Samples (30): `GetPlaybackState`, `GetParameterData`, `SoundPcmSetPosCallbackPtr`, `GetUserData`, `OutputReadFromMixerFuncPtr`, `InstanceType`, `TryGetVcaList`, `GetParameterLabelByName`, `Bar`, `SystemSetCallback`, `ChannelGroupGetParentGroup`, `TryUnloadSampleData`, `Reverb3dGet3dAttributes`, `CommandQueueSize`, `GetLoopPoints`, `Free`, `GetAdvancedSettings`, `TryGetParameterLabelByIndex`, `BusSetPaused`, `TryReset`, `TryGetUserData`, `SoundGroupGetSystemObject`, `TryThreadSetAttributes`, `GetChannelGroup`, `GetId`, `TryGetNumDrivers`, `CodecCloseCallbackPtr`, `GetLowPassGain`, `SystemGetStreamBufferSize`, `AddDsp`

Mutated violating names (all rejected): `9SetCreateInstanceCallback`, `9Stop`, `9TryGetLength`, `9ChannelGetCurrentSound`, `9TryRelease`, `9SetListenerAttributes`, `9TrySetPan`, `9TryDisconnectAll`, `9GetClock`, `9TryGetParentGroup`, `9Update`, `9GetNumPolygons`, `9GetChannelGroup`, `9TrySetVolume`, `9GetDefaults`, `9TryGetCurrentSound`, `9TryStartCommandCapture`, `9ChannelSet3dDopplerLevel`, `9GetParameterDescriptionById`, `9InclusionListNum`

| type | `^[A-Z][A-Za-z0-9]*$` | 373 | 30 | 20/20 |

Samples (30): `LoadMemoryMode`, `CodecAllocFunc`, `DspType`, `OutputAllocFuncPtr`, `DspFftDownmixType`, `DspMeteringInfo`, `CodecSetPositionCallbackPtr`, `MemoryAllocCallbackPtr`, `DspProcessCallback`, `OutputFreeFunc`, `OutputStopCallback`, `SoundFormat`, `LoadBankFlags`, `DspFreeFunc`, `CodecGetWaveFormatCallback`, `DspPanGetRolloffGainFunc`, `DspPitchshift`, `OutputClosePortCallback`, `CodecFileReadFunc`, `DspReleaseCallback`, `Tag`, `InitFlags`, `OutputCloseCallbackPtr`, `StudioSystemCallback`, `DspParameterOverallGain`, `ThreadStackSize`, `PortIndex`, `CodecWaveFormat`, `DspHighPassSimple`, `DspPanSumMonoToSurroundMatrixFuncPtr`

Mutated violating names (all rejected): `9DspSend`, `9PortIndex`, `9Rolloff3dCallback`, `9InitFlags`, `9CommandInfo`, `9DspReadCallback`, `9OutputAllocFuncPtr`, `9Rolloff3dCallbackPtr`, `9SoundNonBlockCallbackPtr`, `9Fmod`, `9DspPan3dRolloffType`, `9ThreadAffinity`, `9EventCallback`, `9DspCompressor`, `9BufferUsage`, `9ChannelGroup`, `9OutputCopyPortFuncPtr`, `9DspGetSampleRateFuncPtr`, `9CodecAllocFunc`, `9DspConnection`

## Brutal.Sdl

| Rule | Pattern | Matched | Sampled | Mutations rejected |
| --- | --- | ---: | ---: | ---: |
| constant | `^[A-Z][A-Za-z0-9]*$` | 750 | 30 | 20/20 |

Samples (30): `PropSurfaceTonemapOperatorString`, `PropRendererVulkanDevicePointer`, `HintJoystickHapticAxes`, `PlatformMacos`, `HintDisplayUsableBounds`, `HintJoystickHidapiXbox360`, `HintJoystickHidapiSteamdeck`, `PropRendererVulkanSurfaceNumber`, `PropWindowUikitOpenglRenderbufferNumber`, `PropRendererVulkanPresentQueueFamilyIndexNumber`, `HapticSteeringAxis`, `PropAppMetadataUrlString`, `PropRendererCreateVulkanGraphicsQueueFamilyIndexNumber`, `PropFileDialogFiltersPointer`, `PropGpuDeviceCreateFeatureIndirectDrawFirstInstanceBoolean`, `PropRendererCreateVulkanPhysicalDevicePointer`, `PropWindowKmsdrmGbmDevicePointer`, `PropWindowCreateWaylandSurfaceRoleCustomBoolean`, `PropTextureFormatNumber`, `HintVideoSyncWindowOperations`, `HapticReserved2`, `PropDisplayWaylandWlOutputPointer`, `PropRendererHdrEnabledBoolean`, `HintAudioIncludeMonitors`, `HintJoystickRogChakram`, `HintTouchMouseEvents`, `PropTextureCreateWidthNumber`, `WindowUtility`, `PropWindowVivanteWindowPointer`, `PropWindowCreateModalBoolean`

Mutated violating names (all rejected): `9HintEmscriptenKeyboardElement`, `9PropGpuDeviceCreateD3d12SemanticNameString`, `9HintVideoWaylandScaleToDisplay`, `9PropWindowCreateUtilityBoolean`, `9PropAudiostreamAutoCleanupBoolean`, `9PropTextureD3d11TexturePointer`, `9PropGpuDeviceCreatePreferlowpowerBoolean`, `9PropWindowCreateWindowscenePointer`, `9HintX11XcbLibrary`, `9PenInputButton5`, `9PropWindowCreateMaximizedBoolean`, `9PropGpuDeviceCreateVerboseBoolean`, `9PenInputDown`, `9HintJoystickThrottleDevices`, `9HintAudioDiskTimescale`, `9HintGamecontrollertype`, `9PropTextureCreateD3d11TextureVPointer`, `9PropRendererVulkanDevicePointer`, `9PropTextureCreateD3d12TexturePointer`, `9PropTextinputMultilineBoolean`

| enum | `^[A-Z][A-Za-z0-9]*$` | 1500 | 30 | 20/20 |

Samples (30): `Vulkan`, `Hlg`, `End`, `N2`, `Rightparen`, `Astc12x10Float`, `NotAllowed`, `Bc3RgbaUnorm`, `F3`, `ChromaDerivedCl`, `AcExit`, `Tilde`, `Mute`, `Xbgr4444`, `ScreenKeyboardShown`, `Subtract`, `Gamma22`, `F24`, `Resizable`, `Default`, `Unknown`, `Add`, `Softright`, `Bc3RgbaUnormSrgb`, `Unspecified`, `Righty`, `KpComma`, `F23`, `KpVerticalbar`, `Continue`

Mutated violating names (all rejected): `9Linear`, `9Pending`, `9Vertex`, `9GyroL`, `9Less`, `9Argb64Float`, `9N4`, `9ComputeStorageRead`, `9Linelist`, `9SwResize`, `9Capslock`, `9A`, `9Endcall`, `9R`, `9Bc6hRgbUfloat`, `9Front`, `9Count`, `9Argb`, `9Astc6x6UnormSrgb`, `9Astc5x4UnormSrgb`

| field | `^[A-Za-z_][A-Za-z0-9_]*$` | 828 | 30 | 20/20 |

Samples (30): `title`, `num_readonly_storage_textures`, `padding2`, `interval`, `num_candidates`, `flip_mode`, `pressure`, `num_mime_types`, `reserved`, `attack_level`, `axis`, `y`, `reserved`, `eraser`, `sample_count`, `x`, `code`, `padding2`, `which`, `jball`, `timestamp`, `pressure`, `window`, `touchpads`, `timestamp`, `tfinger`, `code`, `timestamp`, `direction`, `buttons`

Mutated violating names (all rejected): `9num_samplers`, `9name`, `9reserved`, `9status`, `9padding3`, `9padding1`, `9transfer_buffer`, `9cdevice`, `9length`, `9offset`, `9period`, `9color_write_mask`, `9sensor`, `9type`, `9button`, `9flip_mode`, `9type`, `9mip_level`, `9pproximity`, `9padding`

| member | `^[A-Z][A-Za-z0-9]*$` | 1837 | 30 | 20/20 |

Samples (30): `GetLogPriority`, `SetLogPriorities`, `ReloadGamepadMappings`, `LoadBMPIO`, `SetWindowHitTest`, `GetButton`, `GetTrayEntryChecked`, `Strlen`, `GetProperties`, `GetGamepadSteamHandle`, `GetWindowPixelDensity`, `CreateEnvironment`, `SetWindowKeyboardGrab`, `GetGamepadAppleSFSymbolsNameForAxis`, `QueryGpuFence`, `RenderClear`, `CreateTraySubmenu`, `SetTLS`, `GetSerial`, `GetWindowFromEvent`, `SetRelativeMouseMode`, `SetRenderViewport`, `GetMinimumSize`, `SetWindowFillDocument`, `GetBall`, `UnmapGpuTransferBuffer`, `GetAudioPlaybackDevices`, `AddGamepadMappingsFromFile`, `UpdateWindowSurfaceRects`, `FilterEvents`

Mutated violating names (all rejected): `9SetRenderClipRect`, `9GetWindowTitle`, `9HasSSE2`, `9RumbleGamepadTriggers`, `9GetJoystickName`, `9SetRenderDrawColor`, `9DestroyCondition`, `9ConvertAudioSamples`, `9GetTextureAlphaMod`, `9TryLockSpinlock`, `9CreateWindowWithProperties`, `9RumbleGamepadTriggers`, `9HidClose`, `9PeepEvents`, `9GetGamepadPathForID`, `9GetGamepadFirmwareVersion`, `9GetRendererFromTexture`, `9GetNumTouchpadFingers`, `9GetPixelDensity`, `9UpdateSurfaceRects`

| type | `^Sdl[A-Za-z0-9]*$|^[A-Z][A-Za-z0-9]*$` | 281 | 30 | 20/20 |

Samples (30): `SdlRenderer`, `SdlMainThreadCallback`, `SdlArrayOrder`, `SdlClipboardEvent`, `SdlInitFlags`, `SdlGpuTransferBufferLocation`, `SdlCommonEvent`, `SdlRenderEvent`, `PInvoke`, `SdlCameraPermissionState`, `SdlGpuTextureUsageFlags`, `SdlAssertData`, `SdlFlipMode`, `SdlFileDialogType`, `SdlGpuTextureTransferInfo`, `SdlGpuSwapchainComposition`, `SdlJoyDeviceEvent`, `SdlCursor`, `SdlGpuCubeMapFace`, `SdlGpuTextureSamplerBinding`, `SdlGpuBufferLocation`, `SdlEventType`, `SdlGamepadTouchpadEvent`, `SdlKeycode`, `SdlHapticEffect`, `SdlGpuVertexBufferDescription`, `SdlPathInfo`, `SdlPenAxis`, `SdlGpuVertexInputState`, `SdlTimerCallback`

Mutated violating names (all rejected): `9SdlPathType`, `9SdlGpuTextureCreateInfo`, `9SdlGpuSamplerAddressMode`, `9SdlVirtualJoystickSensorDesc`, `9SdlQuitEvent`, `9Init`, `9SdlDropEvent`, `9SdlSensorType`, `9SdlMouseButtonEvent`, `9Keyboard`, `9SdlAudioStream`, `9SdlGpuVertexBufferDescription`, `9SdlPixelType`, `9SdlMessageBoxData`, `9SdlCameraPermissionState`, `9SdlPixelFormat`, `9SdlDisplayMode`, `9SdlIOWhence`, `9SdlWindowEvent`, `9Gamepad`

