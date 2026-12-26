shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, blend_premul_alpha, shadows_disabled;
#include "fx_common.gdshaderinc"
// Cột lốc xoáy.
void fragment() {
	vec2 p = UV * 2.0 - 1.0;
	float h = 1.0 - UV.y;
	float body = 0.0;
	float hot = 0.0;
	float sway = sin(h * 5.0 - t * 9.0) * 0.09;
	float wide = mix(0.2, 0.82, h * h * 0.6 + h * 0.4) * live(0.18, 0.7);
	float x = (p.x - sway) / max(wide, 0.01);
	float bands = 0.5 + 0.5 * sin(h * 24.0 + x * 2.6 - t * 26.0 + seed * 6.0);
	body = smoothstep(1.0, 0.5, abs(x)) * smoothstep(1.0, 0.85, abs(p.x)) * mix(0.25, 0.95, smoothstep(0.35, 0.8, bands)) * smoothstep(1.0, 0.75, h) * live(0.12, 0.65);
	hot = smoothstep(0.7, 1.0, bands) * (0.4 + 0.6 * abs(x));
	body = clamp(body, 0.0, 1.0) * color.a;
	hot = clamp(hot, 0.0, 1.0);
	// Màu đã nhân độ đục: phần nóng cộng thêm ánh sáng, phần còn lại che nền như thường.
	ALBEDO = mix(color.rgb, core.rgb, hot) * body;
	ALPHA = body * (1.0 - hot * 0.35);
}
