// The ground's materials: a pattern that varies each cell's own color around its mean.
// Why this exists: the user's palette rebalance gives each terrain class a visible pattern while its mean stays the palette color.
// What to expect: ground_material returns the flat color times 1 + strength * (2n - 1), where n is a straight function of the noise.

// One tileable noise with mipmaps, so far views average each pattern to its mean of one half and nothing shimmers.
uniform sampler2D ground_detail : filter_linear_mipmap, repeat_enable;
// 0 leaves the flat colors, which the launch option effects-off=materials uses.
uniform float materials_on = 1.0;
// For each material code 1 to 8 (index 0 is unused): x the length of a noise tile north to south, y the pattern, z the length east to west.
// On a wrapping map each length is rounded so that the world's width holds a whole number of tiles.
uniform vec4 material_params[9];
uniform float material_strength[9];

// The noise at a place of the ground, with a tile of the given length along each axis.
float detail_at(vec2 world, vec2 tile, vec2 shift) {
	return texture(ground_detail, world / tile + shift).r;
}

// Gives the cell's color changed by its material's pattern. A code of 0 gives the flat color.
// The pattern is a straight function of reads of the noise, never bent, so its average is one half at every distance.
vec3 ground_material(int code, vec3 flat_color, vec2 world, float steepness) {
	if (materials_on < 0.5 || code < 1 || code > 8) {
		return flat_color;
	}
	vec4 params = material_params[code];
	vec2 tile = vec2(params.z, params.x);
	int pattern = int(params.y + 0.5);
	float n = detail_at(world, tile, vec2(0.0));
	if (pattern == 2) {
		n = 0.65 * n + 0.35 * detail_at(world, tile * 0.5, vec2(0.37, 0.61));
	} else if (pattern == 4) {
		n = 0.75 * n + 0.25 * detail_at(world, tile * 0.5, vec2(0.21, 0.53));
	}
	vec3 color = flat_color * (1.0 + material_strength[code] * (2.0 * n - 1.0));
	if (pattern == 3) {
		color *= 1.0 - 0.1 * clamp(steepness * 4.0, 0.0, 1.0);
	}
	return color;
}
