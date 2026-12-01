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

The licence text of each package is in its `LICENSE.md`, which Unity keeps under `Library/PackageCache/` after the package is installed. The Unity Companion License: <http://www.unity3d.com/legal/licenses/Unity_Companion_License> (the address given in each package's `LICENSE.md`).
