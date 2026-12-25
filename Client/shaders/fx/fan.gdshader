shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, blend_premul_alpha, shadows_disabled;
#include "fx_common.gdshaderinc"
// Luồng quạt phóng ra từ giữa cạnh dưới, có lửa khói cuộn bên trong.
void fragment() {
	vec2 p = UV * 2.0 - 1.0;
	float h = 1.0 - UV.y;
	float body = 0.0;
	float hot = 0.0;
	vec2 q = vec2(p.x * 0.5, h);
	float reach = length(q);
	float side = abs(atan(q.x, max(q.y, 0.001)));
	float front = ease_out(t) * 1.1;
	float roll = fbm(vec2(atan(q.x, max(q.y, 0.001)) * 7.0 + seed * 9.0, reach * 6.0 - t * 9.0));
	body = smoothstep(0.55, 0.25, side + (roll - 0.5) * 0.35) * smoothstep(front, front - 0.25, reach + (roll - 0.5) * 0.15);
	body *= smoothstep(1.0, 0.7, abs(p.x)) * smoothstep(0.02, 0.14, reach) * smoothstep(1.0, 0.75, reach) * mix(0.35, 1.0, smoothstep(0.25, 0.65, roll)) * smoothstep(1.0, 0.55, t);
	hot = smoothstep(0.4, 0.8, roll) * smoothstep(0.42, 0.0, side) * (1.0 - reach * 0.6);
	body = clamp(body, 0.0, 1.0) * color.a;
	hot = clamp(hot, 0.0, 1.0);
	// Màu đã nhân độ đục: phần nóng cộng thêm ánh sáng, phần còn lại che nền như thường.
	ALBEDO = mix(color.rgb, core.rgb, hot) * body;
	ALPHA = body * (1.0 - hot * 0.45);
}
