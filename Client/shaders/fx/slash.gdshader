shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, blend_premul_alpha, shadows_disabled;
#include "fx_common.gdshaderinc"
// Một nhát lưỡi liềm quét ngang.
void fragment() {
	vec2 p = UV * 2.0 - 1.0;
	float body = 0.0;
	float hot = 0.0;
	vec2 q = p - vec2(-0.15, 0.25);
	float turn = clamp((atan(q.y, q.x) + 2.9) / 2.9, 0.0, 1.0);
	float along = 1.0 - turn;
	float tip = max(sin(turn * PI), 0.02);
	float middle = 0.86 - 0.12 * tip;
	float across = abs(length(q) - middle);
	float sweep = ease_out(t) * 1.5;
	float drawn = smoothstep(sweep, sweep - 0.2, turn) * smoothstep(sweep - 1.1, sweep - 0.45, turn) * smoothstep(0.02, 0.25, tip);
	body = smoothstep(0.24 * tip, 0.02, across) * drawn * step(q.y, 0.05) * smoothstep(1.0, 0.7, t);
	hot = smoothstep(0.1 * tip, 0.0, across) * drawn * mix(0.6, 1.0, along);
	body = clamp(body, 0.0, 1.0) * color.a;
	hot = clamp(hot, 0.0, 1.0);
	// Màu đã nhân độ đục: phần nóng cộng thêm ánh sáng, phần còn lại che nền như thường.
	ALBEDO = mix(color.rgb, core.rgb, hot) * body;
	ALPHA = body * (1.0 - hot * 0.5);
}
