shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never;

// The sight lines of a recorded turn, merged into one mesh for each terrain column and pass.
// UV.x is the share of the line's length. COLOR holds the seat's color (sRGB) and the opacity along the line.
// A line is drawn up to progress, which draws it in, and fade covers every line at the end of the stage.
uniform float progress = 1.0;
uniform float fade = 1.0;

vec3 to_linear(vec3 c) {
	return mix(pow((c + vec3(0.055)) / 1.055, vec3(2.4)), c / 12.92, lessThan(c, vec3(0.04045)));
}

void fragment() {
	if (UV.x > progress) {
		discard;
	}
	ALBEDO = to_linear(COLOR.rgb);
	ALPHA = COLOR.a * fade;
}
