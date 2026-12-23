### [2.0.2] - 2026-12-23
## Fixed
- Anim_ItemFly no longer logs "start posi" on every play.
- Anim_ItemFly.ResetValues stops the flight (it threw NotImplementedException); EndFast calls it, so the real text comes back with the final value.
- Anim_ItemFly item sequences belong to the animation: EndFast, Release, limit reuse and a new Play stop them, and they no longer count down the items of the next play.
- Anim_ItemFly lands on the centre of the target rect, whatever its pivot.
- ItemFlyArgs.targetText is optional: without it (or without a TextMeshProUGUI on it) the text swap is off; one of targetInteractTransform / targetText is required.

### [2.0.1] - 2026-12-23
## Fixed
- Anim_ItemFly_WS.prefab and "Anim_ItemFly_WS SpriteItem.prefab" have valid, unique GUIDs (one was 31 characters, the other clashed with com.unity.collab-proxy), so Unity no longer ignores them.

### [2.0.0] - 2026-12-23
## Changed
- Tweens run on PrimeTween 1.5.3 (com.kyrylokuzyk.primetween) instead of DOTween. Install PrimeTween through the npm scoped registry (see README).
- Item flights (Anim_ItemFly, Anim_ItemFly_WS) follow the same Catmull-Rom swerve path at constant speed through the new CatmullRomPathHelper.
- Target punch on item arrival is the same single bump (TweenHelper.PunchScaleOnce).
- Auto-return delay is bound to the animation: if the animation is destroyed first, it is skipped.
- AutoSwing with angles on several axes now follows the quaternion path; single-axis angles are unchanged.
## Breaking
- TweenHelper.Wait1Second / WaitSomeSeconds return PrimeTween.Tween (was DG.Tweening.Tween).
- AnimationBase.tweens is List<PrimeTween.Sequence>; AnimationBase._autoReturnTween is PrimeTween.Tween (protected API).
- Serialized fields keep their values: AutoMove / AutoMoveRect / AutoSwing / AutoRotate `ease` is PrimeTween.Ease; AutoRotate `loopType` is PrimeTween.CycleMode; AutoRotate `rotateMode` is AutoRotate.RotateMode.
- AutoRotate with loopType Yoyo keeps the ease on the way back; pick Rewind for the old (time-reversed) Yoyo.
## Added
- CatmullRomPathHelper, TweenHelper.PunchScaleOnce.

### [1.0.0] - 2025-07-10
## Added
- VFX Popup Text
- VFX Stat Change Text
- VFX Resource Fly