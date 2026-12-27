// Paints the solid parts of a unit piece and a build panel, with the weather on them.
// Why this exists: a StandardMaterial3D cannot take wet and snow, so this shader matches its defaults and adds them.
// What to expect: opaque paint drawn in the transparent pass with a depth pre-pass, in the order of its draw priority.
shader_type spatial;
render_mode depth_prepass_alpha;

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
