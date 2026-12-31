// Draws a border on the ground. Blocks and rubble do not hide it (ground_line_under_blocks.gdshader draws the lines that they do).
shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, shadows_disabled;

#include "res://Terrain/ground_line.gdshaderinc"
