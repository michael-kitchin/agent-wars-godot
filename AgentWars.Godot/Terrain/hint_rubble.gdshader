// Draws the heaps of rubble of a city, as hint_city.gdshader draws the blocks, but with sides that are a mix of the
// building gray and glowing cinders.
// Why this exists: a city that was lost still smolders, and its heaps must read apart from the standing blocks.
// What to expect: the tops keep the heap's brown, each side is gray or a pulsing orange by the heap's seed
// (RubbleCinders), and it marks its pixels in the stencil buffer as hint_city.gdshader does.
shader_type spatial;
render_mode cull_disabled;
stencil_mode write, 1;

#define CINDER
#include "res://Terrain/hint_lined.gdshaderinc"
