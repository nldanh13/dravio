shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, blend_premul_alpha, shadows_disabled;
#include "fx_common.gdshaderinc"
// Khiên cầu gân lục giác, sáng lan từ dưới lên.
void fragment() {
	vec2 p = UV * 2.0 - 1.0;
	float r = length(p);
	float h = 1.0 - UV.y;
	float body = 0.0;
	float hot = 0.0;
	vec2 g = p * 4.0;
	vec2 s = vec2(1.0, 1.7320508);
	vec2 h1 = mod(g, s) - s * 0.5;
	vec2 h2 = mod(g - s * 0.5, s) - s * 0.5;
	vec2 c = dot(h1, h1) < dot(h2, h2) ? h1 : h2;
	float cell = smoothstep(0.42, 0.5, max(abs(c.x), dot(abs(c), normalize(s))));
	float ball = smoothstep(0.96, 0.92, r);
	float sweep = smoothstep(0.3, 0.0, abs(h - t * 2.2));
	float rim = pow(r, 5.0);
	body = ball * (0.08 + 0.65 * rim + (0.15 + 0.7 * sweep) * cell + 0.25 * sweep) * smoothstep(t * 2.4, t * 2.4 - 0.2, h) * smoothstep(1.0, 0.6, t);
	hot = max(rim * 0.8, sweep) * ball;
	body = clamp(body, 0.0, 1.0) * color.a;
	hot = clamp(hot, 0.0, 1.0);
	// Màu đã nhân độ đục: phần nóng cộng thêm ánh sáng, phần còn lại che nền như thường.
	ALBEDO = mix(color.rgb, core.rgb, hot) * body;
	ALPHA = body * (1.0 - hot * 0.4);
}
