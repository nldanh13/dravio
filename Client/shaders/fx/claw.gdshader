shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, blend_premul_alpha, shadows_disabled;
#include "fx_common.gdshaderinc"
// Ba vệt móng quét chéo.
void fragment() {
	vec2 p = UV * 2.0 - 1.0;
	float body = 0.0;
	float hot = 0.0;
	vec2 q = vec2(p.x + p.y, p.y - p.x) * 0.7071;
	for (int i = -1; i <= 1; i++) {
		float across = abs(q.y + q.x * q.x * 0.22 - 0.12 - float(i) * 0.36);
		float along = clamp((q.x + 0.95) / 1.9 - float(i) * 0.05, 0.0, 1.0);
		float tip = max(sin(along * PI), 0.02);
		float drawn = smoothstep(t * 2.6, t * 2.6 - 0.25, along) * smoothstep(t * 1.8 - 0.8, t * 1.8 - 0.4, along) * smoothstep(0.02, 0.2, tip);
		body = max(body, smoothstep(0.15 * tip, 0.03 * tip, across) * drawn);
		hot = max(hot, smoothstep(0.08 * tip, 0.01, across) * drawn);
	}
	body *= step(abs(q.x), 0.95);
	body = clamp(body, 0.0, 1.0) * color.a;
	hot = clamp(hot, 0.0, 1.0);
	// Màu đã nhân độ đục: phần nóng cộng thêm ánh sáng, phần còn lại che nền như thường.
	ALBEDO = mix(color.rgb, core.rgb, hot) * body;
	ALPHA = body * (1.0 - hot * 0.5);
}
