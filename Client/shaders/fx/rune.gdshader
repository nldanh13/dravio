shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, blend_premul_alpha, shadows_disabled;
#include "fx_common.gdshaderinc"
// Vòng phép dưới chân: hai vành xoay ngược và sao sáu cánh.
void fragment() {
	vec2 p = UV * 2.0 - 1.0;
	float r = length(p);
	float a = atan(p.y, p.x);
	float body = 0.0;
	float hot = 0.0;
	float turn = t * 1.6 + seed * 6.0;
	float outer = smoothstep(0.045, 0.012, abs(r - 0.92));
	float inner = smoothstep(0.03, 0.008, abs(r - 0.7));
	float ticks = smoothstep(0.05, 0.0, abs(r - 0.81)) * step(0.55, fract((a + turn) * 1.9099));
	float star = 0.0;
	for (int i = 0; i < 3; i++) {
		float b = -turn + float(i) * 1.0472;
		star = max(star, smoothstep(0.03, 0.006, abs(abs(dot(p, vec2(cos(b), sin(b)))) - 0.35)));
	}
	star *= step(r, 0.7);
	float drawn = smoothstep(0.0, 0.1, t * 1.7 - fract((a + 3.14159) / 6.28318));
	body = (max(max(outer, inner), max(ticks, star * 0.8)) * drawn + 0.22 * smoothstep(1.0, 0.0, r)) * smoothstep(1.0, 0.8, t);
	hot = max(outer, star) * 0.35 + t * 0.2;
	body = clamp(body, 0.0, 1.0) * color.a;
	hot = clamp(hot, 0.0, 1.0);
	// Màu đã nhân độ đục: phần nóng cộng thêm ánh sáng, phần còn lại che nền như thường.
	ALBEDO = mix(color.rgb, core.rgb, hot) * body;
	ALPHA = body * (1.0 - hot * 0.35);
}
