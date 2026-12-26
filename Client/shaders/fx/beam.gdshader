shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, blend_premul_alpha, shadows_disabled;
#include "fx_common.gdshaderinc"
// Dải sáng nối hai đơn vị, dọc theo UV.x.
void fragment() {
	vec2 p = UV * 2.0 - 1.0;
	float body = 0.0;
	float hot = 0.0;
	float wave = p.y + sin(UV.x * 9.0 - t * 14.0 + seed * 6.0) * 0.2 + edge(UV.x * 6.0 + floor(t * 8.0)) * 0.3 * rough;
	float twin = p.y - sin(UV.x * 9.0 - t * 14.0 + seed * 6.0) * 0.34;
	float ends = smoothstep(0.0, 0.08, UV.x) * smoothstep(1.0, 0.92, UV.x);
	float drawn = smoothstep(t * 3.5, t * 3.5 - 0.3, UV.x) * smoothstep(t * 2.0 - 1.1, t * 2.0 - 0.6, UV.x);
	body = max(smoothstep(0.5, 0.08, abs(wave)), 0.6 * smoothstep(0.2, 0.02, abs(twin))) * ends * drawn;
	hot = max(smoothstep(0.22, 0.0, abs(wave)), smoothstep(0.1, 0.0, abs(twin)));
	body = clamp(body, 0.0, 1.0) * color.a;
	hot = clamp(hot, 0.0, 1.0);
	// Màu đã nhân độ đục: phần nóng cộng thêm ánh sáng, phần còn lại che nền như thường.
	ALBEDO = mix(color.rgb, core.rgb, hot) * body;
	ALPHA = body * (1.0 - hot * 0.5);
}
