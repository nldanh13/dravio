shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, blend_premul_alpha, shadows_disabled;
#include "fx_common.gdshaderinc"
// Cột sáng rọi xuống.
void fragment() {
	vec2 p = UV * 2.0 - 1.0;
	float h = 1.0 - UV.y;
	float body = 0.0;
	float hot = 0.0;
	float wide = 0.62 * live(0.2, 0.35) + 0.04;
	float x = abs(p.x) / wide;
	float rise = noise(vec2(p.x * 9.0 + seed * 9.0, h * 3.0 - t * 7.0));
	body = 0.72 * smoothstep(1.0, 0.2, x) * mix(0.65, 1.0, rise) * smoothstep(1.0, 0.55, h) * smoothstep(0.0, 0.06 + 0.25 * p.x * p.x, h) * smoothstep(1.0, 0.7, t);
	body += 0.7 * smoothstep(0.8, 0.0, length(vec2(p.x, h * 3.0))) * smoothstep(1.0, 0.5, t);
	hot = smoothstep(0.5, 0.0, x) * 0.85;
	body = clamp(body, 0.0, 1.0) * color.a;
	hot = clamp(hot, 0.0, 1.0);
	// Màu đã nhân độ đục: phần nóng cộng thêm ánh sáng, phần còn lại che nền như thường.
	ALBEDO = mix(color.rgb, core.rgb, hot) * body;
	ALPHA = body * (1.0 - hot * 0.65);
}
