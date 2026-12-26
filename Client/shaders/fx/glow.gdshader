shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, blend_premul_alpha, shadows_disabled;
#include "fx_common.gdshaderinc"
#include "fx_matte.gdshaderinc"
// Khối sáng tụ lực ở miệng: tâm trắng, vành màu, mép rung nhẹ.
void fragment() {
	vec2 p = UV * 2.0 - 1.0;
	float r = length(p);
	float size = 0.72 * live(0.2, 0.75) * (1.0 + 0.08 * sin(t * 40.0));
	float deep = (size - r + 0.03 * sin(atan(p.y, p.x) * 7.0 + t * 30.0)) * 1.6;
	float halo = max(0.0, 1.0 - r) * live(0.2, 0.75) * 0.35;
	float body = cut(deep, 0.0) * color.a;
	ALBEDO = matte(deep * 1.3 + 0.1, deep) * body + color.rgb * halo * (1.0 - body);
	ALPHA = body;
}
