// The look of the sea that the terrain shader adds to its plain colors: a lighter band along coasts, a faint sun glint and gentle waves.
// Why this exists: the band and the glint are the user's water decisions, kept apart from the ground and the marks.
// What to expect: shallow_sea mixes a tint in near land, sun_glint gives a narrow highlight to add as emission, and wave_height and wave_slope are one sum of three sines.

// The distance to land in world units, read from a coarse texture, and the width of the band (0 switches the band off).
uniform sampler2D shore : filter_linear, repeat_enable;
uniform float shore_width = 0.0;
// The tint that the band mixes toward, and how much of it shows right at the coast.
uniform vec3 shallow_tint : source_color = vec3(0.045, 0.2, 0.35);
uniform float shallow_strength = 0.45;
// The direction toward the sun in world space, and how strong the glint is (0 at the wider views).
uniform vec3 sun_direction = vec3(0.0, 1.0, 0.0);
uniform float glint_strength = 0.0;

// Three sine waves: the east-west and north-south parts of the wave vector, the angular speed and the height in world units.
// On a wrapping map the east-west parts are rounded so that the world's width holds a whole number of periods.
uniform vec4 wave_a = vec4(0.0);
uniform vec4 wave_b = vec4(0.0);
uniform vec4 wave_c = vec4(0.0);
// How strong the waves are (0 away from the closest view), and whether they move the vertices (1) or only the normal (0).
uniform float wave_strength = 0.0;
uniform float wave_height_on = 0.0;

// The height of the waves at a point of the ground at a time, before the strength.
float wave_height(vec2 world, float time) {
	return wave_a.w * sin(dot(wave_a.xy, world) - wave_a.z * time)
		+ wave_b.w * sin(dot(wave_b.xy, world) - wave_b.z * time)
		+ wave_c.w * sin(dot(wave_c.xy, world) - wave_c.z * time);
}

// The exact derivative of wave_height along the east-west and north-south axes.
vec2 wave_slope(vec2 world, float time) {
	return wave_a.w * cos(dot(wave_a.xy, world) - wave_a.z * time) * wave_a.xy
		+ wave_b.w * cos(dot(wave_b.xy, world) - wave_b.z * time) * wave_b.xy
		+ wave_c.w * cos(dot(wave_c.xy, world) - wave_c.z * time) * wave_c.xy;
}

// Mixes a lighter tint into the sea by 0.45 times the square of how close the pixel is to land.
vec3 shallow_sea(vec3 sea, float distance_to_land) {
	float near = 1.0 - clamp(distance_to_land / max(shore_width, 1e-4), 0.0, 1.0);
	return mix(sea, shallow_tint, shallow_strength * near * near);
}

// The water's normal in world space, tilted by the slope of the ripple noise by up to 0.15.
vec3 glint_normal(sampler2D noise, vec2 world, float time) {
	vec2 at = world / 6.0 - vec2(0.4, 0.17) * time / 6.0;
	float here = texture(noise, at).r;
	float east = texture(noise, at + vec2(0.01, 0.0)).r;
	float south = texture(noise, at + vec2(0.0, 0.01)).r;
	vec2 slope = vec2(east - here, south - here) / 0.01;
	return normalize(vec3(-slope.x * 0.15, 1.0, -slope.y * 0.15));
}

// A narrow highlight of the sun on the water, in linear light, from the normal and the view in view space.
vec3 sun_glint(vec3 normal_view, vec3 view, mat4 view_matrix) {
	vec3 light = normalize((view_matrix * vec4(sun_direction, 0.0)).xyz);
	vec3 half_way = normalize(light + view);
	float spot = pow(max(dot(normal_view, half_way), 0.0), 45.0);
	return vec3(1.0, 0.94, 0.8) * spot * 0.16 * glint_strength;
}
