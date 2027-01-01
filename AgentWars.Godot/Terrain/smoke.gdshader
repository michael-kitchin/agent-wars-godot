// Draws one puff of the smoke that rises from rubble.
// Why this exists: a lost city still smolders, and a plume shows where from a close view without hiding the map.
// What to expect: each instance stands on a heap. Its puff rises, drifts downwind, grows and fades over its period, then
// starts again, with a ragged soft edge from noise. It is unlit, see-through and writes no depth.
shader_type spatial;
render_mode unshaded, depth_draw_never, cull_disabled, shadows_disabled, blend_mix;

#include "res://Terrain/weather_look.gdshaderinc"

// The seconds of the smoke's own clock, which runs slowly under Reduce motion.
uniform float smoke_clock = 0.0;
uniform float strength = 0.0;
// The size of a plume, 1 on the world map and larger on a battle's map.
uniform float size_scale = 1.0;
uniform float rise = 5.0;
uniform float drift = 3.0;
uniform float start_width = 0.3;
uniform float end_width = 2.2;
uniform float greatest_opacity = 0.42;
uniform vec3 dark_smoke : source_color;
uniform vec3 pale_smoke : source_color;

// How much of a plume's heap shows while the merge step changes.
instance uniform float presence = 1.0;

varying flat float age;
varying flat float seed;
varying flat float opacity;

void vertex() {
	seed = INSTANCE_CUSTOM.x;
	age = fract(smoke_clock / INSTANCE_CUSTOM.z + INSTANCE_CUSTOM.y);
	// Fast off the heap and slower as it cools, with a wind that takes hold as it rises.
	vec3 offset = vec3(
			age * age * drift + sin(age * 9.0 + seed * 40.0) * 0.3 * age,
			pow(age, 0.8) * rise,
			age * age * drift * 0.25 + cos(age * 7.0 + seed * 23.0) * 0.3 * age);
	// A merged heap's plume is larger, by INSTANCE_CUSTOM.w.
	float plume_size = size_scale * INSTANCE_CUSTOM.w;
	vec3 center = (MODEL_MATRIX * vec4(0.0, 0.0, 0.0, 1.0)).xyz + offset * plume_size;
	float width = mix(start_width, end_width, age) * plume_size;
	vec3 seen = (VIEW_MATRIX * vec4(center, 1.0)).xyz;
	POSITION = PROJECTION_MATRIX * vec4(seen + VERTEX * width, 1.0);
	opacity = presence * strength * greatest_opacity * smoothstep(0.0, 0.07, age) * pow(1.0 - age, 1.3);
}

void fragment() {
	float radius = length(UV - 0.5) * 2.0;
	float noise = weather_fbm(UV * 3.0 + vec2(seed * 37.0, age * 2.0 + seed * 11.0));
	float body = 1.0 - smoothstep(0.25, 1.0, radius + (noise - 0.45) * 1.1);
	float alpha = opacity * body * (0.55 + 0.9 * noise);
	if (alpha < 0.01) {
		discard;
	}
	// The smoke is sooty at the fire and pales as it spreads.
	vec3 color = mix(dark_smoke, pale_smoke, smoothstep(0.0, 0.85, age)) * mix(0.8, 1.2, noise);
	// The fire under it still lights the bottom of a plume.
	color = mix(vec3(0.75, 0.22, 0.03), color, smoothstep(0.0, 0.11, age));
	ALBEDO = color;
	ALPHA = min(alpha, 0.85);
}
