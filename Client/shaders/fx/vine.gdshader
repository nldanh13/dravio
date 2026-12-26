shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, blend_premul_alpha, shadows_disabled;
#include "fx_common.gdshaderinc"
// Dây leo vươn lên quấn quanh, lá bung hai bên.
void fragment() {
	vec2 p = UV * 2.0 - 1.0;
	float h = 1.0 - UV.y;
	float body = 0.0;
	float hot = 0.0;
	for (int i = 0; i < 4; i++) {
		float side = float(i) - 1.5;
		float grow = ease_out(clamp((t - abs(side) * 0.04) * 3.6, 0.0, 1.0)) * smoothstep(1.0, 0.75, t);
		float tall = mix(0.62, 0.85, hash(vec2(side, floor(seed * 40.0)))) * grow;
		float bow = side * 0.26 + sin(h * 7.0 + side * 2.0 + seed * 6.0) * 0.11 + side * h * 0.22;
		float stem = smoothstep(0.0, 0.02, 0.055 * (1.0 - h / max(tall, 0.01)) + 0.012 - abs(p.x - bow)) * step(h, tall);
		body = max(body, stem);
		hot = mix(hot, p.x < bow ? 0.5 : 0.12, stem);
		for (int k = 1; k < 4; k++) {
			float at = float(k) * 0.2 + 0.04 * side;
			float open = clamp((tall - at) * 5.0, 0.0, 1.0);
			float hand = mod(float(k + i), 2.0) * 2.0 - 1.0;
			float root = side * 0.26 + sin(at * 7.0 + side * 2.0 + seed * 6.0) * 0.11 + side * at * 0.22;
			vec2 q = vec2((p.x - root) * hand, h - at);
			q = vec2(q.x * 0.85 + q.y * 0.5, q.y * 0.85 - q.x * 0.5) / max(open, 0.01);
			float leaf = smoothstep(0.0, 0.015, 0.05 * (1.0 - pow((q.x - 0.1) / 0.11, 2.0)) - abs(q.y)) * step(0.01, open);
			body = max(body, leaf);
			hot = mix(hot, q.y > 0.0 ? 0.6 : 0.25, leaf);
		}
	}
	body = clamp(body, 0.0, 1.0) * smoothstep(1.0, 0.85, t) * smoothstep(0.0, 0.03, h) * color.a;
	ALBEDO = mix(color.rgb, core.rgb, hot) * body;
	ALPHA = body;
}
