// Blurs the top and the bottom of a tilted view, as a photo of a model is out of focus there.
// Why this exists: the engine's depth of field follows the depth and not the screen, and it would blur pieces and names.
// What to expect: a quad over the whole screen that redraws the opaque picture, blurred in two bands. What is drawn
// after it (streets and their paving, lines, pieces, panels, marks and names) stays sharp. The opaque picture holds no
// see-through overlay, so one drawn before this quad would be painted away where the blur is full: the draw order puts
// the quad first (MapDrawOrder). strength is 0 to 1 by the camera's tilt.
shader_type spatial;
render_mode unshaded, depth_test_disabled, depth_draw_never, cull_disabled, shadows_disabled;

uniform sampler2D screen_texture : hint_screen_texture, filter_linear, repeat_disable;
uniform sampler2D depth_texture : hint_depth_texture, filter_nearest;
uniform float strength = 0.0;
// The shares of the view's height that the bands take, and the largest radius as a share of that height.
uniform float top_band = 0.34;
uniform float bottom_band = 0.3;
uniform float radius_share = 0.00275;

const int SAMPLES = 16;
// The angle between two samples, which spreads them evenly over the disk.
const float GOLDEN_ANGLE = 2.39996323;

void vertex() {
	POSITION = vec4(VERTEX.xy, 1.0, 1.0);
}

void fragment() {
	float top = smoothstep(0.0, 1.0, (top_band - SCREEN_UV.y) / top_band);
	float bottom = smoothstep(0.0, 1.0, (SCREEN_UV.y - (1.0 - bottom_band)) / bottom_band);
	float blur = max(top, bottom) * strength;
	// The middle of the view costs nothing.
	if (blur < 0.02) {
		discard;
	}
	float radius = blur * radius_share * VIEWPORT_SIZE.y;
	// Half a pixel inside the picture, so that the edge of the screen does not smear.
	vec2 inside = 0.5 / VIEWPORT_SIZE;
	// Pieces write their depth before the opaque picture is taken, so it has a hole where each one stands. A sample
	// that is nearer than this pixel is left out, or dark rings would show around pieces. Godot's depth is reversed.
	float nearest = textureLod(depth_texture, SCREEN_UV, 0.0).r * 1.03;
	vec3 sum = vec3(0.0);
	float count = 0.0;
	for (int index = 0; index < SAMPLES; index++) {
		float angle = float(index) * GOLDEN_ANGLE;
		float reach = sqrt((float(index) + 0.5) / float(SAMPLES)) * radius;
		vec2 at = clamp(SCREEN_UV + vec2(cos(angle), sin(angle)) * reach / VIEWPORT_SIZE, inside, 1.0 - inside);
		if (textureLod(depth_texture, at, 0.0).r <= nearest) {
			sum += textureLod(screen_texture, at, 0.0).rgb;
			count += 1.0;
		}
	}
	ALBEDO = count > 0.0 ? sum / count : textureLod(screen_texture, SCREEN_UV, 0.0).rgb;
}
