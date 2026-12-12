// Draws the raised ground of a map from three textures that the C# side builds.
// Why this exists: one shader serves both projections, every map and every battle,
// because everything it reads is laid out on the display frame, not on the tiles.
// What to expect: heights move the vertices, the fragment stage lights the slope
// and draws hex borders from the distance stored in the cover texture.
shader_type spatial;

uniform sampler2D heights : filter_linear_mipmap, repeat_enable;
uniform sampler2D cover : filter_linear_mipmap, repeat_enable;
uniform sampler2D cell_numbers : filter_nearest, repeat_enable;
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
	ALBEDO = mix(mix(vec3(0.45, 0.50, 0.35), vec3(0.20, 0.35, 0.50), water), vec3(0.08, 0.10, 0.12), line * 0.55);
	ROUGHNESS = 1.0;
	SPECULAR = 0.0;
}
