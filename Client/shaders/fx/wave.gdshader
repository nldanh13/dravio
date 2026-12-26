shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, blend_premul_alpha, shadows_disabled;
#include "fx_common.gdshaderinc"
// Nước tóe lên thành vương miện.
void fragment() {
	vec2 p = UV * 2.0 - 1.0;
	float h = 1.0 - UV.y;
	float body = 0.0;
	float hot = 0.0;
	float up = sin(pow(t, 0.55) * PI);
	float lobes = 0.68 + 0.32 * abs(cos(p.x * 9.0 + seed * 3.0));
	float top = 0.92 * up * lobes * (1.0 - p.x * p.x * 0.75);
	float edge_line = top + (noise(vec2(p.x * 9.0 + seed * 9.0, t * 6.0)) - 0.5) * 0.12 * up;
	float under = smoothstep(edge_line, edge_line - 0.04, h);
	body = under * mix(0.75, 0.2, clamp(1.0 - h / max(top, 0.01), 0.0, 1.0)) * smoothstep(1.0, 0.8, abs(p.x)) * smoothstep(0.0, 0.05 + 0.2 * p.x * p.x, h) * smoothstep(1.0, 0.7, t);
	hot = under * smoothstep(0.16, 0.0, edge_line - h);
	body = clamp(body, 0.0, 1.0) * color.a;
	hot = clamp(hot, 0.0, 1.0);
	// Màu đã nhân độ đục: phần nóng cộng thêm ánh sáng, phần còn lại che nền như thường.
	ALBEDO = mix(color.rgb, core.rgb, hot) * body;
	ALPHA = body * (1.0 - hot * 0.35);
}
