shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, blend_premul_alpha, shadows_disabled;
#include "fx_common.gdshaderinc"
// Cột sáng rọi xuống: lõi trắng, tia dọc lay động, vành sáng leo dần lên quanh cột.
uniform sampler2D grain : filter_linear, repeat_enable;

void fragment() {
	vec2 p = UV * 2.0 - 1.0;
	float h = 1.0 - UV.y;
	float wide = 0.7 * live(0.12, 0.3) + 0.02;
	float x = p.x / wide;
	float rays = texture(grain, vec2(x * 0.35 + seed + t * 0.12, h * 0.05 + t * 0.2)).r;
	float fine = texture(grain, vec2(x * 1.1 - seed - t * 0.2, h * 0.04)).r;
	float curtain = smoothstep(1.0, 0.25, abs(x)) * mix(0.3, 1.0, smoothstep(0.35, 0.7, rays * 0.6 + fine * 0.4));
	float heart = smoothstep(0.42, 0.0, abs(x)) * smoothstep(0.75, 0.1, t);
	float top = smoothstep(1.0, 0.45, h + (rays - 0.5) * 0.35);
	float body = max(curtain * 0.75, heart * 0.9) * top * smoothstep(0.0, 0.05 + 0.2 * p.x * p.x, h);
	// Ba vành elip trôi lên.
	for (int i = 0; i < 3; i++) {
		float up = fract(t * 1.7 + float(i) / 3.0) * 0.75;
		float ring = length(vec2(x / 1.05, (h - up - 0.06) * 6.5));
		body = max(body, smoothstep(0.16, 0.0, abs(ring - 1.0)) * smoothstep(0.75, 0.3, up) * 0.8);
	}
	float pool = smoothstep(0.95, 0.0, length(vec2(p.x, h * 3.2)));
	body = max(body, pool * 0.8) * smoothstep(1.0, 0.65, t);
	float hot = clamp(max(heart, pool * pool) + 0.45 * smoothstep(0.5, 0.75, fine), 0.0, 1.0);
	body = clamp(body, 0.0, 1.0) * color.a;
	// Màu đã nhân độ đục: phần nóng cộng thêm ánh sáng, phần còn lại che nền như thường.
	ALBEDO = mix(mix(color.rgb, core.rgb, hot), vec3(1.0), heart * 0.6) * body;
	ALPHA = body * (1.0 - hot * 0.45);
}
