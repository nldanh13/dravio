shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, blend_premul_alpha, shadows_disabled;
#include "fx_common.gdshaderinc"
// Cụm gai đá, băng hoặc dây gai đâm lên.
void fragment() {
	vec2 p = UV * 2.0 - 1.0;
	float h = 1.0 - UV.y;
	float body = 0.0;
	float hot = 0.0;
	for (int i = 0; i < 5; i++) {
		float side = float(i) - 2.0;
		float late = abs(side) * 0.05;
		float grow = ease_back(clamp((t - late) * 5.0, 0.0, 1.0)) * smoothstep(1.0, 0.7, t);
		float tall = mix(0.72, 0.4, abs(side) / 2.0) * mix(0.8, 1.0, hash(vec2(side, floor(seed * 40.0)))) * grow;
		vec2 q = vec2(p.x - side * 0.24, h);
		q.x -= q.y * side * 0.26;
		float wide = 0.2 * (1.0 - q.y / max(tall, 0.01)) * smoothstep(-0.1, 0.15, q.y + 0.1);
		float inside = smoothstep(0.0, 0.02, wide - abs(q.x)) * step(q.y, tall);
		if (inside > 0.0) {
			body = max(body, inside);
			hot = mix(hot, q.x < 0.0 ? 0.85 : 0.12 + 0.3 * q.y, inside);
		}
	}
	body *= smoothstep(1.0, 0.75, t) * smoothstep(0.0, 0.03 + 0.12 * p.x * p.x, h);
	body = clamp(body, 0.0, 1.0) * color.a;
	hot = clamp(hot, 0.0, 1.0);
	// Màu đã nhân độ đục: phần nóng cộng thêm ánh sáng, phần còn lại che nền như thường.
	ALBEDO = mix(color.rgb, core.rgb, hot) * body;
	ALPHA = body * (1.0 - hot * 0.15);
}
