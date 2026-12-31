// Draws the blocks and heaps of rubble of a city, as hint_lined.gdshader draws the other lined models.
// Why this exists: it marks its pixels in the stencil buffer, so that the streets, roads and railways, whose depth is pulled
// toward the camera, never draw over a block or a heap (street_grid.gdshader and ground_line_under_blocks.gdshader).
shader_type spatial;
render_mode cull_disabled;
stencil_mode write, 1;

#include "res://Terrain/hint_lined.gdshaderinc"
