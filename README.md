# Animate With Scripts

Unity package of ready-made, pooled UI/world animations driven by code: items flying to a counter, toasts, floating stat numbers, popup images, sprite motions, and inspector-driven auto-motions.

## Requirements

PrimeTween 1.5.3 (`com.kyrylokuzyk.primetween`) from npm. The package lists it as a dependency, so the project needs the `com.kyrylokuzyk` scoped registry. The package animates with PrimeTween; scripts that drive it use `using PrimeTween;`.

## Installation

Project Settings → **Package Manager** → add the scoped registry (`npmjs`, `https://registry.npmjs.org`, scope `com.kyrylokuzyk`), then install the package by git URL as before.

Package Manager → **+** → **Add package from git URL…**:

```
https://github.com/NamPhuThuy/UP-AnimateWithScripts.git
```

Or add it to `Packages/manifest.json`:

```json
{
  "scopedRegistries": [
    {
      "name": "npmjs",
      "url": "https://registry.npmjs.org",
      "scopes": ["com.kyrylokuzyk"]
    }
  ],
  "dependencies": {
    "com.kyrylokuzyk.primetween": "1.5.3",
    "com.namphuthuy.animatewithscripts": "https://github.com/NamPhuThuy/UP-AnimateWithScripts.git"
  }
}
```

Append `#<commit hash>` to the URL to pin a version.

## Animations

| Type | Script | What it does |
|------|--------|--------------|
| `ITEM_FLY` / `ITEM_FLY_WS` | `Anim_ItemFly` / `Anim_ItemFly_WS` | Items fly along Bezier paths to a target (UI or world space), counting up its value |
| `TOAST` | `Anim_Toast` | Short on-screen text message |
| `TOAST_WORLD_SPACE` | `Anim_Toast_WorldSpace` | Floating 3D text (FLASH / FLOAT styles) |
| `TOAST_IMAGE` | `Anim_Toast_Image` | Popup image in UI space |
| `TOAST_STAT_HORIZONTAL` / `TOAST_STAT_BIG_ICON` | `Toast_Stat` | Stat change popup with icon |
| `SPRITE_MOTION` | `Anim_SpriteMotion` | Rotate / spin / pulse a 2D sprite |

Play one through the manager:

```csharp
AnimationManager.Ins.Play(new ToastArgs { message = "Level Up!" });
// or shortcuts: PlayBasicPopupText, PlayBasicWorldToast, PlayBasicToastImage, PlayBasicToastStat
```

## Auto-motions

Add `AutoMove`, `AutoSwing`, `AutoRotate`, `AutoSpin` or `AutoScale` (and their `*Rect` UI versions) to an object; they play on Enable/Start and are set up in the inspector.

## Core scripts

- `AnimationManager` — singleton that pools and plays animations
- `AnimationBase` — base class of every animation
- `AnimationCatalog` — ScriptableObject listing the animation prefabs
- `IAnimationArgs` — argument structs for each animation
- `BezierCurveHelper` — Bezier path helpers
- `CatmullRomPathHelper` — constant-speed Catmull-Rom path used by the item flights
