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
	ALBEDO = line_color.rgb;
	ALPHA = line_color.a;
}
