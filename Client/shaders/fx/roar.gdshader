shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, blend_premul_alpha, shadows_disabled;
#include "fx_common.gdshaderinc"
// Tiếng gầm: ba làn hơi cong nối nhau lan từ miệng (UV.x = 0), mỏng dần khi đi xa.
void fragment() {
	vec2 q = vec2(UV.x, (UV.y - 0.5) * 0.9);
	float r = length(q);
	float angle = atan(q.y, max(q.x, 0.001));
	float body = 0.0;
	for (int i = 0; i < 3; i++) {
		float at = clamp((t - float(i) * 0.14) * 1.5, 0.0, 1.0);
		float way = r + sin(angle * 9.0 + seed * 6.0 + float(i)) * 0.012 - ease_out(at);
		body = max(body, smoothstep(0.05, 0.0, abs(way)) * smoothstep(0.0, 0.1, at) * smoothstep(0.85, 0.2, at));
	}
	body *= smoothstep(0.46, 0.22, abs(angle)) * smoothstep(0.03, 0.12, r) * color.a * 0.7;
	ALBEDO = mix(color.rgb, core.rgb, 0.45) * body;
	ALPHA = body * 0.85;
}
