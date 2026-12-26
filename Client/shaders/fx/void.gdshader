shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, blend_premul_alpha, shadows_disabled;
#include "fx_common.gdshaderinc"
#include "fx_matte.gdshaderinc"
// Hố tối co lại: viền xoáy ba cánh gọn quanh mục tiêu, ở giữa chỉ tối nhẹ.
void fragment() {
	vec2 p = UV * 2.0 - 1.0;
	float r = length(p);
	float size = 0.85 * live(0.2, 0.45);
	float arms = 0.5 + 0.5 * cos(atan(p.y, p.x) * 3.0 - r * 5.0 - t * 20.0 + seed * 6.0);
	float deep = ((0.05 + 0.11 * arms) * smoothstep(0.0, 0.3, size) - abs(r - size * 0.8 - arms * 0.04)) * 5.0;
	float rim = cut(deep, 0.0);
	float hole = cut(size * 0.78 - r, 0.0) * 0.3;
	float body = max(rim, hole) * color.a;
	ALBEDO = mix(color.rgb * 0.5, matte(deep * 1.5 + 0.1, deep), rim) * body;
	ALPHA = body;
}
