// The weather numbers and functions that the terrain, the models, the clouds, the falling particles and the shimmer share.
// Why this exists: a wet, snowy or hot look must be the same on everything, so each formula has one copy.
// What to expect: the strengths are 0 and the textures black until a material is registered with WeatherUniforms,
// so a material that nobody registers draws no weather. The numbers come from WeatherLook.

// How strongly the ground treatment, the cloud, the moving effects and the falling rain and snow show, from the camera's distance.
uniform float weather_ground = 0.0;
uniform float weather_cloud = 0.0;
uniform float weather_motion = 0.0;
uniform float weather_fall = 0.0;
// Seconds of the weather's clock and how far the clouds have drifted. Both hold still under Reduce motion.
uniform float weather_clock = 0.0;
uniform vec2 cloud_drift = vec2(0.0);
uniform vec2 weather_map_size = vec2(1.0);
uniform bool weather_wraps = false;
// One column for each cell number: rain in red, snow in green and heat in blue.
uniform sampler2D weather_cells : filter_nearest, hint_default_black;
// The whole map at a coarse size: rain, snow, heat, and the depth of cloud in alpha.
uniform sampler2D weather_grid : filter_linear, repeat_enable, hint_default_black;
uniform vec3 snow_color : source_color;
uniform vec3 sheen_color : source_color;
uniform float rain_terrain_brightness = 1.0;
uniform float rain_model_brightness = 1.0;
uniform float rain_roughness = 1.0;
uniform float sheen_base = 0.0;
uniform float sheen_shallow = 0.0;
// The up components of the normal where snow begins and where it lies fully.
uniform float snow_bare_up = 0.8;
uniform float snow_full_up = 0.94;
uniform float snow_cover = 0.0;
uniform vec3 heat_tint = vec3(1.0);
uniform vec3 heat_add = vec3(0.0);

vec2 weather_uv(vec2 world_xz) {
	vec2 uv = world_xz / weather_map_size + 0.5;
	if (weather_wraps) {
		uv.x = fract(uv.x);
	}
	return uv;
}

vec4 weather_at(vec2 world_xz) {
	return textureLod(weather_grid, weather_uv(world_xz), 0.0);
}

// An integer hash of a lattice cell. Fraction-of-a-product hashes turn into stripes far from the origin.
float weather_hash(vec2 lattice) {
	uvec2 q = uvec2(ivec2(lattice)) * uvec2(1597334673u, 3812015801u);
	uint n = (q.x ^ q.y) * 1597334673u;
	return float(n) * (1.0 / 4294967295.0);
}

float weather_noise(vec2 p) {
	vec2 cell = floor(p);
	vec2 f = fract(p);
	f = f * f * (3.0 - 2.0 * f);
	float low = mix(weather_hash(cell), weather_hash(cell + vec2(1.0, 0.0)), f.x);
	float high = mix(weather_hash(cell + vec2(0.0, 1.0)), weather_hash(cell + vec2(1.0, 1.0)), f.x);
	return mix(low, high, f.y);
}

float weather_fbm(vec2 p) {
	float value = 0.0;
	float amplitude = 0.5;
	for (int octave = 0; octave < 4; octave++) {
		value += amplitude * weather_noise(p);
		p = p * 2.03 + vec2(17.1);
		amplitude *= 0.5;
	}
	return value;
}

vec3 wet_color(vec3 color, float rain, float brightness) {
	return color * mix(1.0, brightness, rain);
}

// How much snow the ground holds: none on a slope, all on a flat, with a ragged edge between.
float snow_cover_ground(float up_y, float noise) {
	return smoothstep(snow_bare_up, snow_full_up, up_y + (noise - 0.5) * 0.16);
}

vec3 heat_cast(vec3 color, float heat) {
	return mix(color, color * heat_tint + heat_add, heat);
}

// The pale light of a wet surface, strongest where it is seen from a shallow angle.
vec3 wet_sheen(vec3 normal, vec3 view) {
	float fresnel = pow(1.0 - clamp(dot(normal, view), 0.0, 1.0), 2.0);
	return sheen_color * (sheen_base + sheen_shallow * fresnel);
}
