// Draws the falling snow: a small soft flake that faces the camera, over its own place on the map.
// Why this exists: snow is seen falling only close up, and many thousands of flakes must cost little.
// What to expect: each flake falls slowly from 3.5 piece radii to the ground, swaying, at least 1.5 pixels across,
// and shows only where the weather grid holds snow.
shader_type spatial;
render_mode unshaded, depth_draw_never, cull_disabled, shadows_disabled;

#include "res://Terrain/hex_marks.gdshaderinc"
#include "res://Terrain/weather_look.gdshaderinc"

uniform float column_height = 7.0;
uniform float fall_speed = 1.0;
uniform float sway = 0.26;
uniform float size_from = 0.12;
uniform float size_to = 0.2;
uniform float least_pixels = 1.5;
uniform float flake_opacity = 0.9;

varying float opacity;

void vertex() {
	vec2 base = (MODEL_MATRIX * vec4(0.0, 0.0, 0.0, 1.0)).xz;
	vec2 uv = base / world_size + 0.5;
	float seed = INSTANCE_CUSTOM.x;
	float phase = fract(seed * 5.31 - weather_clock * fall_speed / column_height);
	float holds = weather_wraps || (abs(uv.x - 0.5) <= 0.5 && abs(uv.y - 0.5) <= 0.5) ? 1.0 : 0.0;
	opacity = weather_at(base).g * holds * weather_motion * smoothstep(0.0, 0.06, phase) * smoothstep(0.0, 0.06, 1.0 - phase) * flake_opacity;
	float height_above = phase * column_height;
	float ground = meters(textureLod(heights, on_map(uv), 0.0).r) * height_scale;
	vec3 middle = vec3(sin(weather_clock * 0.9 + seed * 40.0) * sway + height_above * 0.05, ground + height_above, cos(weather_clock * 0.7 + seed * 23.0) * sway * 0.75);
	float away = -(VIEW_MATRIX * MODEL_MATRIX * vec4(middle, 1.0)).z;
	float pixel = max(away, 0.001) / (abs(PROJECTION_MATRIX[1][1]) * VIEWPORT_SIZE.y * 0.5);
	float across = max(mix(size_from, size_to, fract(seed * 91.0)), least_pixels * pixel);
	VERTEX = middle + (INV_VIEW_MATRIX[0].xyz * VERTEX.x + INV_VIEW_MATRIX[1].xyz * VERTEX.y) * across;
	if (opacity < 0.01) {
		// Far below everything, where the whole flake is clipped away.
		VERTEX = vec3(0.0, -1.0e6, 0.0);
	}
}

void fragment() {
	float alpha = smoothstep(0.5, 0.2, length(UV - 0.5)) * opacity;
	if (alpha < 0.01) {
		discard;
	}
	ALBEDO = vec3(1.0);
	ALPHA = alpha;
}
