shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, blend_premul_alpha, shadows_disabled;
#include "fx_common.gdshaderinc"
#include "fx_matte.gdshaderinc"
// Dải sáng nối hai đơn vị, dọc theo UV.x: hai dải ruy băng xoắn nhau, thuôn hai đầu.
void fragment() {
	float y = UV.y * 2.0 - 1.0;
	float head = min(t * 3.2, 1.0);
	float back = clamp(t * 2.0 - 0.95, 0.0, 1.0);
	float part = clamp((UV.x - back) / max(head - back, 0.01), 0.0, 1.0);
	float taper = pow(max(part * (1.0 - part) * 4.0, 0.0), 0.35) * step(back, UV.x) * step(UV.x, head);
	float swing = UV.x * 9.0 - t * 14.0 + seed * 6.0;
	float bend = edge(UV.x * 6.0 + floor(t * 8.0)) * 0.3 * rough;
	float deep = (0.26 * taper - abs(y - sin(swing) * 0.32 - bend)) * 3.0;
	deep = max(deep, (0.14 * taper - abs(y + sin(swing) * 0.42 - bend)) * 3.0);
	float body = cut(deep, 0.0) * step(0.01, taper) * color.a;
	ALBEDO = matte(deep * 1.1 + 0.15, deep) * body;
	ALPHA = body;
}
