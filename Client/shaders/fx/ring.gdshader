shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, blend_premul_alpha, shadows_disabled;
#include "fx_common.gdshaderinc"
#include "fx_matte.gdshaderinc"
// Sóng xung kích trên đất: vành gọn chạy ra, mép trong răng cưa bụi, mỏng dần rồi đứt khúc.
void fragment() {
	vec2 p = UV * 2.0 - 1.0;
	float r = length(p);
	float front = mix(0.12, 0.92, ease_out(t)) + edge(atan(p.y, p.x)) * 0.02;
	// Lấy mẫu theo hướng chứ không theo góc nên không có đường nối.
	vec2 way = p / max(r, 0.001);
	float tooth = fbm(way * 5.0 + seed * 20.0 + r);
	float width = mix(0.13, 0.04, smoothstep(0.0, 0.8, t)) * mix(0.3, 1.5, tooth) - smoothstep(0.55, 1.0, t) * 0.09;
	float back = front - r;
	float deep = min(back, width - back) * 9.0;
	float body = cut(deep, 0.0) * 0.92 * color.a;
	ALBEDO = matte(0.75 - back / max(width, 0.02) * 0.7, deep) * body;
	ALPHA = body;
}
