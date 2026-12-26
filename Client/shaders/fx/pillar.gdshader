shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, blend_premul_alpha, shadows_disabled;
#include "fx_common.gdshaderinc"
#include "fx_matte.gdshaderinc"
// Ánh sáng nâng lên quanh người: cột mỏng trong, các vệt thuôn vọt lên và hai vành ôm phía trước. Ở giữa để thoáng cho thấy người.
void fragment() {
	vec2 p = UV * 2.0 - 1.0;
	float h = 1.0 - UV.y;
	float wide = 0.62 * live(0.12, 0.55) + 0.02;
	float x = p.x / wide;
	float deep = -1.0;
	for (int i = 0; i < 9; i++) {
		float own = float(i);
		float luck = hash(vec2(own, floor(seed * 40.0)));
		// Vệt dồn ra hai bên, ít vệt chắn trước mặt.
		float way = (own - 4.0) / 4.0;
		way = sign(way) * mix(0.35, 1.0, abs(way));
		float age = fract(luck * 5.0 + t * 1.9);
		float low = age * 0.75;
		float part = clamp((h - low) / mix(0.16, 0.34, luck), 0.0, 1.0);
		float thin = 0.12 * pow(part, 0.6) * (1.0 - part) * 2.2 * sin(age * PI);
		deep = max(deep, (thin - abs(x - way * 0.92)) * 5.0);
	}
	for (int i = 0; i < 2; i++) {
		float up = fract(t * 1.3 + float(i) * 0.5) * 0.7;
		vec2 q = vec2(x / 1.02, (h - up - 0.1) * 5.5);
		// Chỉ nửa trước của vành, nên trông như quấn quanh người.
		float ring = (0.13 * smoothstep(0.7, 0.25, up) * sqrt(max(0.0, 1.0 - x * x)) - abs(length(q) - 1.0)) * 2.5;
		deep = max(deep, q.y < 0.0 ? ring : -1.0);
	}
	float streaks = cut(deep, 0.0);
	float column = cut(1.0 - abs(x), 0.0) * smoothstep(0.8, 0.0, h) * 0.3;
	float body = max(streaks, column) * smoothstep(0.0, 0.03, h) * smoothstep(1.0, 0.7, t) * color.a;
	ALBEDO = mix(mix(color.rgb, core.rgb, 0.5), matte(deep * 1.6 + 0.3, deep), streaks) * body;
	ALPHA = body;
}
