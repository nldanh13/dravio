shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, blend_premul_alpha, shadows_disabled;
#include "fx_common.gdshaderinc"
// Ngọn lửa bùng lên từ chân.
void fragment() {
	vec2 p = UV * 2.0 - 1.0;
	float h = 1.0 - UV.y;
	float body = 0.0;
	float hot = 0.0;
	float lick = fbm(vec2(p.x * 2.6 + seed * 9.0, h * 2.4 - t * 3.6));
	float grow = ease_out(min(t * 2.4, 1.0));
	float shape = (1.0 - h / max(grow, 0.01)) * 0.95 - abs(p.x) * (0.8 + h * 0.6) + (lick - 0.45) * 0.9 * smoothstep(0.0, 0.3, h);
	shape -= smoothstep(0.22, 0.0, h) * (0.15 + abs(p.x)) * 0.9;
	shape -= smoothstep(0.45, 1.0, t) * 1.1;
	body = smoothstep(0.0, 0.16, shape) * smoothstep(0.0, 0.05, h) * smoothstep(1.0, 0.85, abs(p.x));
	hot = smoothstep(0.2, 0.75, shape);
	body = clamp(body, 0.0, 1.0) * color.a;
	hot = clamp(hot, 0.0, 1.0);
	// Màu đã nhân độ đục: phần nóng cộng thêm ánh sáng, phần còn lại che nền như thường.
	ALBEDO = mix(color.rgb, core.rgb, hot) * body;
	ALPHA = body * (1.0 - hot * 0.5);
}
