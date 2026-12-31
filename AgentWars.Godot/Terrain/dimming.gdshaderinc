// The look of an explored hex that the seat cannot see now: darker and grayer.
// Why this exists: the ground, the streets and the models of such a hex take the same look, so it reads as one.
// What to expect: dimming_on is 0 while the Out of sight dimming effect is off, and then nothing changes. The amount is
// the alpha of the cell_flags texture, 1 on a dimmed hex.
uniform float dimming_on = 0.0;

vec3 dimmed_color(vec3 color, float amount) {
	float gray = dot(color, vec3(0.2126, 0.7152, 0.0722));
	return mix(color, mix(color, vec3(gray), 0.45) * 0.58, amount * dimming_on);
}
