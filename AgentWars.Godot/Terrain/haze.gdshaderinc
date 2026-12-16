// The faint haze toward the far edge of the view, shared by the ground, the lines and the hints.
// Why this exists: no sky shows at the camera's fixed tilt, so the haze grows from the middle of the view to its top.
// What to expect: haze_amount gives the share of the haze color to mix in; coins, names and marks never call it.

// The haze color (sRGB, which source_color turns into linear light), the strength for the camera's distance (0 switches the haze off) and the camera's pose distance.
uniform vec3 haze_color : source_color = vec3(0.725, 0.784, 0.839);
uniform float haze_strength = 0.0;
uniform float haze_pose_distance = 1.0;

// The strength times a smoothstep of the pixel's distance from the camera over the pose distance, between 1.0 and 1.6.
float haze_amount(vec3 view_position) {
	float ratio = length(view_position) / max(haze_pose_distance, 1e-3);
	return haze_strength * smoothstep(1.0, 1.6, ratio);
}
