shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, blend_premul_alpha, shadows_disabled;
#include "fx_common.gdshaderinc"
// Vùng cảnh báo: viền đậm, lấp đầy dần tới lúc ra chiêu.
void fragment() {
	vec2 p = UV * 2.0 - 1.0;
	float r = length(p);
	float a = atan(p.y, p.x);
	float body = 0.0;
	float hot = 0.0;
	float rim = smoothstep(0.07, 0.03, abs(r - 0.9));
	float ticks = step(0.35, fract(a * 2.5465));
	body = max(rim * mix(0.75, 1.0, ticks), 0.5 * step(r, 0.88 * t)) * smoothstep(0.0, 0.05, t);
	hot = smoothstep(0.05, 0.0, abs(r - 0.88 * t)) * step(r, 0.9);
	body = clamp(body, 0.0, 1.0) * color.a;
	hot = clamp(hot, 0.0, 1.0);
	// Màu đã nhân độ đục: phần nóng cộng thêm ánh sáng, phần còn lại che nền như thường.
	ALBEDO = mix(color.rgb, core.rgb, hot) * body;
	ALPHA = body * (1.0 - hot * 0.0);
}
