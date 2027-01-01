// Draws the blocks of a city on the strategic map, as hint_city.gdshader draws a battle's, and lets a block arrive or leave
// while the merge step changes.
// Why this exists: a battle never merges, so its blocks keep the shader without the blend.
// What to expect: at rest the look of hint_city.gdshader, with the same stencil mark.
shader_type spatial;
render_mode cull_disabled;
stencil_mode write, 1;

#define CITY_MERGE
#include "res://Terrain/hint_lined.gdshaderinc"
