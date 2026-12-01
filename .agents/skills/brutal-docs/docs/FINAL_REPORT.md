# BRUTAL documentation final report

Generated: 2026-10-28. All 48 package entries are covered. Every managed-source library has a concept page, API page, generated type index, and sample, except `Brutal.Maths`, which is documented inside the `numerics` family. Native-only `Brutal.FreeType`, `Brutal.ZLib`, and `*.Native` packages have no managed pages. Coverage is tracked in `PACKAGES.md` and `STATUS.md`. Samples run against pinned packages because the checkout has no project files.

## Totals

| Metric | Count |
| --- | ---: |
| Verified tag occurrences in `docs/` | 4,174 |
| Unverified items | 103 |
| Unverified, blocked by absent environment | 20 |
| Unverified, not deterministically testable | 83 |
| Unverified, still testable | 0 |
| Kept inferences | 37 |
| Known discrepancies | 34 |
| Documentation samples | 38 |
| Samples exiting 0 (including documented skips) | 38 |
| Package entries with version/nuspec/range coverage | 48 / 48 |

The Verified count is the number of `**Verified**` tag occurrences, not a deduplicated claim count. Unverified counts are rows in `docs/STATUS.md`. Inferences are rows in `docs/INFERENCES.md`. Known discrepancies are rows in `STATUS.md`.

## Inference triage

| Action | Rows |
| --- | ---: |
| Converted to sample assertions | 23 |
| Dropped with a reason | 25 |
| Kept with a reason and attempted test | 37 |
| **Total** | **85** |

The kept rows name the test attempted and why it is not deterministic. Converted rows no longer appear in `INFERENCES.md`; their assertions are in `samples/Docs/`.

## Verification pass

All testable Unverified rows were exercised by sample assertions or reclassified.

- **Verified:** 0 remain in the testable bucket. The new waves covered Vulkan, Jolt, ImGui, Glfw, Monitor.Host, Slang, Box2D, Gli, SDL_ttf, RakNet, localization, stb, ShaderC, OpenAL, SDL, Texture.Abstractions, Meshoptimizer, KTX, SDL_image, SDL_mixer, and TextureFormat/VkFormat mapping.
- **Blocked:** 20 rows need hardware, software, another platform, or a native component that is absent: FMOD runtime, RenderDoc, GPU backend/FreeType chains, a terminal, display-driver branches, and unavailable codecs.
- **Not deterministically testable:** 83 rows are unsafe (use-after-free, double free, null function-pointer crash), racy, ABI/layout facts without native headers, or provenance/metadata with no runtime behavior.

No assertion was weakened and no naming rule was loosened.

## Samples

| Result | Count |
| --- | ---: |
| Exit 0 | 38 |
| `SKIPPED` with missing native | 1 (`DocsFmod.cs`, exit 0) |
| Failures | 0 |

## Package coverage

All **48 / 48** package entries have version, nuspec dependency, and restore checks. Add-on pages and samples exist for `Brutal.Sdl.Image`, `Brutal.Sdl.Ttf`, `Brutal.Sdl.Mixer`, and `Brutal.RenderDoc.ImGui`. The only skipped items are native-only runtime packages and the out-of-checkout `Brutal.Monitor.Subprocess` binary.

## What could not be completed

- **20 blocked Unverified items.** They are listed in `STATUS.md` with the exact missing runtime, platform, or device.
- **83 not-testable Unverified items.** They are unsafe, racy, ABI-only, or metadata-only. `STATUS.md` gives the reason for each.
- **Source cannot be built from this checkout.** There is no `.sln`, `.csproj`, or shared build props. Samples are file-based apps against NuGet packages.
- **Native behavior without a native runtime** stays Unverified. The FMOD native path did not execute. RenderDoc did not load. GPU/FreeType backend paths were not run.

## Checks

| Check | Result |
| --- | --- |
| `python docs/tools/compare_all.py` | Exit 0; 48 libraries; 0 kind mismatches; 1,083 package-only members; 0 checkout-only members |
| Link check | 0 broken links |
| Table-shape check | 0 malformed tables |
| Naming mutation tests | All rules across Vulkan, Jolt, ImGui, Fmod, Sdl reject mutations |
| Naming validator | Vulkan 45, Jolt 17, ImGui 6, Fmod 0, Sdl 0 exceptions |
| P/Invoke native names | Vulkan 4 exact; Jolt 3,133 exact + 87 contract; Fmod 0 exact + 575 contract; 0 unexplained |
| Fmod naming buckets | 575 native-validated; 2,883 rule-only; 0 exempt; denominator 3,458 |
| All 38 samples | Exit 0; FMOD sample skipped native branch |
