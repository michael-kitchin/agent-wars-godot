// The glow of a side's color along the edges of its territory, fading toward the middle of its own hex.
// Why this exists: it outlines a whole territory. The terrain's shader composites it under the territory border.
// What to expect: the C# side gives each cell a bit for each glowing edge and each edge its line from the middle of the
// hex. Include hex_marks.gdshaderinc first, for cell_geometry, world_size and wraps.
uniform sampler2D glow_masks : filter_nearest, hint_default_black;
// One column for each cell number, one row for each edge: the outward unit normal and the distance from the middle.
uniform sampler2D glow_edges : filter_nearest;
uniform float glow_on = 0.0;
// How far the glow reaches from the edge, as a share of the way to the middle, and how solid it is at the edge.
const float GLOW_REACH = 0.85;
const float GLOW_OPACITY = 0.6;

// The strength of the glow at a place in the cell, from the nearest glowing edge.
float border_glow_at(int number, vec2 uv) {
	if (glow_on < 0.5) {
		return 0.0;
	}
	int mask = int(texelFetch(glow_masks, ivec2(number, 0), 0).r * 255.0 + 0.5);
	if (mask == 0) {
		return 0.0;
	}
	vec2 off = uv - texelFetch(cell_geometry, ivec2(number, 0), 0).xy;
	off.x -= wraps ? round(off.x) : 0.0;
	vec2 local = off * world_size;
	float best = 0.0;
	for (int i = 0; i < 6; i++) {
		// Only an edge that the mask names is read: a pentagon's sixth row is empty and would divide by 0.
		if ((mask & (1 << i)) != 0) {
			vec4 edge = texelFetch(glow_edges, ivec2(number, i), 0);
			float t = clamp(1.0 - (edge.z - dot(edge.xy, local)) / (edge.z * GLOW_REACH), 0.0, 1.0);
			best = max(best, t * t);
		}
	}
	return best * GLOW_OPACITY;
}
