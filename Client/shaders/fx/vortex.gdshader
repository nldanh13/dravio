shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, blend_premul_alpha, shadows_disabled;
#include "fx_common.gdshaderinc"
#include "fx_matte.gdshaderinc"
// Xoáy trên đất, hút vào giữa: ba cánh cong thuôn, mảng phẳng.
void fragment() {
	vec2 p = UV * 2.0 - 1.0;
	float r = length(p);
	float size = mix(0.4, 0.95, ease_out(t)) * smoothstep(1.0, 0.8, t);
	float arms = 0.5 + 0.5 * cos(atan(p.y, p.x) * 3.0 + log(max(r, 0.02)) * 5.0 + t * 16.0 + seed * 6.0);
	float part = r / max(size, 0.01);
	// Cánh dày ở giữa đường, nhọn ở rìa và ở tâm.
	float deep = (arms - mix(0.45, 1.0, max(part, smoothstep(0.2, 0.0, part)))) * 1.1;
	float body = cut(deep, 0.0) * 0.92 * color.a;
	ALBEDO = matte(deep * 1.7 + 0.1, deep) * body;
	ALPHA = body;
}
