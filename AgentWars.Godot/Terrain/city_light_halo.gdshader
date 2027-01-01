// Draws the soft round halo of a clearance light.
// Why this exists: the halo makes a small light read as a glow, and grows and shrinks with its pulse.
// What to expect: a round falloff facing the camera, added to what lies behind it, between the halo's least and most
// width as CityLightLook.HaloSize gives them.
shader_type spatial;
render_mode unshaded, blend_add, depth_draw_never, cull_disabled, shadows_disabled;

#include "res://Terrain/city_light.gdshaderinc"

uniform float halo_dim = 0.2;
uniform float halo_bright = 0.46;

// How much of the light's block shows while the merge step changes, and how much larger a merged block's light is.
instance uniform float presence = 1.0;
instance uniform float growth = 1.0;

varying float lit;
varying vec3 tone;

void vertex() {
	lit = brightness(TIME, INSTANCE_CUSTOM.x, INSTANCE_CUSTOM.y);
	tone = COLOR.rgb;
	float size = mix(halo_dim, halo_bright, clamp((lit - floor_brightness) / (1.0 - floor_brightness), 0.0, 1.0));
	vec3 center = (MODELVIEW_MATRIX * vec4(0.0, 0.0, 0.0, 1.0)).xyz;
	// The light sinks with its block, by the height in INSTANCE_CUSTOM.z, unless motion is reduced, when both only fade.
	if (!steady) {
		center -= (VIEW_MATRIX * vec4(0.0, (1.0 - presence) * INSTANCE_CUSTOM.z, 0.0, 0.0)).xyz;
	}
	POSITION = PROJECTION_MATRIX * vec4(center + VERTEX * size * size_scale * growth, 1.0);
}

void fragment() {
	float radius = length(UV - 0.5) * 2.0;
	float fall = max(0.0, 1.0 - radius);
	float glow = fall * fall * lit * strength * presence;
	if (glow < 0.005) {
		discard;
	}
	ALBEDO = tone;
	ALPHA = glow;
}
