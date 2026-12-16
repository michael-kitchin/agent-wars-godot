shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never;

// A flat line on the ground. UV.x is the length along the line in world units.
// dash and gap are in world units: a dash of 0 draws a solid line.
uniform vec4 line_color : source_color = vec4(1.0);
uniform float dash = 0.0;
uniform float gap = 0.0;
uniform float speed = 0.0;
// The line is drawn only up to this length along it. A playback grows a line by raising it.
uniform float reveal = 100000.0;
// A solid line that flows shows a pale band that moves along it. A period of 0 draws no band.
uniform float band_period = 0.0;
uniform float band_length = 1.2;
uniform float band_mix = 0.35;

void fragment() {
	if (UV.x > reveal) {
		discard;
	}
	if (dash > 0.0) {
		float period = dash + gap;
		float t = mod(UV.x - TIME * speed, period);
		if (t > dash) {
			discard;
		}
	}
	vec3 color = line_color.rgb;
	if (band_period > 0.0 && mod(UV.x - TIME * speed, band_period) < band_length) {
		color = mix(color, vec3(1.0), band_mix);
	}
	ALBEDO = color;
	ALPHA = line_color.a;
}
