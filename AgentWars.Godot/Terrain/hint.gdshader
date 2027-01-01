// Draws the terrain hints without sides (trees, grass tufts and reeds) as flat-shaded models in one muted color each.
// Why this exists: the hints are multimeshes whose instance color holds each model's own value, and the blades are flat,
// so the material must show both sides and take its color from the instance.
// What to expect: a lit, matte surface in the instance's color, with no shadows cast, because thousands of instances would
// cost frame time. The kinds with sides are drawn by hint_lined.gdshader (HintKinds.ShadesSides).
shader_type spatial;
render_mode cull_disabled;

#include "res://Terrain/haze.gdshaderinc"
#include "res://Terrain/weather_look.gdshaderinc"
#include "res://Terrain/model_weather.gdshaderinc"
#include "res://Terrain/dimming.gdshaderinc"
#include "res://Terrain/dimming_cell.gdshaderinc"

varying vec3 world;
varying flat float dimmed;

void vertex() {
	world = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	// The hex under the model's origin, so a whole model is dimmed or not.
	dimmed = dimming_at(MODEL_MATRIX[3].xz);
}

void fragment() {
	float haze = haze_amount(VERTEX);
	ModelSurface surface = ModelSurface(COLOR.rgb, 1.0, 0.0);
	vec3 sheen = model_weather(world, (INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz, vec2(0.0), wet_sheen(NORMAL, normalize(VIEW)), surface);
	ALBEDO = dimmed_color(surface.albedo, dimmed) * (1.0 - haze);
	// The sheen and the snow haze like the ground.
	EMISSION = haze_color * haze + sheen * (1.0 - haze);
	ROUGHNESS = surface.roughness;
	SPECULAR = surface.specular;
}
