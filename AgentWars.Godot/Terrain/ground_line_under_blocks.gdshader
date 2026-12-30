// Draws a road or a railway on the ground, beneath the city blocks and rubble.
// Why this exists: the line's depth is pulled toward the camera, so without the stencil test it would draw over the lower
// part of a block. It leaves out every pixel that a block or a heap has marked (hint_city.gdshader), as the streets do.
shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, shadows_disabled;
stencil_mode read, compare_not_equal, 1;

#include "res://Terrain/ground_line.gdshaderinc"
