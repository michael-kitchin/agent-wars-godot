// Draws the terrain models that have sides (blocks, rubble, rocks, dunes and ice floes) with a thin line on each real edge.
// Why this exists: at the owner's request those models read apart from the ground and from each other by lines about a pixel
// wide, half as bright as the darker face beside the edge (HintEdges). The mesh carries each corner's barycentric coordinate
// in CUSTOM0 and, in CUSTOM1, the brightness of the edge opposite each corner, 0 where there is no edge.
// What to expect: the look of hint.gdshader with the lines on it, which fade out where a model is only a few pixels large.
// It marks its pixels in the stencil buffer, so that the city street overlay, which lies above the ground with its depth
// pulled toward the camera, never draws over a block or a heap of rubble (street_grid.gdshader).
shader_type spatial;
render_mode cull_disabled;
stencil_mode write, 1;

#include "res://Terrain/haze.gdshaderinc"
#include "res://Terrain/weather_look.gdshaderinc"
#include "res://Terrain/model_weather.gdshaderinc"

// How dark a side is against the model's color.
uniform float side_shade = 0.5;

// How far a line reaches from its edge into each face, in pixels, so a crease seen from both sides is about one pixel wide.
uniform float line_width = 0.6;

// The model's size on screen, in pixels, where the lines begin to show and where they show fully.
uniform float fade_from = 6.0;
uniform float fade_to = 12.0;

// The kind's height as a share of its main size (HintKinds.HeightShare), so that the height scale of a level measures the real height.
instance uniform float height_share = 1.0;

// 1 on a side, 0 on a top: from the model's own normal, which only turns about the up axis.
varying float side;
varying vec3 corner;
varying vec3 edge_share;
varying float model_size;
varying vec3 world;

void vertex() {
	world = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	side = 1.0 - smoothstep(0.45, 0.65, abs(NORMAL.y));
	corner = CUSTOM0.xyz;
	edge_share = CUSTOM1.xyz;
	model_size = max(max(length(MODEL_MATRIX[0].xyz), length(MODEL_MATRIX[2].xyz)), length(MODEL_MATRIX[1].xyz) * height_share);
}

void fragment() {
	// The distance from this pixel to each of the triangle's edges, in pixels.
	vec3 away = corner / max(fwidth(corner), vec3(1e-6));
	vec3 covered = (1.0 - smoothstep(vec3(line_width - 0.5), vec3(line_width + 0.5), away)) * step(vec3(0.001), edge_share);
	float line = max(covered.x, max(covered.y, covered.z));
	float share = covered.x >= line ? edge_share.x : (covered.y >= line ? edge_share.y : edge_share.z);
	float pixels = model_size * abs(PROJECTION_MATRIX[1][1]) * VIEWPORT_SIZE.y * 0.5 / max(-VERTEX.z, 0.001);
	line *= smoothstep(fade_from, fade_to, pixels);

	float haze = haze_amount(VERTEX);
	ModelSurface surface = ModelSurface(COLOR.rgb, 1.0, 0.0);
	vec3 sheen = model_weather(world, (INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz, vec2(0.0), wet_sheen(NORMAL, normalize(VIEW)), surface);
	ALBEDO = surface.albedo * mix(mix(1.0, side_shade, side), share, line) * (1.0 - haze);
	// The sheen and the snow haze like the ground.
	EMISSION = haze_color * haze + sheen * (1.0 - haze);
	ROUGHNESS = surface.roughness;
	SPECULAR = surface.specular;
}
