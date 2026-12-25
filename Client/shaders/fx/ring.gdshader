shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, blend_premul_alpha, shadows_disabled;
#include "fx_common.gdshaderinc"
// Vòng lan trên đất.
void fragment() {
	vec2 p = UV * 2.0 - 1.0;
	float r = length(p);
	float a = atan(p.y, p.x);
	float body = 0.0;
	float hot = 0.0;
	float front = mix(0.1, 0.86, ease_out(t)) + edge(a) * 0.07;
	float width = mix(0.2, 0.05, t);
	body = smoothstep(width, 0.0, abs(r - front)) + 0.25 * smoothstep(0.2, 1.0, r / front) * step(r, front);
	body *= 1.0 - t * t;
	hot = smoothstep(width * 0.45, 0.0, abs(r - front));
	body = clamp(body, 0.0, 1.0) * color.a;
	hot = clamp(hot, 0.0, 1.0);
	// Màu đã nhân độ đục: phần nóng cộng thêm ánh sáng, phần còn lại che nền như thường.
	ALBEDO = mix(color.rgb, core.rgb, hot) * body;
	ALPHA = body * (1.0 - hot * 0.4);
}
