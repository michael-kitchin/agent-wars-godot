// The body of the ground line shaders (ground_line.gdshader and ground_line_under_blocks.gdshader).
// Draws a line that lies on the ground (a border, a road or a railway) as a ribbon of constant width in pixels.
// Why this exists: the terrain's shader paints the hex marks itself, so a line that must lie under them cannot rely on
// render order. Each pixel of the line instead asks the shared hex mark function how much of it the marks hide.
// What to expect: the C# side gives each vertex its place on the ground (VERTEX), the distance along the line and
// the side (UV: x along in world units, y -1 or 1) and the line's direction on the ground (UV2). The vertex stage
// puts the vertex on the terrain and moves it across the line on the screen, so the line keeps its width at any slope.
#include "res://Terrain/hex_marks.gdshaderinc"
#include "res://Terrain/haze.gdshaderinc"

// The line's colors with the opacity in alpha, from GroundLineStyles.
uniform vec4 core_color : source_color = vec4(1.0);
uniform vec4 outline_color : source_color = vec4(0.0, 0.0, 0.0, 1.0);
// The core's width and the whole line's width in pixels.
uniform vec2 widths = vec2(2.0, 4.0);
// The dash and the gap of the core in pixels, or 0 for a solid line.
uniform vec2 dash_px = vec2(0.0);
// True for a national border, which lies over the territory border and under the hex edge, home dashes and selection ring.
uniform bool over_territory = false;
// How far toward the camera the line's depth is moved, in world units, so that it does not sink into the ground.
uniform float depth_lift = 0.4;

varying vec2 map_uv;
varying float across_px;
varying float along;

void vertex() {
	// Half the whole line plus the soft edge of 0.75 pixels on each side.
	float half_px = widths.y * 0.5 + 0.75;
	vec2 on_ground = VERTEX.xz / world_size + 0.5;
	VERTEX.y = height_at(on_ground);
	vec2 direction = UV2;
	vec2 side = vec2(-direction.y, direction.x);
	vec4 here = PROJECTION_MATRIX * (MODELVIEW_MATRIX * vec4(VERTEX, 1.0));
	vec4 ahead = PROJECTION_MATRIX * (MODELVIEW_MATRIX * vec4(VERTEX + vec3(direction.x, 0.0, direction.y) * 0.02, 1.0));
	vec4 across = PROJECTION_MATRIX * (MODELVIEW_MATRIX * vec4(VERTEX + vec3(side.x, 0.0, side.y) * 0.02, 1.0));
	// The direction of the line on the screen, and how many pixels one ground unit across the line covers.
	vec2 line_dir = normalize((ahead.xy / ahead.w - here.xy / here.w) * VIEWPORT_SIZE + vec2(1e-7, 0.0));
	vec2 across_screen = (across.xy / across.w - here.xy / here.w) * VIEWPORT_SIZE * 0.5 / 0.02;
	float cross_px = across_screen.x * -line_dir.y + across_screen.y * line_dir.x;
	float px_per_unit = max(abs(cross_px), 1e-3);
	// The hex marks are looked up at the ground point that lies under the moved vertex.
	map_uv = (VERTEX.xz + side * UV.y * half_px / px_per_unit) / world_size + 0.5;
	float turn = sign(cross_px);
	vec4 view = MODELVIEW_MATRIX * vec4(VERTEX, 1.0);
	vec4 lifted = PROJECTION_MATRIX * vec4(view.xyz * (1.0 - depth_lift / length(view.xyz)), 1.0);
	vec4 clip = PROJECTION_MATRIX * view;
	clip.z = lifted.z / lifted.w * clip.w;
	clip.xy += vec2(-line_dir.y, line_dir.x) * turn * UV.y * half_px * 2.0 / VIEWPORT_SIZE * clip.w;
	POSITION = clip;
	across_px = UV.y * half_px;
	along = UV.x;
}

void fragment() {
	float off = abs(across_px);
	float core_alpha = (1.0 - smoothstep(widths.x * 0.5 - 0.5, widths.x * 0.5 + 0.5, off)) * core_color.a;
	if (dash_px.x > 0.0) {
		float at = mod(along / max(pixel_world, 1e-6), dash_px.x + dash_px.y);
		core_alpha *= 1.0 - smoothstep(dash_px.x - 0.5, dash_px.x + 0.5, at);
	}
	float outline_alpha = (1.0 - smoothstep(widths.y * 0.5 - 0.5, widths.y * 0.5 + 0.5, off)) * outline_color.a;
	float alpha = core_alpha + outline_alpha * (1.0 - core_alpha);
	// The marks' cover is the costly part, so a pixel that the line does not reach never asks for it.
	if (alpha < 0.004) {
		discard;
	}
	ALBEDO = alpha > 0.0 ? (core_color.rgb * core_alpha + outline_color.rgb * outline_alpha * (1.0 - core_alpha)) / alpha : core_color.rgb;
	ALBEDO = mix(ALBEDO, haze_color, haze_amount(VERTEX));
	HexMarks marks;
	hex_marks_at(map_uv, texture(cover, on_map(map_uv)).rg, -VERTEX.z, PROJECTION_MATRIX[1][1], VIEWPORT_SIZE.y, marks);
	if (over_territory) {
		// The terrain has already drawn the hex edge under this line, so it is painted over it again here.
		ALBEDO = mix(ALBEDO, hex_edge_color(marks.neutral), hex_grid_cover(marks));
		ALPHA = alpha * (1.0 - hex_mark_cover_above_territory(marks));
	} else {
		ALPHA = alpha * (1.0 - hex_mark_cover(marks));
	}
}
