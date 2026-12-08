# Third-party material

Everything in this project that the team did not make itself: packages, assets, sounds, code samples and tutorials. Each entry is recorded on the day it is added, so the thesis bibliography can cite it (thesis rules, section 11).

Packages that come with every new Unity project (the project template and Unity's built-in modules, such as Input System, URP, Test Framework and UI Toolkit) are part of the Unity engine and are cited with Unity itself; they are not listed here one by one.

## Packages

| Name | Package and version | Author | Licence | Source | Added | Why |
| --- | --- | --- | --- | --- | --- | --- |
| Cinemachine | `com.unity.cinemachine` 6.6.0 | Unity Technologies | Unity Companion License | Unity package (built in to the Unity 6.6 Editor), added through the Package Manager | 2026-12-01 | Drives the isometric game camera (see `HowItWorks/pl/05`). |
| Splines | `com.unity.splines` 2.9.1 | Unity Technologies ApS | Unity Companion License | Unity package registry (`https://packages.unity.com`) | 2026-12-01 | Added automatically: Cinemachine needs it. Not used by our code. |
| Mathematics | `com.unity.mathematics` 1.4.0 | Unity Technologies ApS | Unity Companion License | Unity package (built in to the Unity 6.6 Editor) | 2026-12-01 | Added automatically: Splines needs it. Not used by our code. |
| Settings Manager | `com.unity.settings-manager` 2.1.1 | Unity Technologies ApS | Unity Companion License | Unity package registry (`https://packages.unity.com`) | 2026-12-01 | Added automatically: Splines needs it. Editor only. Not used by our code. |
| URP Volumetric Fog | `com.cqf.urpvolumetricfog` 0.5.91 | Cristian Qiu Félez | MIT | <https://github.com/CristianQiu/Unity-URP-Volumetric-Light> (by Oliwier's source list: commit 354ebc5 of 2026-09-07). Embedded package: its files are in `Packages/com.cqf.urpvolumetricfog/` | 2026-12-08 | Volumetric fog in the Mars atmosphere: dust in the air with shafts of sunlight (see `HowItWorks/pl/13`). Came with the Mars map package. Not used by our code. |

The licence text of each Unity package is in its `LICENSE.md`, which Unity keeps under `Library/PackageCache/` after the package is installed. URP Volumetric Fog is embedded, so its `LICENSE.md` (MIT, "Copyright (c) 2024-2026 Cristian Qiu") is in the repository, in the package folder; the MIT licence requires keeping that notice with every copy. The Unity Companion License: <http://www.unity3d.com/legal/licenses/Unity_Companion_License> (the address given in each package's `LICENSE.md`).

## Assets

Textures of the Mars map (see `HowItWorks/pl/13`). All four sets come from Poly Haven (<https://polyhaven.com>) under the CC0 1.0 licence (public domain): free to use, also commercially, and naming the author is not required. We name the authors anyway, for the bibliography. From each set the project holds two 2K (2048 × 2048) JPG images, the colour image (`_diff_`) and the normal map (`_nor_gl_`), in `Assets/underthedome_map/Textures/<set>/`. Oliwier chose and downloaded them while building the map (his source list is dated 2026-12-03).

| Name | Author | Published | Licence | Source | Added | Why |
| --- | --- | --- | --- | --- | --- | --- |
| Red Sand | Rohit Seervi | 2023 | CC0 1.0 | <https://polyhaven.com/a/red_sand> | 2026-12-07 | Terrain: flat ground (sand). Also blended into the rocks. |
| Red Laterite Soil Stones | Amal Kumar | 2022 | CC0 1.0 | <https://polyhaven.com/a/red_laterite_soil_stones> | 2026-12-07 | Terrain: patches of gravel and small stones, also settled on the tops of rocks. |
| Rock Face | Greg Zaal (photography), Dario Barresi (processing) | 2024 | CC0 1.0 | <https://polyhaven.com/a/rock_face> | 2026-12-07 | Steep mountain slopes, boulders, outcrops, rock formations, crater rims. |
| Snow 02 | Rob Tuytel | 2019 | CC0 1.0 | <https://polyhaven.com/a/snow_02> | 2026-12-07 | Frozen water in the craters. |

Poly Haven's licence page: <https://polyhaven.com/license>. The CC0 1.0 text: <https://creativecommons.org/publicdomain/zero/1.0/>. Authors and publication years are taken from each asset's Poly Haven page (read 2026-12-07).

The map itself (geometry, materials, the terrain, sky and ground fog shaders and the two Editor scripts) is the team's own work and is not listed here.
