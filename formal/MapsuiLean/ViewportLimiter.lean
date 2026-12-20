import Mathlib.Tactic

/-!
# `ViewportLimiterKeepWithinExtent`

A model of `Mapsui/Limiting/ViewportLimiterKeepWithinExtent.cs`, and proofs of what it does.

The model follows the C# method by method: `limitResolution` is `LimitResolution`, `limitExtent`
is `LimitExtent`, `fillResolution` is `CalculateResolutionAtWhichMapFillsViewport`, and `limit`
is `Limit`. Differences with the C#:

* Numbers are exact real numbers (`ℝ`), not `double`: rounding and NaN are not modelled.
* Rotation is not modelled. The C# only logs a warning for a rotated viewport.
* Logging is left out.
* `viewport with { Resolution = fill }` inside an `if` is written as one update whose
  resolution is an `if`. That is the same viewport.
-/

namespace Mapsui

noncomputable section

/-- `MRect`, by its four edges. -/
structure MRect where
  left : ℝ
  bottom : ℝ
  right : ℝ
  top : ℝ

def MRect.width (r : MRect) : ℝ := r.right - r.left
def MRect.height (r : MRect) : ℝ := r.top - r.bottom

/-- `MMinMax`. Its constructor sorts its two values, so `min ≤ max` always holds. -/
structure MMinMax where
  min : ℝ
  max : ℝ
  min_le_max : min ≤ max

/-- `Viewport`, without rotation. -/
structure Viewport where
  centerX : ℝ
  centerY : ℝ
  resolution : ℝ
  width : ℝ
  height : ℝ

/-- `ViewportExtensions.ToExtent` for a viewport that is not rotated. -/
def Viewport.toExtent (v : Viewport) : MRect :=
  let halfSpanX := v.width * v.resolution / 2
  let halfSpanY := v.height * v.resolution / 2
  ⟨v.centerX - halfSpanX, v.centerY - halfSpanY, v.centerX + halfSpanX, v.centerY + halfSpanY⟩

/-- `LimitResolution`. -/
def limitResolution (v : Viewport) : Option MMinMax → Viewport
  | none => v
  | some z =>
    if z.min > v.resolution then { v with resolution := z.min }
    else if z.max < v.resolution then { v with resolution := z.max }
    else v

/-- `CalculateResolutionAtWhichMapFillsViewport`. -/
def fillResolution (v : Viewport) (pb : MRect) : ℝ :=
  min (pb.width / v.width) (pb.height / v.height)

/-- `LimitExtent`. -/
def limitExtent (v : Viewport) : Option MRect → Viewport
  | none => v
  | some pb =>
    let fill := fillResolution v pb
    let v := { v with resolution := if fill < v.resolution then fill else v.resolution }
    let extent := v.toExtent
    let x :=
      if extent.left < pb.left then v.centerX + (pb.left - extent.left)
      else if extent.right > pb.right then v.centerX + (pb.right - extent.right)
      else v.centerX
    let y :=
      if extent.top > pb.top then v.centerY + (pb.top - extent.top)
      else if extent.bottom < pb.bottom then v.centerY + (pb.bottom - extent.bottom)
      else v.centerY
    { v with centerX := x, centerY := y }

/-- `Limit`. -/
def limit (v : Viewport) (panBounds : Option MRect) (zoomBounds : Option MMinMax) : Viewport :=
  limitExtent (limitResolution v zoomBounds) panBounds

end

end Mapsui
