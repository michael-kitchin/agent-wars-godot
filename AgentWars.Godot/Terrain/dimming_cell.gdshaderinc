// Finds whether the hex under a model is dimmed, for the model shaders, which do not hold the terrain's cell textures.
// Why this exists: trees, blocks and rubble are dimmed with their hex, or bright cities would stand on dark ground.
// What to expect: the C# side gives the terrain's cell_numbers and cell_flags textures under names of its own. A sampler
// that was never set reads white, which would dim everything, so both default to black.
uniform sampler2D dim_numbers : filter_nearest, repeat_enable, hint_default_black;
uniform sampler2D dim_flags : filter_nearest, hint_default_black;
uniform vec2 dim_world_size = vec2(1.0);
uniform bool dim_wraps = false;

// The dimming of the hex at a place on the ground, in world units, from 0 to 1.
float dimming_at(vec2 world_xz) {
	ivec2 size = textureSize(dim_numbers, 0);
	vec2 uv = world_xz / dim_world_size + 0.5;
	uv.x = dim_wraps ? fract(uv.x) : clamp(uv.x, 0.0, 1.0);
	ivec2 texel = min(ivec2(int(uv.x * float(size.x)), int(clamp(uv.y, 0.0, 1.0) * float(size.y))), size - 1);
	vec2 packed_number = texelFetch(dim_numbers, texel, 0).rg;
	int number = int(packed_number.r * 255.0 + 0.5) + int(packed_number.g * 255.0 + 0.5) * 256;
	return texelFetch(dim_flags, ivec2(number, 0), 0).a;
}
