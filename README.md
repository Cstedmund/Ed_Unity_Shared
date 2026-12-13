# Ed Unity Shared (`com.ed.unityshared`)

Single source of truth for scripts shared across the OUP projects (NJSCI / JELT / Geog).
Project-specific `_Core` / `_ToolBox` / `ARXR` code does **not** belong here.

## Install

Git URL (in the project's `Packages/manifest.json`):

```json
"com.ed.unityshared": "https://github.com/Cstedmund/Ed_Unity_Shared.git"
```

Local development (path is relative to the project's `Packages` folder):

```json
"com.ed.unityshared": "file:../../Ed_Unity_Shared"
```

## Namespace

Every script is in **`namespace Porkychopie`**. In consumer scripts:

```csharp
using Porkychopie;
```

This is required for the extension methods too (`EdUtil`, `LeanTweenUtil`, `DrowsyLogger`,
`CanvasExtensions`, `MaterialExten`, `EventTriggerExt`).

> Inside this package the `Porkychopie.Tooltip` class shadows `UnityEngine.Tooltip`, so the
> inspector attribute must be written as `[UnityEngine.Tooltip("...")]` (53 occurrences were
> updated). Keep that in mind when adding scripts to the package.

## Requirements

The package has **no `dependencies` in `package.json`** (UPM cannot install Asset Store
assets, and package `dependencies` only support registry packages). Install these manually
in the consuming project:

| Dependency | Needed for | How to get it |
|---|---|---|
| Unity Input System (`com.unity.inputsystem`) | input, camera, tooltip | Package Manager |
| TextMeshPro | text-based UI | Unity 6: bundled with `com.unity.ugui` |
| **TEXDraw** | `Tooltip`, `LocalizeLanguage`, `DelayEnable` | Asset Store (manual import) |
| **LeanTween** | tween helpers, UI animations | Asset Store / [github.com/DentedPixel/LeanTween](https://github.com/DentedPixel/LeanTween) |
| **NaughtyAttributes** | `Editor/ConvertScript` only | Asset Store / GitHub |

Optional registry-only deps can be auto-installed by adding them to `package.json`:

```json
"dependencies": {
  "com.unity.inputsystem": "1.19.0"
}
```

(none are declared today, to avoid pinning versions in every consumer project)

## Scripts by dependency

No external dependency (safe to use anywhere):

- `Camera/LookAtCamera`, `Camera/LookAtCameraYonly`, `Camera/ScaleObjWithCamDist`
- `Debug/ScreenLogger`, `Debug/UniFPSCounter`
- `Editor/BakeAnimationEveryFrame`
- `Generate/CircleDrawer`, `Generate/CircleDrawerArc`
- `UI/HoverOutlineObj`, `UI/RectTranFitter`, `UI/SwapSprite`, `UI/WebGLFullscreen`
- `UI/Localization/LocalizeLanguageObject`, `UI/Localization/LocalizeSpriteLinkBtn`
- `Utilities/CanvasExtensions`, `Utilities/DrowsyLogger`, `Utilities/MaterialExten`

Requires **Input System**:

- `Camera/CameraMovement`, `Input/InputDeviceDetector`, `Input/TouchGestureInput`,
  `Utilities/EventTriggerExt`

Requires **TEXDraw**:

- `UI/DelayEnable`, `UI/Localization/LocalizeTextDrawLanguage`

Requires **LeanTween**:

- `Camera/LeanCameraToAnchor`, `GameObject/PopUpAnim`, `UI/FadeCanvsGrp`,
  `UI/OnHoverBtnEnlarge`, `UI/OnHoverBtnTransparent`, `UI/UIExpandCollapse`,
  `Utilities/LeanTweenUtil`, `Utilities/EdUtil`

Requires **TextMeshPro**:

- `UI/SwapText`, `UI/VersonNumber`

Requires **TEXDraw + TextMeshPro**:

- `UI/Tooltip` (also Input System), `UI/Localization/LocalizeLanguage`

Requires **TEXDraw + TextMeshPro + NaughtyAttributes**:

- `Editor/ConvertScript`

## Missing dependencies

The package ships **without an `.asmdef`**, so its scripts compile into the project's
`Assembly-CSharp`. That means a missing dependency breaks the whole assembly:

- Missing TEXDraw → `CS0246 TexDrawLib`
- Missing LeanTween → `CS0246 LTDescr / LeanTweenType`
- Missing TMP → `CS0246 TMPro`

Either install the dependency, or delete the affected `.cs` **and** `.cs.meta` from
`Packages/com.ed.unityshared/Runtime/...` after embedding the package locally.

## Rules

- Update the package first, then let projects consume the same version.
- Keep `.meta` files stable and in sync with the `.cs` files. A regenerated `.meta` means a
  new GUID, which breaks every scene/prefab component that points at the old one.
- Never keep a second copy of the same script inside a project's `Assets` while the package
  is installed — duplicate GUIDs cause `GUID conflict` errors.
- Migrating an existing project is a **GUID-by-GUID** operation, not a file copy: only delete
  a project-side copy when its `.meta` GUID is identical to the package copy's GUID.
  Because of this, existing projects (NJSCI, JELT, Geog) keep their own copies for now;
  the package is intended for new projects.
