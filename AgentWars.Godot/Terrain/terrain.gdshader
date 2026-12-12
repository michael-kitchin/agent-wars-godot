// Draws the raised ground of a map from three textures that the C# side builds.
// Why this exists: one shader serves both projections, every map and every battle,
// because everything it reads is laid out on the display frame, not on the tiles.
// What to expect: heights move the vertices, the fragment stage lights the slope
// and draws hex borders from the distance stored in the cover texture.
shader_type spatial;

uniform sampler2D heights : filter_linear_mipmap, repeat_enable;
uniform sampler2D cover : filter_linear_mipmap, repeat_enable;
uniform sampler2D cell_numbers : filter_nearest, repeat_enable;
// One column for each cell number, column 0 is off the map. Two rows: ground color,
// then side color with the tint strength as alpha.
uniform sampler2D cell_colors : source_color, filter_nearest;
// One row: fog in red, selection in green, and 1 in blue when the cell is on the map.
uniform sampler2D cell_flags : filter_nearest;
uniform float height_scale;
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

void fragment() {
	vec2 pace = max(1.0 / vec2(textureSize(heights, 0)), fwidth(map_uv));
	float east = height_at(map_uv + vec2(pace.x, 0.0)) - height_at(map_uv - vec2(pace.x, 0.0));
	float south = height_at(map_uv + vec2(0.0, pace.y)) - height_at(map_uv - vec2(0.0, pace.y));
	vec2 surface = texture(cover, on_map(map_uv)).rg;
	float water = smoothstep(0.45, 0.55, surface.r);
	vec3 up = normalize(vec3(-east / (2.0 * pace.x * world_size.x), 1.0, -south / (2.0 * pace.y * world_size.y)));
	NORMAL = normalize((VIEW_MATRIX * vec4(mix(up, vec3(0.0, 1.0, 0.0), water), 0.0)).xyz);
	float texels_from_border = surface.g * 8.0;
	float line = 1.0 - smoothstep(0.6, 0.6 + max(fwidth(texels_from_border), 0.2), texels_from_border);
	float band = smoothstep(0.8, 1.4, texels_from_border) * (1.0 - smoothstep(3.2, 4.0, texels_from_border));

	int number = cell_number_at(map_uv);
	vec3 ground = texelFetch(cell_colors, ivec2(number, 0), 0).rgb;
	vec4 side = texelFetch(cell_colors, ivec2(number, 1), 0);
	vec4 flags = texelFetch(cell_flags, ivec2(number, 0), 0);

	// Order: ground or water, the side's tint, the border, fog, then the selection.
	vec3 color = mix(ground, vec3(0.20, 0.35, 0.50), water);
	color = flags.b > 0.5 ? color : vec3(dot(color, vec3(0.333))) * 0.7;
	color = mix(color, side.rgb, side.a);
	color = mix(color, vec3(0.08, 0.10, 0.12), line * 0.55);
	color = mix(color, mix(color, vec3(0.35, 0.37, 0.40), 0.65) * 0.75, flags.r);
	color = mix(color, vec3(1.0, 0.85, 0.25), band * flags.g * 0.9);
	ALBEDO = color;
	ROUGHNESS = 1.0;
	SPECULAR = 0.0;
}
