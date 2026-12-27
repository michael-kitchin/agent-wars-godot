// Draws the falling rain: one line for each streak, over its own place on the map.
// Why this exists: rain is seen falling only close up, and many thousands of streaks must cost little.
// What to expect: each line falls from 3.5 piece radii to the ground at a slant and shows only where the weather
// grid holds rain, fading in at the top. UV.y is 0 at the bottom end of a streak and 1 at the top.
shader_type spatial;
render_mode unshaded, depth_draw_never, cull_disabled, shadows_disabled;

#include "res://Terrain/hex_marks.gdshaderinc"
#include "res://Terrain/weather_look.gdshaderinc"

uniform vec3 streak : source_color;
uniform float column_height = 7.0;
uniform float fall_speed = 16.0;
uniform float streak_length = 1.0;
uniform float slant = 0.158;
uniform float top_opacity = 0.6;
uniform float bottom_opacity = 0.2;

varying float opacity;

void vertex() {
	vec2 base = (MODEL_MATRIX * vec4(0.0, 0.0, 0.0, 1.0)).xz;
	vec2 uv = base / world_size + 0.5;
	float seed = INSTANCE_CUSTOM.x;
	float phase = fract(seed * 7.13 - weather_clock * fall_speed / column_height);
	float holds = weather_wraps || (abs(uv.x - 0.5) <= 0.5 && abs(uv.y - 0.5) <= 0.5) ? 1.0 : 0.0;
	opacity = weather_at(base).r * holds * weather_motion * smoothstep(0.0, 0.08, phase) * smoothstep(0.0, 0.08, 1.0 - phase) * mix(bottom_opacity, top_opacity, UV.y);
	float height_above = phase * column_height + UV.y * streak_length;
	float ground = meters(textureLod(heights, on_map(uv), 0.0).r) * height_scale;
	VERTEX = vec3(height_above * slant, ground + height_above, 0.0);
	if (weather_at(base).r * holds * weather_motion < 0.01) {
		// Far below everything, where the whole streak is clipped away.
		VERTEX = vec3(0.0, -1.0e6, 0.0);
	}
}

void fragment() {
	if (opacity < 0.01) {
		discard;
	}
	ALBEDO = streak;
	ALPHA = opacity;
}
