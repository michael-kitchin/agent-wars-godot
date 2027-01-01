// Draws a front line, a steady neon line where opposing units stand in neighboring hexes: a hot light core in a red
// tube with a soft glow that falls off evenly to both sides.
// Why this exists: the line is an overlay lifted toward the camera and not part of the terrain's colors, because city
// blocks would hide most of a line drawn on the ground, and borders between sides are often built up. The pieces, marks
// and names are drawn later and cover it.
// What to expect: the C# side gives each corner its place on the ground (VERTEX.xz), the way across the strip (UV.y,
// from -1 to 1) and the way from each end of the edge in half widths (UV.x and UV2.x), which is negative beyond a loose
// end, where the line ends round, and large where another line goes on. Nothing in it moves.
shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, shadows_disabled;

#include "res://Terrain/hex_marks.gdshaderinc"
#include "res://Terrain/haze.gdshaderinc"

// How solid the most solid part is, before the haze.
uniform float strength = 0.75;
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

void fragment() {
	// The way from the middle line in half widths. Past a loose end it turns round the corner, which ends the line round.
	float past = max(-min(UV.x, UV2.x), 0.0);
	float out_from_middle = length(vec2(past, UV.y));
	float tube = 1.0 - smoothstep(0.3, 0.5, out_from_middle);
	float glow = 1.0 - smoothstep(0.3, 1.0, out_from_middle);
	float alpha = max(tube, 0.7 * glow * glow);
	float core = 1.0 - smoothstep(0.08, 0.34, out_from_middle);
	ALBEDO = mix(rim_color, core_color, core);
	ALPHA = strength * alpha * (1.0 - min(haze_amount(VERTEX), 0.7));
}
