shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, blend_premul_alpha, shadows_disabled;
#include "fx_common.gdshaderinc"
// Xoáy trên đất, hút vào giữa.
void fragment() {
	vec2 p = UV * 2.0 - 1.0;
	float r = length(p);
	float a = atan(p.y, p.x);
	float body = 0.0;
	float hot = 0.0;
	float arms = 0.5 + 0.5 * cos(a * 3.0 + log(max(r, 0.02)) * 6.0 + t * 16.0 + seed * 6.0);
	float size = mix(0.5, 0.98, ease_out(t));
	body = smoothstep(size, size * 0.55, r) * smoothstep(0.0, 0.25, r) * mix(0.2, 1.0, smoothstep(0.35, 0.85, arms)) * live(0.12, 0.6);
	hot = smoothstep(0.75, 1.0, arms) * (1.0 - r);
	body = clamp(body, 0.0, 1.0) * color.a;
	hot = clamp(hot, 0.0, 1.0);
	// Màu đã nhân độ đục: phần nóng cộng thêm ánh sáng, phần còn lại che nền như thường.
	ALBEDO = mix(color.rgb, core.rgb, hot) * body;
	ALPHA = body * (1.0 - hot * 0.4);
}
