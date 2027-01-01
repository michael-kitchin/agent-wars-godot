// The body of the lined model shaders (hint_lined.gdshader and hint_city.gdshader).
// Draws the terrain models that have sides (blocks, rubble, rocks, dunes and ice floes) with a thin line on each real edge.
// Why this exists: at the owner's request those models read apart from the ground and from each other by lines about a pixel
// wide, half as bright as the darker face beside the edge (HintEdges). The mesh carries each corner's barycentric coordinate
// in CUSTOM0 and, in CUSTOM1, the brightness of the edge opposite each corner, 0 where there is no edge.
// What to expect: the look of hint.gdshader with the lines on it, which fade out where a model is only a few pixels large.
#include "res://Terrain/haze.gdshaderinc"
#include "res://Terrain/weather_look.gdshaderinc"
#include "res://Terrain/model_weather.gdshaderinc"
#include "res://Terrain/dimming.gdshaderinc"
#include "res://Terrain/dimming_cell.gdshaderinc"
#ifdef CINDER
#include "res://Terrain/city_light.gdshaderinc"

// The share of the sides that glow, 0 with the Smoke effect off, and the colors of the glowing and the plain sides.
uniform float cinder_share = 0.4;
uniform vec3 cinder_color : source_color;
uniform vec3 gray_color : source_color;

// Whether this side is a cinder, and how bright it pulses now.
varying flat float cinder;
varying flat float ember;
#endif

// How dark a side is against the model's color.
uniform float side_shade = 0.5;

// How far a line reaches from its edge into each face, in pixels, so a crease seen from both sides is about one pixel wide.
uniform float line_width = 0.6;

// The model's size on screen, in pixels, where the lines begin to show and where they show fully.
uniform float fade_from = 6.0;
uniform float fade_to = 12.0;

// The kind's height as a share of its main size (HintKinds.HeightShare), so that the height scale of a level measures the real height.
instance uniform float height_share = 1.0;

#ifdef CITY_MERGE
// How much of the model shows while the merge step changes, and whether it belongs to the step that is leaving.
instance uniform float presence = 1.0;
instance uniform float leaving = 0.0;

// False: a model rises from the ground and sinks into it. True, with reduced motion: it stays in place, and the two steps
// share the pixels.
uniform bool cross_fade = false;
#endif

// 1 on a side, 0 on a top: from the model's own normal, which only turns about the up axis.
varying float side;
varying vec3 corner;
varying vec3 edge_share;
varying float model_size;
varying vec3 world;
varying flat float dimmed;

void vertex() {
#ifdef CITY_MERGE
	// The models are one unit high, so a model sinks by its own height and the ground hides it.
	if (!cross_fade) {
		VERTEX.y -= 1.0 - presence;
	}
#endif
	world = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	// The hex under the model's origin, so a whole model is dimmed or not.
	dimmed = dimming_at(MODEL_MATRIX[3].xz);
	side = 1.0 - smoothstep(0.45, 0.65, abs(NORMAL.y));
	corner = CUSTOM0.xyz;
	edge_share = CUSTOM1.xyz;
	model_size = max(max(length(MODEL_MATRIX[0].xyz), length(MODEL_MATRIX[2].xyz)), length(MODEL_MATRIX[1].xyz) * height_share);
#ifdef CINDER
	// Each box of a heap has six vertices to a face, so the face's number picks it apart from the others.
	float pick = weather_hash(vec2(floor(INSTANCE_CUSTOM.x * 65536.0), float(VERTEX_ID / 6) + 1.0));
	cinder = step(pick, cinder_share);
	ember = brightness(TIME, mix(2.5, 4.0, fract(pick * 37.0)), fract(pick * 91.0));
#endif
}

void fragment() {
#ifdef CITY_MERGE
	// The two presences add up to 1, so each pixel of the pattern belongs to one step, and at rest every pixel stays.
	if (cross_fade) {
		float pattern = fract(52.9829189 * fract(dot(FRAGCOORD.xy, vec2(0.06711056, 0.00583715))));
		if (leaving > 0.5 ? pattern < 1.0 - presence : pattern >= presence) {
			discard;
		}
	}
#endif
	// The distance from this pixel to each of the triangle's edges, in pixels.
	vec3 away = corner / max(fwidth(corner), vec3(1e-6));
	vec3 covered = (1.0 - smoothstep(vec3(line_width - 0.5), vec3(line_width + 0.5), away)) * step(vec3(0.001), edge_share);
	float line = max(covered.x, max(covered.y, covered.z));
	float share = covered.x >= line ? edge_share.x : (covered.y >= line ? edge_share.y : edge_share.z);
	float pixels = model_size * abs(PROJECTION_MATRIX[1][1]) * VIEWPORT_SIZE.y * 0.5 / max(-VERTEX.z, 0.001);
	line *= smoothstep(fade_from, fade_to, pixels);

	float haze = haze_amount(VERTEX);
	vec3 base = COLOR.rgb;
#ifdef CINDER
	float wall = step(0.5, side);
	base = mix(base, gray_color, wall);
	float glowing = cinder * wall;
#endif
	ModelSurface surface = ModelSurface(base, 1.0, 0.0);
	vec3 sheen = model_weather(world, (INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz, vec2(0.0), wet_sheen(NORMAL, normalize(VIEW)), surface);
	ALBEDO = dimmed_color(surface.albedo, dimmed) * mix(mix(1.0, side_shade, side), share, line) * (1.0 - haze);
	// The sheen and the snow haze like the ground.
	EMISSION = haze_color * haze + sheen * (1.0 - haze);
	ROUGHNESS = surface.roughness;
	SPECULAR = surface.specular;
#ifdef CINDER
	// A cinder gives its own light, as the clearance lights do, and its lines stay darker so that it keeps the heap's shape.
	ALBEDO *= 1.0 - 0.8 * glowing;
	EMISSION += cinder_color * ember * glowing * mix(1.0, share, line) * (1.0 - haze);
#endif
}
