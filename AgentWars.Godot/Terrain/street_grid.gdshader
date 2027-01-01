// Draws the streets and the paved tint of the urban cells as a flat overlay just above the ground.
// Why this exists: the overlay is one mesh over every urban cell of an explored hex, so lines run straight from cell to
// cell, follow the relief and stay under the hex marks, the borders, roads, walls, blocks and pieces.
// What to expect: the C# side gives each corner its place on the ground (VERTEX.xz), its grid coordinates (UV, where
// 1 is one line spacing and a whole number lies on a line) and its height above the ground (UV2.x). The lines are
// antialiased, never thinner than a pixel while they show, and fade out as the line spacing on screen gets small.
// The tint stays at every distance. Water and the hex marks are taken out of both, and so is every pixel that a block or a
// heap has marked in the stencil buffer (hint_city.gdshader), so the streets always run beneath the blocks and
// rubble. The depth lift alone would draw them over the lower part of a block, which is narrower than the lift.
shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, shadows_disabled;
stencil_mode read, compare_not_equal, 1;

#include "res://Terrain/hex_marks.gdshaderinc"
#include "res://Terrain/haze.gdshaderinc"
#include "res://Terrain/dimming.gdshaderinc"

// The line and tint colors with their opacities in alpha, from StreetSizes.
uniform vec4 line_color : source_color = vec4(0.227, 0.235, 0.251, 0.85);
uniform vec4 tint_color : source_color = vec4(0.851, 0.827, 0.776, 0.32);
// The line width as a share of the line spacing.
uniform float line_share = 0.09;
// The line spacing on screen, in pixels, from which the lines show in full, and at which they are gone.
uniform float full_px = 6.0;
uniform float gone_px = 3.0;
// How strongly the lines show, whatever their size on screen. The strategic map lowers it before blocks merge, and a
// battle leaves it at 1.
uniform float line_strength = 1.0;
// How far toward the camera the overlay's depth is moved, in world units, so that the terrain between two corners,
// which is sampled more finely, does not cut through it.
uniform float depth_lift = 0.4;

varying vec2 map_uv;

void vertex() {
	map_uv = VERTEX.xz / world_size + 0.5;
	VERTEX.y = height_at(map_uv) + UV2.x;
	vec4 view = MODELVIEW_MATRIX * vec4(VERTEX, 1.0);
	vec4 lifted = PROJECTION_MATRIX * vec4(view.xyz * (1.0 - depth_lift / length(view.xyz)), 1.0);
	vec4 clip = PROJECTION_MATRIX * view;
	clip.z = lifted.z / lifted.w * clip.w;
	POSITION = clip;
}

void fragment() {
	vec2 grid = UV;
	// The change of the grid coordinates over one pixel.
	vec2 px = max(fwidth(grid), vec2(1e-6));
	vec2 to_line = abs(fract(grid + 0.5) - 0.5);
	// Half a line in grid units, never under half a pixel.
	vec2 half_width = max(vec2(line_share * 0.5), px * 0.5);
	vec2 cover_line = 1.0 - smoothstep(half_width - px * 0.5, half_width + px * 0.5, to_line);
	float fade = smoothstep(gone_px, full_px, 1.0 / max(px.x, px.y)) * line_strength;
	float line_alpha = line_color.a * max(cover_line.x, cover_line.y) * fade;
	float alpha = line_alpha + tint_color.a * (1.0 - line_alpha);
	vec3 color = (line_color.rgb * line_alpha + tint_color.rgb * tint_color.a * (1.0 - line_alpha)) / max(alpha, 1e-6);
	float water = smoothstep(0.45, 0.55, texture(cover, on_map(map_uv)).r);
	alpha *= 1.0 - water;
	// The marks' cover is the costly part, so a pixel that the overlay does not reach never asks for it.
	if (alpha < 0.004) {
		discard;
	}
	HexMarks marks;
	hex_marks_at(map_uv, texture(cover, on_map(map_uv)).rg, -VERTEX.z, PROJECTION_MATRIX[1][1], VIEWPORT_SIZE.y, marks);
	color = dimmed_color(color, texelFetch(cell_flags, ivec2(marks.number, 0), 0).a);
	ALBEDO = mix(color, haze_color, haze_amount(VERTEX));
	ALPHA = alpha * (1.0 - hex_mark_cover(marks));
}
