shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, blend_premul_alpha, shadows_disabled;
#include "fx_common.gdshaderinc"
#include "fx_matte.gdshaderinc"
// Một nhát lưỡi liềm quét ngang, đuôi kéo thêm hai vệt mảnh.
void fragment() {
	vec2 q = UV * 2.0 - 1.0 - vec2(-0.15, 0.25);
	float turn = (atan(q.y, q.x) + 2.9) / 2.9;
	float head = ease_out(min(t * 2.0, 1.0)) * 1.02;
	float back = smoothstep(0.25, 0.9, t) * 1.05;
	float part = clamp((turn - back) / max(head - back, 0.01), 0.0, 1.0);
	float r = length(q);
	// Dày nhất gần đầu đang quét.
	float wide = 0.2 * pow(part, 0.8) * smoothstep(1.0, 0.82, part);
	float deep = (wide - abs(r - 0.78)) * 4.5;
	deep = max(deep, (wide * 0.28 - abs(r - 0.46)) * 4.5);
	deep = max(deep, (wide * 0.2 - abs(r - 0.98)) * 4.5);
	deep = min(deep, (0.05 - q.y) * 6.0);
	float body = cut(deep, 0.0) * step(0.001, part) * color.a;
	ALBEDO = matte(deep * 1.5 + (r - 0.78) * 1.6 + 0.15, deep) * body;
	ALPHA = body;
}
