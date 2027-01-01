// Draws the heaps of rubble on the strategic map, as hint_rubble.gdshader draws a battle's, and lets a heap arrive or leave
// while the merge step changes.
// Why this exists: a battle never merges, so its heaps keep the shader without the blend.
// What to expect: at rest the look of hint_rubble.gdshader, with the same stencil mark.
shader_type spatial;
render_mode cull_disabled;
stencil_mode write, 1;

#define CINDER
#define CITY_MERGE
#include "res://Terrain/hint_lined.gdshaderinc"
