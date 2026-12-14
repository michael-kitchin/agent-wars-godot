// Draws the raised ground of a map from three textures that the C# side builds.
// Why this exists: one shader serves every map and every battle,
// because everything it reads is laid out on the display frame, not on the tiles.
// What to expect: heights move the vertices, the fragment stage lights the slope
// and draws hex borders from the distance stored in the cover texture.
shader_type spatial;

uniform sampler2D heights : filter_linear_mipmap, repeat_enable;
uniform sampler2D cover : filter_linear_mipmap, repeat_enable;
uniform sampler2D cell_numbers : filter_nearest, repeat_enable;
// One column for each cell number, column 0 is off the map. Three rows: ground color,
// then the territory border color with 1 as alpha when the hex has a border,
// then the home line color with 1 as alpha on a home hex.
uniform sampler2D cell_colors : source_color, filter_nearest;
// One row: 1 in red when the seat has not explored the cell, selection in green, and 1 in blue when the cell is on the map.
uniform sampler2D cell_flags : filter_nearest;
uniform float height_scale;
// The selected hex's outline, in the viewing seat's map color.
uniform vec3 selection_color = vec3(1.0, 0.85, 0.25);
// The width of a territory border in pixels, three times the hex edge and at least 2.7.
uniform float border_px = 3.0;
// The sea of explored hexes, and the sea of unexplored hexes and of the ground off the map. Both come from TerrainPalette.
uniform vec3 explored_sea : source_color = vec3(0.025, 0.13, 0.36);
uniform vec3 unexplored_sea : source_color = vec3(0.1, 0.28, 0.5);
// One column for each cell number: the middle of the cell in map coordinates and the length of its outline in world units.
uniform sampler2D cell_geometry : filter_nearest;
// The world units that one pixel covers at the middle of the view, or 0 to use the ones at each pixel.
uniform float pixel_world = 0.0;
uniform vec2 world_size;
uniform bool wraps;
varying vec2 map_uv;

// repeat_enable acts in both directions, so the rows are clamped here.
vec2 on_map(vec2 uv) {
	vec2 half_texel = 0.5 / vec2(textureSize(heights, 0));
	vec2 clamped = clamp(uv, half_texel, 1.0 - half_texel);
	return wraps ? vec2(uv.x, clamped.y) : clamped;
}

float meters(float stored) {
	return stored * 65535.0 - 12000.0;
}

float height_at(vec2 uv) {
	return meters(texture(heights, on_map(uv)).r) * height_scale;
}

void vertex() {
	map_uv = UV;
	VERTEX.y = meters(textureLod(heights, on_map(UV), 0.0).r) * height_scale;
}

int cell_number_at(vec2 uv) {
	ivec2 size = textureSize(cell_numbers, 0);
	vec2 on = on_map(uv);
	int x = wraps ? int(floor(fract(uv.x) * float(size.x))) : clamp(int(floor(on.x * float(size.x))), 0, size.x - 1);
	int y = clamp(int(floor(on.y * float(size.y))), 0, size.y - 1);
	vec2 packed_number = texelFetch(cell_numbers, ivec2(x, y), 0).rg;
	return int(packed_number.r * 255.0 + 0.5) + int(packed_number.g * 255.0 + 0.5) * 256;
}

// Reads one texel of the cell numbers, wrapping the columns on a map that wraps.
int number_at_texel(ivec2 texel, ivec2 size) {
	texel.x = wraps ? ((texel.x % size.x) + size.x) % size.x : clamp(texel.x, 0, size.x - 1);
	texel.y = clamp(texel.y, 0, size.y - 1);
	vec2 packed_number = texelFetch(cell_numbers, texel, 0).rg;
	return int(packed_number.r * 255.0 + 0.5) + int(packed_number.g * 255.0 + 0.5) * 256;
}

// Reads the distance to the border of one texel in texels. Texels off the map count as half a texel.
float border_at_texel(ivec2 texel, ivec2 size, int number) {
	texel.x = wraps ? ((texel.x % size.x) + size.x) % size.x : clamp(texel.x, 0, size.x - 1);
	texel.y = clamp(texel.y, 0, size.y - 1);
	return number == 0 ? 0.5 : texelFetch(cover, texel, 0).g * 8.0;
}

// Finds how far the nearest pixel of another cell is, in pixels, when it lies between near_px and far_px, by looking
// along some screen directions. Where a border is straight the nearest hit lies straight across it, so this is the
// pixel distance to the border. It gives 0 when the border is nearer than near_px and far_px + 1 when it is farther
// than far_px, which is all the home line needs to know. Every look is a read of a different row of the cell texture,
// which is the cost, so most pixels leave after four looks, and the fewer directions of a far view (where hexes are
// small and a line this thin has no room to show a small error) take fewer.
float border_distance_px(vec2 uv, vec2 across, vec2 down, int number, float near_px, float far_px, int directions) {
	// A pixel that is more than far_px from the border has nothing of another cell within far_px / cos(45 degrees)
	// along the four axes.
	float gate_px = far_px * 1.415 + 0.1;
	if (cell_number_at(uv + across * gate_px) == number && cell_number_at(uv - across * gate_px) == number && cell_number_at(uv + down * gate_px) == number && cell_number_at(uv - down * gate_px) == number) {
		return far_px + 1.0;
	}
	float step_angle = 3.14159265 / float(directions);
	int reaching = 0;
	for (int i = 0; i < directions * 2; i++) {
		float angle = float(i) * step_angle;
		vec2 per_px = across * cos(angle) + down * sin(angle);
		if (cell_number_at(uv + per_px * near_px) != number) {
			return 0.0;
		}
		if (cell_number_at(uv + per_px * far_px) != number) {
			reaching |= 1 << i;
		}
	}
	if (reaching == 0) {
		return far_px + 1.0;
	}
	float nearest = far_px;
	for (int i = 0; i < directions * 2; i++) {
		if ((reaching & (1 << i)) == 0) {
			continue;
		}
		float angle = float(i) * step_angle;
		vec2 per_px = across * cos(angle) + down * sin(angle);
		float low = near_px;
		float high = far_px;
		for (int k = 0; k < 4; k++) {
			float mid = 0.5 * (low + high);
			if (cell_number_at(uv + per_px * mid) != number) {
				high = mid;
			} else {
				low = mid;
			}
		}
		nearest = min(nearest, high);
	}
	// The nearest hit is on average a little beyond the border, more with fewer directions.
	return nearest * (directions >= 6 ? 0.985 : 0.95);
}

void fragment() {
	vec2 pace = max(1.0 / vec2(textureSize(heights, 0)), fwidth(map_uv));
	float east = height_at(map_uv + vec2(pace.x, 0.0)) - height_at(map_uv - vec2(pace.x, 0.0));
	float south = height_at(map_uv + vec2(0.0, pace.y)) - height_at(map_uv - vec2(0.0, pace.y));
	vec2 surface = texture(cover, on_map(map_uv)).rg;
	float water = smoothstep(0.45, 0.55, surface.r);
	vec3 up = normalize(vec3(-east / (2.0 * pace.x * world_size.x), 1.0, -south / (2.0 * pace.y * world_size.y)));
	NORMAL = normalize((VIEW_MATRIX * vec4(mix(up, vec3(0.0, 1.0, 0.0), water), 0.0)).xyz);
	// The stored distance is measured from texel centers and has no sign, so filtering it across a
	// border leaves a floor above zero, and looking up the nearest texel's cell leaves stairs.
	// Close to the ground, the four texels around the pixel are read instead: the distance gets a
	// sign (positive in the nearest texel's cell, negative in the others), is filtered with that
	// sign, and its zero is the border, so lines and colors follow a straight edge.
	// Far from the ground a texel is smaller than a pixel and the filtered distance blurs away, so
	// the border is found by looking at the cells of five points that are a pixel apart.
	vec2 texels_across = fwidth(map_uv) * vec2(textureSize(cover, 0));
	// The slope of the ground makes the screen derivatives jump at ridges, so they are capped by
	// the value that the pixel's distance from the camera gives for a ground that is tilted by 60 degrees.
	float pixel_size = 2.0 * -VERTEX.z / abs(PROJECTION_MATRIX[1][1] * VIEWPORT_SIZE.y);
	float texel_size = world_size.x / float(textureSize(cover, 0).x);
	float texels_per_pixel = min(max(texels_across.x, texels_across.y), 2.0 * pixel_size / texel_size);
	// Derivatives are only defined outside a branch, so both are read here.
	vec2 across = dFdx(map_uv);
	vec2 down = dFdy(map_uv);
	int number = 0;
	float line = 0.0;
	float ring = 0.0;
	float selected_near = 0.0;
	float border_band = 0.0;
	float edge_px = 1000.0;
	if (texels_per_pixel < 2.0) {
		float texels_from_border = surface.g * 8.0;
		ivec2 size = textureSize(cell_numbers, 0);
		vec2 place = on_map(map_uv) * vec2(size) - 0.5;
		ivec2 base = ivec2(floor(place));
		vec2 fraction = place - vec2(base);
		int reference = number_at_texel(base + ivec2(fraction.x >= 0.5 ? 1 : 0, fraction.y >= 0.5 ? 1 : 0), size);
		float signed_distance = 0.0;
		int other = reference;
		float other_distance = 100.0;
		for (int i = 0; i < 4; i++) {
			ivec2 corner = ivec2(i & 1, i >> 1);
			ivec2 texel = base + corner;
			int here = number_at_texel(texel, size);
			float distance_here = border_at_texel(texel, size, here);
			vec2 weights = mix(1.0 - fraction, fraction, vec2(corner));
			signed_distance += weights.x * weights.y * (here == reference ? distance_here : -distance_here);
			if (here != reference && distance_here < other_distance) {
				other = here;
				other_distance = distance_here;
			}
		}
		float exact = 1.0 - smoothstep(1.0, 2.0, texels_per_pixel);
		texels_from_border = mix(texels_from_border, abs(signed_distance), exact);
		number = signed_distance >= 0.0 ? reference : other;
		float smooth_width = max(0.75 * texels_per_pixel, 0.05);
		float line_half = clamp(max(0.5, 1.3 * texels_per_pixel), 0.5, 3.0);
		line = 1.0 - smoothstep(line_half - smooth_width, line_half + smooth_width, texels_from_border);
		edge_px = texels_from_border / max(texels_per_pixel, 0.0001);
		border_band = 1.0 - smoothstep(border_px - 0.6, border_px + 0.6, edge_px);
		float ring_half = line_half + max(0.5, 1.2 * texels_per_pixel);
		ring = 1.0 - smoothstep(ring_half - smooth_width, ring_half + smooth_width, texels_from_border);
		selected_near = texelFetch(cell_flags, ivec2(number, 0), 0).g;
		if (ring > 0.0) {
			// Looking at the cells on all sides makes the ring follow the border on both sides of it.
			vec2 reach = (ring_half + 1.5) / vec2(size);
			for (int i = 0; i < 8; i++) {
				float angle = float(i) * 0.785398;
				vec2 step = vec2(cos(angle), sin(angle)) * reach;
				selected_near = max(selected_near, texelFetch(cell_flags, ivec2(cell_number_at(map_uv + step), 0), 0).g);
			}
		}
	} else {
		float cap = 2.0 * pixel_size / texel_size / float(textureSize(cover, 0).x);
		across *= min(1.0, cap / max(length(across), 1e-9));
		down *= min(1.0, cap / max(length(down), 1e-9));
		number = cell_number_at(map_uv);
		float center_selected = texelFetch(cell_flags, ivec2(number, 0), 0).g;
		float different = 0.0;
		float selected_sum = center_selected;
		for (int i = 0; i < 4; i++) {
			vec2 offset = (i < 2 ? across : down) * (i % 2 == 0 ? 0.7 : -0.7);
			int here = cell_number_at(map_uv + offset);
			different += here != number ? 1.0 : 0.0;
			selected_sum += texelFetch(cell_flags, ivec2(here, 0), 0).g;
		}
		line = min(1.0, different * 0.8);
		float wide_different = 0.0;
		for (int i = 0; i < 4; i++) {
			vec2 offset = (i < 2 ? across : down) * (i % 2 == 0 ? border_px : -border_px);
			wide_different += cell_number_at(map_uv + offset) != number ? 1.0 : 0.0;
		}
		border_band = min(1.0, wide_different);
		ring = selected_sum > 0.5 && selected_sum < 4.5 ? 1.0 : 0.0;
		selected_near = 1.0;
	}

	// The middle of the dashed home line lies 1.5 border widths inside the edge of the hex. The line is 0.6 of the
	// border's width, with a faint white casing of 0.4 px on its two long sides so that a dark seat color shows on the
	// sea and on dark ground.
	// The distance to the border comes from the filtered distance texture while it reaches far enough from the border (it
	// stops at 8 texels), and otherwise from looking along eight or twelve screen directions, which costs more, so only a home hex pays for it.
	// The dashes are spaced by the angle of the pixel around the middle of the hex: the outline is cut into a whole
	// number of periods of about 5.5 line widths, 3.8 on and 1.7 off. They do not move when the camera does, and the
	// direction of the edge is not needed, so they stay even where the distance texture is rough.
	float dash_core = 0.0;
	float dash_case = 0.0;
	if (texelFetch(cell_colors, ivec2(number, 2), 0).a > 0.5) {
		float line_width = border_px * 0.6;
		float centre = border_px * 1.5;
		vec4 geometry = texelFetch(cell_geometry, ivec2(number, 0), 0);
		float units_per_px = pixel_world > 0.0 ? pixel_world : pixel_size;
		float depth = 8.0 / max(texels_per_pixel, 0.0001) > centre + 1.6 ? edge_px : border_distance_px(map_uv, across, down, number, centre - 1.6, centre + 1.6, geometry.z / units_per_px > 600.0 ? 6 : 4);
		vec2 from_middle = map_uv - geometry.xy;
		if (wraps) {
			from_middle.x -= round(from_middle.x);
		}
		from_middle *= world_size;
		float dashes = max(1.0, round(geometry.z / units_per_px / (5.5 * line_width)));
		float period = geometry.z / units_per_px / dashes;
		float phase = fract(atan(from_middle.y, from_middle.x) / 6.2831853 + 0.5) * dashes;
		phase = fract(phase) * period;
		float on_length = period * 3.8 / 5.5;
		float casing = 0.0;
		float across_core = 1.0 - smoothstep(line_width * 0.5 - 0.35, line_width * 0.5 + 0.35, abs(depth - centre));
		float across_case = 1.0 - smoothstep(line_width * 0.5 + 0.4 - 0.3, line_width * 0.5 + 0.4 + 0.3, abs(depth - centre));
		float shifted = mod(phase + casing, period) - casing;
		float along_core = smoothstep(-0.35, 0.35, shifted) * (1.0 - smoothstep(on_length - 0.35, on_length + 0.35, shifted));
		float along_case = smoothstep(-casing - 0.35, -casing + 0.35, shifted) * (1.0 - smoothstep(on_length + casing - 0.35, on_length + casing + 0.35, shifted));
		dash_core = across_core * along_core;
		dash_case = across_case * along_case;
	}

	vec3 ground = texelFetch(cell_colors, ivec2(number, 0), 0).rgb;
	vec4 side = texelFetch(cell_colors, ivec2(number, 1), 0);
	vec4 home = texelFetch(cell_colors, ivec2(number, 2), 0);
	vec4 flags = texelFetch(cell_flags, ivec2(number, 0), 0);

	// Order: ground or water, the thin hex edge, the territory border, the home line, then the selection.
	// An unexplored cell, and the ground off the map, has a neutral land and a medium sea, as the reference's base map shows.
	float neutral = max(flags.r, 1.0 - flags.b);
	vec3 sea = mix(explored_sea, unexplored_sea, neutral);
	vec3 color = mix(ground, sea, water);
	// The reference draws a thin light-gray edge on its base map and the dark edge only over terrain.
	vec3 edge_color = mix(vec3(0.04, 0.05, 0.07), vec3(0.4, 0.43, 0.48), neutral);
	color = mix(color, edge_color, line * mix(0.85, 0.7, neutral));
	// The marks that tell a seat's color are drawn by emission, over the lit ground, so the sun and the sky do not wash
	// them out: each layer is composited over the one before it, and the lit ground shows through what is left.
	vec3 mark = vec3(0.0);
	float mark_alpha = 0.0;
	float border_alpha = side.a * border_band * 0.85;
	mark = side.rgb * border_alpha;
	mark_alpha = border_alpha;
	// The dash is the home seat's own color inside the faint casing, so it shows over terrain, over pale ground and over
	// both seas.
	float case_alpha = home.a * dash_case * side.a * 0.25;
	mark = vec3(1.0) * case_alpha + mark * (1.0 - case_alpha);
	mark_alpha = case_alpha + mark_alpha * (1.0 - case_alpha);
	float core_alpha = home.a * dash_core * side.a;
	mark = home.rgb * core_alpha + mark * (1.0 - core_alpha);
	mark_alpha = core_alpha + mark_alpha * (1.0 - core_alpha);
	float ring_alpha = ring * selected_near * 0.95;
	mark = selection_color * ring_alpha + mark * (1.0 - ring_alpha);
	mark_alpha = ring_alpha + mark_alpha * (1.0 - ring_alpha);
	ALBEDO = color * (1.0 - mark_alpha);
	EMISSION = mark;
	ROUGHNESS = 1.0;
	SPECULAR = 0.0;
}
