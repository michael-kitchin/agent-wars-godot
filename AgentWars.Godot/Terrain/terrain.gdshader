// Draws the raised ground of a map from three textures that the C# side builds.
// Why this exists: one shader serves every map and every battle,
// because everything it reads is laid out on the display frame, not on the tiles.
// What to expect: heights move the vertices, the fragment stage lights the slope
// and draws hex borders from the distance stored in the cover texture.
shader_type spatial;

#include "res://Terrain/hex_marks.gdshaderinc"
#include "res://Terrain/border_glow.gdshaderinc"
#include "res://Terrain/sea_look.gdshaderinc"
#include "res://Terrain/ground_materials.gdshaderinc"
#include "res://Terrain/haze.gdshaderinc"
#include "res://Terrain/weather_look.gdshaderinc"
#include "res://Terrain/dimming.gdshaderinc"

// The selected hex's outline, in the viewing seat's map color.
uniform vec3 selection_color = vec3(1.0, 0.85, 0.25);
// The sea of explored hexes, and the sea of unexplored hexes and of the ground off the map. Both come from TerrainPalette.
uniform vec3 explored_sea : source_color = vec3(0.025, 0.13, 0.36);
uniform vec3 unexplored_sea : source_color = vec3(0.1, 0.28, 0.5);
// Faint ripples on the sea: a tileable gray noise read twice at two scales that drift in opposite directions.
// The strength is 0 at the widest views, where the ripples would cost drawing time and show nothing.
uniform sampler2D ripple_noise : filter_linear_mipmap, repeat_enable;
uniform float ripple_strength = 0.0;
// The coastline, drawn where the filtered water share crosses one half. The colors hold the opacity in alpha, the widths
// are in pixels (the core's and the whole line's), and the line is off when coast_on is 0. They come from GroundLineStyles.
uniform float coast_on = 0.0;
uniform vec4 coast_core : source_color = vec4(0.66, 0.83, 0.92, 1.0);
uniform vec4 coast_outline : source_color = vec4(0.05, 0.15, 0.25, 0.95);
uniform vec2 coast_widths = vec2(1.5, 3.4);
// The fine dots on unexplored land: their spacing and radius in world units, and the share of the ground color they keep.
const float DOT_SPACING = 0.8;
const float DOT_RADIUS = 0.14;
const float DOT_INK = 0.3;
varying vec2 map_uv;

void vertex() {
	map_uv = UV;
	VERTEX.y = meters(textureLod(heights, on_map(UV), 0.0).r) * height_scale;
	// Waves lift the water only: they fade out where the water share falls from 0.6 to 0.5, so the coastline stays on flat water.
	if (wave_strength > 0.0 && wave_height_on > 0.5) {
		float share = textureLod(cover, on_map(UV), 0.0).r;
		VERTEX.y += wave_height(UV * world_size, TIME) * wave_strength * smoothstep(0.5, 0.6, share);
	}
}

// The share of a pixel that a dot of the unexplored pattern covers. Staggered rows, a whole number of dots across the
// map's width so a wrapping map shows no seam, and the pattern's mean once the dots are too fine to draw.
float unexplored_dots(vec2 uv) {
	vec2 count = floor(world_size / vec2(DOT_SPACING, DOT_SPACING * 0.866) + 0.5);
	vec2 place = uv * count;
	place.x += mod(floor(place.y), 2.0) * 0.5;
	vec2 cell = world_size / count;
	float off = length((fract(place) - 0.5) * cell);
	vec2 pixel = fwidth(uv * world_size);
	float soft = max(max(pixel.x, pixel.y), 1e-4);
	float dot_cover = 1.0 - smoothstep(DOT_RADIUS - soft * 0.5, DOT_RADIUS + soft * 0.5, off);
	float mean = PI * DOT_RADIUS * DOT_RADIUS / (cell.x * cell.y);
	return mix(mean, dot_cover, smoothstep(3.0, 6.0, DOT_SPACING / soft));
}

void fragment() {
	vec2 pace = max(1.0 / vec2(textureSize(heights, 0)), fwidth(map_uv));
	float east = height_at(map_uv + vec2(pace.x, 0.0)) - height_at(map_uv - vec2(pace.x, 0.0));
	float south = height_at(map_uv + vec2(0.0, pace.y)) - height_at(map_uv - vec2(0.0, pace.y));
	vec2 surface = texture(cover, on_map(map_uv)).rg;
	float water = smoothstep(0.45, 0.55, surface.r);
	vec3 up = normalize(vec3(-east / (2.0 * pace.x * world_size.x), 1.0, -south / (2.0 * pace.y * world_size.y)));
	vec2 swell = vec2(0.0);
	if (wave_strength > 0.0 && water > 0.0) {
		swell = wave_slope(map_uv * world_size, TIME) * wave_strength * smoothstep(0.5, 0.6, surface.r);
	}
	NORMAL = normalize((VIEW_MATRIX * vec4(mix(up, normalize(vec3(-swell.x, 1.0, -swell.y)), water), 0.0)).xyz);
	HexMarks marks;
	hex_marks_at(map_uv, surface, -VERTEX.z, PROJECTION_MATRIX[1][1], VIEWPORT_SIZE.y, marks);
	int number = marks.number;
	vec4 cell_ground = texelFetch(cell_colors, ivec2(number, 0), 0);
	vec3 ground = cell_ground.rgb;
	if (water < 0.99) {
		ground = ground_material(int(cell_ground.a * 255.0 + 0.5), ground, map_uv * world_size, 1.0 - up.y);
	}
	// The cell's own weather, so a treatment stops at the hex border and hexes of one weather join with no seam.
	vec4 weather = texelFetch(weather_cells, ivec2(number, 0), 0) * weather_ground;
	float rain = weather.r;
	// Snow lies only a quarter as thick on unexplored land, so its gray and dots still say that nothing is known there.
	float snow = weather.g * mix(1.0, 0.25, marks.neutral);
	float heat = weather.b;
	if (snow > 0.0) {
		float cover_share = snow_cover_ground(up.y, weather_fbm(map_uv * world_size * 1.7));
		ground = mix(ground, snow_color, cover_share * snow_cover * snow * (1.0 - water));
	}
	vec4 side = marks.side;
	vec4 home = marks.home;

	// Order: ground or water, the thin hex edge, the border glow, the territory border, the home line, then the selection.
	// An unexplored cell, and the ground off the map, has a neutral gray land with fine dots and a sea lighter than the explored one.
	float neutral = marks.neutral;
	vec3 sea = mix(explored_sea, unexplored_sea, neutral);
	if (ripple_strength > 0.0 && water > 0.0) {
		vec2 world = map_uv * world_size;
		float broad = texture(ripple_noise, world / 16.0 + vec2(0.12, 0.05) * TIME / 16.0).r;
		float fine = texture(ripple_noise, world / 6.0 - vec2(0.4, 0.17) * TIME / 6.0).r;
		sea *= 1.0 + (broad + fine - 1.0) * 0.14 * ripple_strength;
	}
	if (shore_width > 0.0 && water > 0.0) {
		sea = shallow_sea(sea, texture(shore, on_map(map_uv)).r * shore_width);
	}
	vec3 color = mix(ground, sea, water);
	color = heat_cast(wet_color(color, rain, rain_terrain_brightness), heat);
	// Over the weather, so snow never hides the pattern that marks unexplored land.
	if (neutral > 0.0 && water < 1.0) {
		color *= mix(1.0, DOT_INK, unexplored_dots(map_uv) * neutral * (1.0 - water));
	}
	// A hex out of sight is dimmed under the coastline and every mark, so the lines and seat colors keep theirs.
	color = dimmed_color(color, texelFetch(cell_flags, ivec2(number, 0), 0).a);
	// The coastline lies over ground and water and under every hex mark. Where the share of water is near 0 or 1 the
	// contour is far away or a speck, so the line fades out there and small waters do not turn into blots.
	if (coast_on > 0.0) {
		float share = surface.r;
		float coast_gate = smoothstep(0.02, 0.15, share) * (1.0 - smoothstep(0.85, 0.98, share));
		if (coast_gate > 0.0) {
			float off_px = abs(share - 0.5) / max(length(vec2(dFdx(share), dFdy(share))), 1e-4);
			float outline_cover = (1.0 - smoothstep(coast_widths.y * 0.5 - 0.5, coast_widths.y * 0.5 + 0.5, off_px)) * coast_gate * coast_outline.a;
			float core_cover = (1.0 - smoothstep(coast_widths.x * 0.5 - 0.5, coast_widths.x * 0.5 + 0.5, off_px)) * coast_gate * coast_core.a;
			color = mix(mix(color, coast_outline.rgb, outline_cover), coast_core.rgb, core_cover);
		}
	}
	// The reference draws a thin light-gray edge on its base map and the dark edge only over terrain.
	color = mix(color, hex_edge_color(neutral), hex_grid_cover(marks));
	// The marks that tell a seat's color are drawn by emission, over the lit ground, so the sun and the sky do not wash
	// them out: each layer is composited over the one before it, and the lit ground shows through what is left.
	// The side's glow comes first, and its border line lies over it.
	float glow_alpha = border_glow_at(number, map_uv) * side.a;
	vec3 mark = side.rgb * glow_alpha;
	float mark_alpha = glow_alpha;
	float border_alpha = marks.border * BORDER_OPACITY;
	mark = side.rgb * border_alpha + mark * (1.0 - border_alpha);
	mark_alpha = border_alpha + mark_alpha * (1.0 - border_alpha);
	// The dash is the home seat's own color.
	float core_alpha = marks.dash * DASH_OPACITY;
	mark = home.rgb * core_alpha + mark * (1.0 - core_alpha);
	mark_alpha = core_alpha + mark_alpha * (1.0 - core_alpha);
	float ring_alpha = marks.ring * RING_OPACITY;
	mark = selection_color * ring_alpha + mark * (1.0 - ring_alpha);
	mark_alpha = ring_alpha + mark_alpha * (1.0 - ring_alpha);
	// The haze moves the lit ground toward its color, and leaves the marks that tell a seat's color as they are.
	float haze = haze_amount(VERTEX);
	ALBEDO = color * (1.0 - mark_alpha) * (1.0 - haze);
	EMISSION = mark + haze_color * haze * (1.0 - mark_alpha);
	if (glint_strength > 0.0 && water > 0.0) {
		vec3 tilted = normalize(glint_normal(ripple_noise, map_uv * world_size, TIME) + vec3(-swell.x, 0.0, -swell.y));
		vec3 tilted_view = normalize((VIEW_MATRIX * vec4(tilted, 0.0)).xyz);
		EMISSION += sun_glint(tilted_view, normalize(VIEW), VIEW_MATRIX) * water * (1.0 - mark_alpha);
	}
	// Wet ground is glossy, but the marks that tell a seat's color stay flat.
	float wet = rain * (1.0 - mark_alpha);
	ROUGHNESS = mix(1.0, rain_roughness, wet);
	SPECULAR = 0.5 * wet;
	if (wet > 0.0) {
		EMISSION += wet_sheen(NORMAL, normalize(VIEW)) * wet * (1.0 - haze);
	}
}
