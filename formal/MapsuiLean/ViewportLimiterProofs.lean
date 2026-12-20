import MapsuiLean.ViewportLimiter

/-!
# What `ViewportLimiterKeepWithinExtent` guarantees

For a viewport that is not rotated and has a positive width and height:

* `limit_keeps_within_panBounds`: after `Limit`, the visible extent lies inside the pan bounds.
* `limit_respects_zoomBounds`: after `Limit`, the resolution lies inside the zoom bounds,
  **provided** the most zoomed-in allowed resolution can still fill the viewport with the pan
  bounds.
* `limit_can_go_below_minZoom`: without that proviso the zoom bounds can be broken.
* `limit_idempotent`: limiting a limited viewport changes nothing, also when the zoom bounds
  are misconfigured.
-/

namespace Mapsui

/-- `e` lies inside `pb`. -/
def MRect.Within (e pb : MRect) : Prop :=
  pb.left ≤ e.left ∧ e.right ≤ pb.right ∧ pb.bottom ≤ e.bottom ∧ e.top ≤ pb.top

/-! ## `LimitResolution` changes only the resolution -/

@[simp] theorem limitResolution_centerX (v : Viewport) (z : Option MMinMax) :
    (limitResolution v z).centerX = v.centerX := by
  cases z with
  | none => rfl
  | some z => simp only [limitResolution]; split_ifs <;> rfl

@[simp] theorem limitResolution_centerY (v : Viewport) (z : Option MMinMax) :
    (limitResolution v z).centerY = v.centerY := by
  cases z with
  | none => rfl
  | some z => simp only [limitResolution]; split_ifs <;> rfl

@[simp] theorem limitResolution_width (v : Viewport) (z : Option MMinMax) :
    (limitResolution v z).width = v.width := by
  cases z with
  | none => rfl
  | some z => simp only [limitResolution]; split_ifs <;> rfl

@[simp] theorem limitResolution_height (v : Viewport) (z : Option MMinMax) :
    (limitResolution v z).height = v.height := by
  cases z with
  | none => rfl
  | some z => simp only [limitResolution]; split_ifs <;> rfl

theorem limitResolution_some_resolution (v : Viewport) (z : MMinMax) :
    (limitResolution v (some z)).resolution =
      if z.min > v.resolution then z.min
      else if z.max < v.resolution then z.max
      else v.resolution := by
  simp only [limitResolution]
  split_ifs <;> rfl

/-- `LimitResolution` on its own does respect the zoom bounds. -/
theorem limitResolution_mem (v : Viewport) (z : MMinMax) :
    z.min ≤ (limitResolution v (some z)).resolution ∧
      (limitResolution v (some z)).resolution ≤ z.max := by
  have := z.min_le_max
  rw [limitResolution_some_resolution]
  split_ifs <;> constructor <;> linarith

/-! ## `LimitExtent` -/

theorem limitExtent_resolution (u : Viewport) (pb : MRect) :
    (limitExtent u (some pb)).resolution =
      if fillResolution u pb < u.resolution then fillResolution u pb else u.resolution :=
  rfl

@[simp] theorem limitExtent_width (u : Viewport) (pb : Option MRect) :
    (limitExtent u pb).width = u.width := by
  cases pb <;> rfl

@[simp] theorem limitExtent_height (u : Viewport) (pb : Option MRect) :
    (limitExtent u pb).height = u.height := by
  cases pb <;> rfl

theorem limitExtent_resolution_le_fill (u : Viewport) (pb : MRect) :
    (limitExtent u (some pb)).resolution ≤ fillResolution u pb := by
  rw [limitExtent_resolution]
  split_ifs with h
  · exact le_refl _
  · exact not_lt.mp h

/-- The horizontal shift in `LimitExtent`, for centre `c` and half span `s`: when the span fits
between `L` and `R`, the shifted span lies between them. -/
private theorem shiftX_within (c s L R : ℝ) (h : 2 * s ≤ R - L) :
    L ≤ (if c - s < L then c + (L - (c - s)) else if c + s > R then c + (R - (c + s)) else c) - s ∧
      (if c - s < L then c + (L - (c - s)) else if c + s > R then c + (R - (c + s)) else c) + s
        ≤ R := by
  split_ifs <;> constructor <;> linarith

/-- The vertical shift in `LimitExtent`. It tests the top before the bottom. -/
private theorem shiftY_within (c s B T : ℝ) (h : 2 * s ≤ T - B) :
    B ≤ (if c + s > T then c + (T - (c + s)) else if c - s < B then c + (B - (c - s)) else c) - s ∧
      (if c + s > T then c + (T - (c + s)) else if c - s < B then c + (B - (c - s)) else c) + s
        ≤ T := by
  split_ifs <;> constructor <;> linarith

/-- The heart of the matter: `LimitExtent` keeps the extent inside the pan bounds. -/
theorem limitExtent_within (u : Viewport) (pb : MRect) (hw : 0 < u.width) (hh : 0 < u.height) :
    (limitExtent u (some pb)).toExtent.Within pb := by
  have hr := limitExtent_resolution_le_fill u pb
  -- The resolution is at most the filling resolution, so the extent is no wider than the
  -- pan bounds and no higher.
  have hx : u.width * (limitExtent u (some pb)).resolution ≤ pb.right - pb.left := by
    have h := (le_div_iff₀ hw).mp (le_trans hr (min_le_left _ _))
    unfold MRect.width at h
    linarith
  have hy : u.height * (limitExtent u (some pb)).resolution ≤ pb.top - pb.bottom := by
    have h := (le_div_iff₀ hh).mp (le_trans hr (min_le_right _ _))
    unfold MRect.height at h
    linarith
  rw [limitExtent_resolution] at hx hy
  set r := if fillResolution u pb < u.resolution then fillResolution u pb else u.resolution
  have ax := shiftX_within u.centerX (u.width * r / 2) pb.left pb.right (by linarith)
  have ay := shiftY_within u.centerY (u.height * r / 2) pb.bottom pb.top (by linarith)
  exact ⟨ax.1, ax.2, ay.1, ay.2⟩

/-- `LimitExtent` turns `u` into `w` when they share centre and size, the fill step gives `w`'s
resolution, and `w`'s extent already lies inside the pan bounds: then nothing is shifted. -/
theorem limitExtent_eq (u w : Viewport) (pb : MRect)
    (hcx : u.centerX = w.centerX) (hcy : u.centerY = w.centerY)
    (hwd : u.width = w.width) (hht : u.height = w.height)
    (hres : (if fillResolution u pb < u.resolution then fillResolution u pb else u.resolution) =
      w.resolution)
    (h : w.toExtent.Within pb) :
    limitExtent u (some pb) = w := by
  obtain ⟨cx, cy, r, wd, ht⟩ := w
  obtain ⟨ucx, ucy, ur, uwd, uht⟩ := u
  simp only at hcx hcy hwd hht hres
  subst hcx hcy hwd hht
  obtain ⟨h1, h2, h3, h4⟩ := h
  simp only [Viewport.toExtent] at h1 h2 h3 h4
  simp only [limitExtent, Viewport.toExtent]
  rw [hres, ite_eq_right (not_lt.mpr h1), ite_eq_right (not_lt.mpr h2),
    ite_eq_right (not_lt.mpr h4), ite_eq_right (not_lt.mpr h3)]

/-! ## `Limit` -/

theorem limit_keeps_within_panBounds (v : Viewport) (pb : MRect) (zb : Option MMinMax)
    (hw : 0 < v.width) (hh : 0 < v.height) :
    (limit v (some pb) zb).toExtent.Within pb :=
  limitExtent_within _ pb (by rw [limitResolution_width]; exact hw)
    (by rw [limitResolution_height]; exact hh)

theorem limit_respects_zoomBounds (v : Viewport) (pb : MRect) (z : MMinMax)
    (hfill : z.min ≤ fillResolution v pb) :
    z.min ≤ (limit v (some pb) (some z)).resolution ∧
      (limit v (some pb) (some z)).resolution ≤ z.max := by
  obtain ⟨h1, h2⟩ := limitResolution_mem v z
  have hf : fillResolution (limitResolution v (some z)) pb = fillResolution v pb := by
    simp only [fillResolution, limitResolution_width, limitResolution_height]
  unfold limit
  rw [limitExtent_resolution, hf]
  split_ifs <;> constructor <;> linarith

/-- A 100 × 100 pixel viewport, pan bounds 10 × 10 wide and zoom bounds [1, 2]. Showing the
whole pan bounds needs resolution 0.1, so `LimitExtent` lowers the resolution below the minimum
of 1. The C# only logs an error for this configuration. -/
theorem limit_can_go_below_minZoom :
    ∃ (v : Viewport) (pb : MRect) (z : MMinMax),
      0 < v.width ∧ 0 < v.height ∧ (limit v (some pb) (some z)).resolution < z.min := by
  refine ⟨⟨0, 0, 1, 100, 100⟩, ⟨0, 0, 10, 10⟩, ⟨1, 2, by norm_num⟩, by norm_num, by norm_num, ?_⟩
  norm_num [limit, limitResolution, limitExtent_resolution, fillResolution, MRect.width,
    MRect.height]

/-- The resolution arithmetic behind `limit_idempotent`. `a` is the resolution after the first
`LimitResolution`, `f` the filling resolution and `r` the resolution after the first `Limit`. -/
private theorem resolution_fixpoint (zmin zmax a f r : ℝ) (h1 : zmin ≤ a) (h2 : a ≤ zmax)
    (hr : r = if f < a then f else a) :
    (if f < (if zmin > r then zmin else if zmax < r then zmax else r) then f
      else if zmin > r then zmin else if zmax < r then zmax else r) = r := by
  subst hr
  split_ifs <;> linarith

theorem limit_idempotent (v : Viewport) (pb : MRect) (zb : Option MMinMax)
    (hw : 0 < v.width) (hh : 0 < v.height) :
    limit (limit v (some pb) zb) (some pb) zb = limit v (some pb) zb := by
  have hwithin := limit_keeps_within_panBounds v pb zb hw hh
  cases zb with
  | none =>
    have hle : (limit v (some pb) none).resolution ≤ fillResolution (limit v (some pb) none) pb :=
      limitExtent_resolution_le_fill _ pb
    apply limitExtent_eq _ _ pb rfl rfl rfl rfl _ hwithin
    show (if fillResolution (limit v (some pb) none) pb < (limit v (some pb) none).resolution
      then _ else _) = _
    rw [ite_eq_right (not_lt.mpr hle)]
  | some z =>
    obtain ⟨h1, h2⟩ := limitResolution_mem v z
    apply limitExtent_eq _ _ pb (limitResolution_centerX _ _) (limitResolution_centerY _ _)
      (limitResolution_width _ _) (limitResolution_height _ _) _ hwithin
    have hf : fillResolution (limitResolution (limit v (some pb) (some z)) (some z)) pb =
        fillResolution (limitResolution v (some z)) pb := by
      simp only [fillResolution, limit, limitResolution_width, limitResolution_height,
        limitExtent_width, limitExtent_height]
    rw [limitResolution_some_resolution, hf]
    exact resolution_fixpoint _ _ _ _ _ h1 h2 (limitExtent_resolution _ pb)

end Mapsui
