// The see-through form of model_paint.gdshader, for a ghost or a fading piece.
// Why this exists: a see-through paint writes depth without a pre-pass, so it needs its own render mode.
// What to expect: the paint blended by its alpha.
shader_type spatial;
render_mode blend_mix, depth_draw_always;

#include "res://Terrain/weather_look.gdshaderinc"
#include "res://Terrain/model_weather.gdshaderinc"

uniform vec4 albedo : source_color = vec4(1.0);
uniform float roughness = 0.5;
uniform float metallic = 0.0;
varying vec3 world;
varying vec2 local;

void vertex() {
	world = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	local = VERTEX.xz;
}

void fragment() {
	ModelSurface surface = ModelSurface(albedo.rgb, roughness, 0.5);
	EMISSION = model_weather(world, (INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz, local, wet_sheen(NORMAL, normalize(VIEW)), surface);
	ALBEDO = surface.albedo;
	ROUGHNESS = surface.roughness;
	METALLIC = metallic;
	SPECULAR = surface.specular;
	// Written even when it is 1, which keeps the material in the transparent pass, where its draw priority counts.
	ALPHA = albedo.a;
}
