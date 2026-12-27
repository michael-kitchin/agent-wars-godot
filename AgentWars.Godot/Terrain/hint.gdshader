// Draws the terrain hints without sides (trees, grass tufts and reeds) as flat-shaded models in one muted color each.
// Why this exists: the hints are multimeshes whose instance color holds each model's own value, and the blades are flat,
// so the material must show both sides and take its color from the instance.
// What to expect: a lit, matte surface in the instance's color, with no shadows cast, because thousands of instances would
// cost frame time. The kinds with sides are drawn by hint_lined.gdshader (HintKinds.ShadesSides).
shader_type spatial;
render_mode cull_disabled;

#include "res://Terrain/haze.gdshaderinc"

void fragment() {
	float haze = haze_amount(VERTEX);
	ALBEDO = COLOR.rgb * (1.0 - haze);
	EMISSION = haze_color * haze;
	ROUGHNESS = 1.0;
	SPECULAR = 0.0;
}
