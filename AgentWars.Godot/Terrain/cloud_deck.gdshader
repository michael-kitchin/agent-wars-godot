// Draws one sheet of the patchy cloud that hangs under the pieces over rain and snow.
// Why this exists: a hex in rain or snow reads from any zoom, and the sheet lies over the ground while the pieces,
// panels and marks draw over it.
// What to expect: an unlit, see-through sheet that follows the ground, fades out before the border of its weather,
// drifts slowly, and leaves the selected hex clear so that its ring is never hazed.
shader_type spatial;
render_mode unshaded, depth_draw_never, cull_disabled, shadows_disabled;

#include "res://Terrain/hex_marks.gdshaderinc"
#include "res://Terrain/weather_look.gdshaderinc"

// How far above the ground this sheet hangs, and how far around a vertex the highest ground is looked for.
uniform float lift = 2.3;
uniform float ring_radius = 1.2;
uniform float patch_frequency = 0.2;
// Keeps the two sheets' patches apart.
uniform vec2 patch_shift = vec2(0.0);
uniform float greatest_opacity = 0.5;
uniform float snow_thinning = 0.3;
uniform vec3 rain_cloud : source_color;
uniform vec3 snow_cloud : source_color;
// A rain cloud has narrower edges and a paler core than a snow cloud, so that its patches read as clouds.
uniform vec2 rain_edge = vec2(0.40, 0.56);
uniform vec2 rain_shade = vec2(0.70, 1.55);
uniform sampler2D depth_texture : hint_depth_texture, filter_nearest;

// The place on the map, which is the same for every copy of a column that wraps.
varying vec2 place;

const int RING_POINTS = 6;
const float RING_STEP = 1.0471976;
// The terrain's ring covers both sides of the selected hex's border, so the clearing reaches this far around a point.
const float CLEAR_REACH = 0.6;

float low_ground(vec2 uv) {
	return meters(textureLod(heights, on_map(uv), 2.0).r) * height_scale;
}

void vertex() {
	float highest = low_ground(UV);
	for (int point = 0; point < RING_POINTS; point++) {
		vec2 away = vec2(cos(float(point) * RING_STEP), sin(float(point) * RING_STEP)) * ring_radius;
		highest = max(highest, low_ground(UV + away / world_size));
	}
	VERTEX.y = highest + lift;
	place = (UV - 0.5) * world_size;
}

float selected_at(vec2 uv) {
	return texelFetch(cell_flags, ivec2(cell_number_at(uv), 0), 0).g;
}

void fragment() {
	vec4 grid = weather_at(place);
	float cover_share = smoothstep(0.0, 1.0, grid.a);
	if (cover_share * weather_cloud < 0.01) {
		discard;
	}
	// The drift is in world units, so it moves the place before the pattern is scaled.
	float n = weather_fbm((place + cloud_drift) * patch_frequency + patch_shift);
	float snow_share = grid.g / max(grid.r + grid.g, 0.0001);
	float rain_share = 1.0 - snow_share;
	// A finer octave frays a rain cloud's edge into puffs.
	float puffed = n + (weather_noise((place + cloud_drift) * patch_frequency * 6.0 + patch_shift) - 0.5) * 0.14 * rain_share;
	vec2 edge = mix(vec2(0.30, 0.70), rain_edge, rain_share);
	float alpha = smoothstep(edge.x, edge.y, puffed) * cover_share * weather_cloud * greatest_opacity * mix(1.0, 1.0 - snow_thinning, snow_share);
	// The ground behind this pixel says which hex the pixel is seen over.
	float depth = textureLod(depth_texture, SCREEN_UV, 0.0).r;
	vec4 behind = INV_PROJECTION_MATRIX * vec4(SCREEN_UV * 2.0 - 1.0, depth, 1.0);
	vec2 uv = (INV_VIEW_MATRIX * vec4(behind.xyz / behind.w, 1.0)).xz / world_size + 0.5;
	float selected = selected_at(uv);
	for (int point = 0; point < RING_POINTS; point++) {
		vec2 away = vec2(cos(float(point) * RING_STEP), sin(float(point) * RING_STEP)) * CLEAR_REACH;
		selected = max(selected, selected_at(uv + away / world_size));
	}
	float core = smoothstep(rain_edge.x, 0.75, puffed);
	ALBEDO = mix(rain_cloud * mix(rain_shade.x, rain_shade.y, core), snow_cloud * mix(0.86, 1.06, n), snow_share);
	ALPHA = alpha * (1.0 - step(0.5, selected));
}
