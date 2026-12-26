shader_type spatial;
// Shader Stylized Hand-Painted cho Wings to Light (Godot 4.8 Compatibility / GLES3).
render_mode cull_back, depth_draw_opaque, diffuse_lambert, specular_disabled;

#define WITH_GENES
#include "dragon_paint.gdshaderinc"
