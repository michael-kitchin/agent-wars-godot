// Draws the terrain hints (trees, dunes, rocks, grass, ice floes and reeds) as flat-shaded models in one muted color each.
// Why this exists: the hints are multimeshes whose instance color holds each model's own value, and the blades are flat,
// so the material must show both sides and take its color from the instance.
// What to expect: a lit, matte surface, with no shadows cast, because thousands of instances would cost frame time. The sides
// of a model are drawn at side_shade of its color, at the owner's request, so blocks, rubble and rocks read as shapes on
// ground of a similar color, and its top keeps the full color. Trees, grass and reeds use a copy with side_shade at 1
// (HintKinds.ShadesSides).
shader_type spatial;
render_mode cull_disabled;

#include "res://Terrain/haze.gdshaderinc"

// How dark a side is against the model's color.
uniform float side_shade = 0.5;

// 1 on a side, 0 on a top: from the model's own normal, which only turns about the up axis.
varying float side;

void vertex() {
	side = 1.0 - smoothstep(0.45, 0.65, abs(NORMAL.y));
}

void fragment() {
	float haze = haze_amount(VERTEX);
	ALBEDO = COLOR.rgb * mix(1.0, side_shade, side) * (1.0 - haze);
	EMISSION = haze_color * haze;
	ROUGHNESS = 1.0;
	SPECULAR = 0.0;
}
