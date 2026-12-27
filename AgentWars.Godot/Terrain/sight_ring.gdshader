shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never;

// A ring around a spotted hex that grows from one coin radius to two while it fades.
// The quad is flat on the ground. Distances are world units from its middle.
uniform float ring_progress = 0.0;
uniform float fade = 1.0;
uniform float piece_radius = 2.0;
uniform float half_size = 4.8;
uniform float core = 0.2;
uniform float casing = 0.18;

vec3 to_linear(vec3 c) {
	return mix(pow((c + vec3(0.055)) / 1.055, vec3(2.4)), c / 12.92, lessThan(c, vec3(0.04045)));
}

void fragment() {
	float r = length((UV - vec2(0.5)) * 2.0 * half_size);
	float d = abs(r - piece_radius * (1.0 + ring_progress));
	float alpha = mix(0.85, 0.15, ring_progress) * fade;
	if (d < core) {
		ALBEDO = to_linear(COLOR.rgb);
		ALPHA = alpha;
	} else if (d < core + casing) {
		ALBEDO = vec3(1.0);
		ALPHA = alpha * 0.8;
	} else {
		discard;
	}
}
