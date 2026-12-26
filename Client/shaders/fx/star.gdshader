shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, blend_premul_alpha, shadows_disabled;
#include "fx_common.gdshaderinc"
// Lóe hình sao tại chỗ trúng.
void fragment() {
	vec2 p = UV * 2.0 - 1.0;
	float r = length(p);
	float a = atan(p.y, p.x);
	float body = 0.0;
	float hot = 0.0;
	float ray = pow(abs(cos(a * 3.0 + seed * 6.0)), 6.0);
	float size = mix(0.3, 0.95, ease_out(t)) * mix(0.35, 1.0, ray);
	body = smoothstep(size, size * 0.3, r) * (1.0 - t) * (1.0 - t * 0.5);
	hot = smoothstep(size * 0.7, 0.0, r);
	body = clamp(body, 0.0, 1.0) * color.a;
	hot = clamp(hot, 0.0, 1.0);
	// Màu đã nhân độ đục: phần nóng cộng thêm ánh sáng, phần còn lại che nền như thường.
	ALBEDO = mix(color.rgb, core.rgb, hot) * body;
	ALPHA = body * (1.0 - hot * 0.6);
}
