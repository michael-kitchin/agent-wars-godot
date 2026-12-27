// Makes the air over hot ground shimmer at the closest views.
// Why this exists: heat is the one weather with nothing in the air to see, so the picture of the ground itself wobbles.
// What to expect: a quad over the whole screen, drawn first of the see-through things, that redraws the opaque picture
// with rising waves where the ground behind a pixel is hot. Pieces, panels, names and lines draw after it and stay still.
shader_type spatial;
render_mode unshaded, depth_test_disabled, depth_draw_never, cull_disabled, shadows_disabled;

#include "res://Terrain/weather_look.gdshaderinc"

uniform sampler2D screen_texture : hint_screen_texture, filter_linear, repeat_disable;
uniform sampler2D depth_texture : hint_depth_texture, filter_nearest;
// The greatest shift as a share of the view's height, and how much of it goes down.
uniform float shift = 0.0025;
uniform float vertical_share = 0.4;
// The distance between waves as a share of the view's height, and the waves that pass in a second.
uniform float wave_spacing = 0.111;
uniform float waves_per_second = 0.5;

// The distance from the camera of what the opaque picture holds at a place on the screen.
float away(vec2 screen, mat4 inverse_projection) {
	vec4 seen = inverse_projection * vec4(screen * 2.0 - 1.0, textureLod(depth_texture, screen, 0.0).r, 1.0);
	return -seen.z / seen.w;
}

void vertex() {
	POSITION = vec4(VERTEX.xy, 1.0, 1.0);
}

void fragment() {
	float depth = textureLod(depth_texture, SCREEN_UV, 0.0).r;
	vec4 behind = INV_PROJECTION_MATRIX * vec4(SCREEN_UV * 2.0 - 1.0, depth, 1.0);
	vec2 place = (INV_VIEW_MATRIX * vec4(behind.xyz / behind.w, 1.0)).xz;
	vec2 uv = place / weather_map_size + 0.5;
	bool on_the_map = (weather_wraps || abs(uv.x - 0.5) <= 0.5) && abs(uv.y - 0.5) <= 0.5;
	float heat = on_the_map ? weather_at(place).b * weather_motion : 0.0;
	if (heat < 0.01) {
		discard;
	}
	float wave = (1.0 - SCREEN_UV.y) * TAU / wave_spacing - weather_clock * TAU * waves_per_second
			+ sin(SCREEN_UV.x * VIEWPORT_SIZE.x * 0.021 + weather_clock * 1.1) * 2.2;
	vec2 pixels = vec2(sin(wave), vertical_share * cos(wave * 0.83 + 1.7)) * heat * shift * VIEWPORT_SIZE.y;
	// Clamped half a pixel inside the picture, so the waves never pull in what lies past its edges.
	vec2 inside = 0.5 / VIEWPORT_SIZE;
	vec2 sampled = clamp(SCREEN_UV + pixels / VIEWPORT_SIZE, inside, 1.0 - inside);
	// The pieces and panels write depth before the opaque picture is drawn, so it holds a hole where each one hangs.
	// A wave that would pull that hole out past a rim stays where it is instead.
	vec2 beyond = clamp(sampled + sign(pixels) / VIEWPORT_SIZE, inside, 1.0 - inside);
	float own = away(SCREEN_UV, INV_PROJECTION_MATRIX);
	if (min(away(sampled, INV_PROJECTION_MATRIX), away(beyond, INV_PROJECTION_MATRIX)) < own * 0.98) {
		sampled = SCREEN_UV;
	}
	ALBEDO = textureLod(screen_texture, sampled, 0.0).rgb;
}
