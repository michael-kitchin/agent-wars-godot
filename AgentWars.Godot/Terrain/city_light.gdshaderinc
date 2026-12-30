// The pulse of the clearance lights, shared by the bead and the halo.
// Why this exists: both must pulse together from one light's clock. brightness() repeats CityLightLook.Brightness.
// What to expect: each instance carries its color in COLOR and its period and phase in INSTANCE_CUSTOM. The vertex
// stage turns the unit quad to face the camera.

// The least brightness, the brightness under Reduce motion and the fade by distance, set from CityLightLook.
uniform float floor_brightness = 0.12;
uniform float steady_brightness = 0.7;
uniform float strength = 0.0;
uniform bool steady = false;
// The width of the block scale, 1 on the world map.
uniform float size_scale = 1.0;

float brightness(float seconds, float period, float phase) {
	if (steady) {
		return steady_brightness;
	}
	float w = 0.5 - 0.5 * cos(2.0 * PI * (seconds / period + phase));
	return floor_brightness + (1.0 - floor_brightness) * w * w;
}
