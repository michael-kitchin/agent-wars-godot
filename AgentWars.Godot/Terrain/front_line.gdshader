// Draws a front line, a narrow flickering band where opposing units stand in neighboring hexes.
// Why this exists: the band is an overlay lifted toward the camera and not part of the terrain's colors, because city
// blocks would hide most of a line drawn on the ground, and borders between sides are often built up. The pieces, marks
// and names are drawn later and cover it.
// What to expect: the C# side gives each corner its place on the ground (VERTEX.xz), the way along the edge and across
// the strip (UV, from 0 to 8 and from -1 to 1) and the share of the way (UV2.x, from 0 to 1). front_clock is a clock of
// the layer's own, so that the band can stand still.
shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, shadows_disabled;

#include "res://Terrain/hex_marks.gdshaderinc"
#include "res://Terrain/haze.gdshaderinc"

uniform float front_clock = 0.0;
// The height of the band above the ground, in world units.
uniform float front_height = 0.1;
// How far toward the camera the band's depth is moved, in world units, which lifts it over blocks and trees.
uniform float depth_lift = 6.0;
uniform vec3 rim_color : source_color = vec3(0.85, 0.07, 0.01);
uniform vec3 core_color : source_color = vec3(1.0, 0.72, 0.25);

void vertex() {
	VERTEX.y = height_at(VERTEX.xz / world_size + 0.5) + front_height;
	vec4 view = MODELVIEW_MATRIX * vec4(VERTEX, 1.0);
	vec4 lifted = PROJECTION_MATRIX * vec4(view.xyz * (1.0 - depth_lift / length(view.xyz)), 1.0);
	vec4 clip = PROJECTION_MATRIX * view;
	clip.z = lifted.z / lifted.w * clip.w;
	POSITION = clip;
}

float lattice(vec2 cell) {
	return fract(sin(dot(cell, vec2(127.1, 311.7))) * 43758.5453);
}

// Smooth noise from 0 to 1 with a change about every unit.
float value_noise(vec2 at) {
	vec2 cell = floor(at);
	vec2 part = fract(at);
	part = part * part * (3.0 - 2.0 * part);
	float near = mix(lattice(cell), lattice(cell + vec2(1.0, 0.0)), part.x);
	float far = mix(lattice(cell + vec2(0.0, 1.0)), lattice(cell + vec2(1.0, 1.0)), part.x);
	return mix(near, far, part.y);
}

void fragment() {
	// Two layers that move across each other make the rim flicker.
	float noise = 0.5 * value_noise(vec2(UV.x * 1.7 - front_clock * 0.9, UV.y * 2.0 + front_clock * 2.1))
			+ 0.5 * value_noise(vec2(UV.x * 3.3 + front_clock * 1.4, UV.y * 3.0 - front_clock * 1.1));
	float out_from_middle = abs(UV.y);
	float reach = 0.45 + 0.75 * noise;
	float alpha = 1.0 - smoothstep(reach - 0.3, min(reach, 1.0), out_from_middle);
	alpha *= smoothstep(0.0, 0.12, UV2.x) * smoothstep(0.0, 0.12, 1.0 - UV2.x);
	float heat = 1.0 - smoothstep(0.05, 0.65 * reach, out_from_middle);
	ALBEDO = mix(rim_color, core_color, heat);
	ALPHA = alpha * (1.0 - min(haze_amount(VERTEX), 0.7));
}
