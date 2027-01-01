// Draws the small bright bead of a clearance light on a tall block.
// Why this exists: the bead is the light's solid core, which the halo glows around.
// What to expect: a round disk facing the camera, depth tested against the blocks and pieces and writing no depth.
shader_type spatial;
render_mode unshaded, depth_draw_never, cull_disabled, shadows_disabled;

#include "res://Terrain/city_light.gdshaderinc"

uniform float bead_size = 0.08;

// How much of the light's block shows while the merge step changes, and how much larger a merged block's light is.
instance uniform float presence = 1.0;
instance uniform float growth = 1.0;

varying float lit;
varying vec3 tone;

void vertex() {
	lit = brightness(TIME, INSTANCE_CUSTOM.x, INSTANCE_CUSTOM.y);
	tone = COLOR.rgb;
	vec3 center = (MODELVIEW_MATRIX * vec4(0.0, 0.0, 0.0, 1.0)).xyz;
	// The light sinks with its block, by the height in INSTANCE_CUSTOM.z, unless motion is reduced, when both only fade.
	if (!steady) {
		center -= (VIEW_MATRIX * vec4(0.0, (1.0 - presence) * INSTANCE_CUSTOM.z, 0.0, 0.0)).xyz;
	}
	POSITION = PROJECTION_MATRIX * vec4(center + VERTEX * bead_size * size_scale * growth, 1.0);
}

void fragment() {
	float radius = length(UV - 0.5) * 2.0;
	float edge = max(fwidth(radius), 1e-4);
	float disk = 1.0 - smoothstep(1.0 - edge, 1.0, radius);
	if (disk * strength * presence < 0.01) {
		discard;
	}
	ALBEDO = tone;
	ALPHA = disk * strength * presence * mix(0.6, 1.0, lit);
}
