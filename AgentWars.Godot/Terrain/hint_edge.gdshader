// Draws the dark edge line around each terrain hint and urban block, as the second pass of hint.gdshader.
// Why this exists: the owner asked for every 3D model to have an outline in a slightly darker version of its own color,
// so that blocks, rubble and trees read as shapes on ground of a similar color.
// What to expect: the model's back faces, grown out from the middle of its base by a small share and drawn unlit in
// 50 percent of the instance's color, so a thin darker line shows around each model's outline and its corners.
shader_type spatial;
render_mode cull_front, unshaded, depth_draw_opaque;

#include "res://Terrain/haze.gdshaderinc"

// How much larger the edge's shell is than the model, as a share of the model's size.
uniform float edge_share = 0.18;

// How dark the edge is against the model's color.
uniform float edge_shade = 0.5;

void vertex() {
	// Every hint model stands on its base at the origin, low or tall, so the shell grows from the middle of the base:
	// a flat floe or dune keeps its shell above the ground, and the part below the base would be hidden anyway.
	VERTEX *= 1.0 + edge_share;
}

void fragment() {
	float haze = haze_amount(VERTEX);
	ALBEDO = mix(COLOR.rgb * edge_shade, haze_color, haze);
}
