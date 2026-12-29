// How the weather changes the surface of a piece, a build panel or a terrain model.
// Why this exists: every model takes the same milder wet look and patchy snow, so the formulas have one copy.
// What to expect: include weather_look.gdshaderinc first. Rain darkens and glosses, snow lies in patches on faces that
// look up, and heat leaves models alone. Both are read from the weather grid at the model's place.

// The radii, in model units, between which snow appears from the middle outward. Equal values let it lie anywhere.
// A piece's symbol or number face keeps its middle clear this way. A material uniform, not an instance uniform, because
// a large match draws more painted meshes than the instance buffer holds.
uniform vec2 snow_rim = vec2(0.0);

// The share of the snow that a paint takes. The tops of the fortification walls, in the controller's color, take none,
// so that a wall keeps its color and outline in a snow hex.
uniform float takes_snow = 1.0;

const float SNOW_UP_FROM = 0.82;
const float SNOW_UP_FULL = 0.96;
const float SNOW_PATCH_FROM = 0.30;
const float SNOW_PATCH_FULL = 0.52;
const float SNOW_PATCH_FREQUENCY = 4.5;

struct ModelSurface {
	vec3 albedo;
	float roughness;
	float specular;
};

// Changes the surface for the weather and gives the light that a wet surface adds. The sheen_light is wet_sheen()
// of the surface's normal and view, and local is the point's place across the model.
vec3 model_weather(vec3 world, vec3 world_normal, vec2 local, vec3 sheen_light, inout ModelSurface surface) {
	vec4 weather = weather_at(world.xz) * weather_ground;
	float rain = weather.r;
	float snow = weather.g;
	if (rain > 0.0) {
		surface.albedo = wet_color(surface.albedo, rain, rain_model_brightness);
		surface.roughness = mix(surface.roughness, rain_roughness, rain);
		surface.specular = mix(surface.specular, 0.5, rain);
	}
	if (snow > 0.0) {
		float up = normalize(world_normal).y;
		float cover_share = smoothstep(SNOW_UP_FROM, SNOW_UP_FULL, up)
				* smoothstep(SNOW_PATCH_FROM, SNOW_PATCH_FULL, weather_fbm(world.xz * SNOW_PATCH_FREQUENCY + world.y));
		// Equal edges leave smoothstep undefined, so the order is tested.
		if (snow_rim.y > snow_rim.x) {
			cover_share *= smoothstep(snow_rim.x, snow_rim.y, length(local));
		}
		surface.albedo = mix(surface.albedo, snow_color, cover_share * snow_cover * snow * takes_snow);
	}
	return sheen_light * rain;
}
