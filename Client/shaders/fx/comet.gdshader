shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, blend_premul_alpha, shadows_disabled;
#include "fx_common.gdshaderinc"
// Đạn bay: đầu tròn ở bên phải, đuôi tơi dần về bên trái. Một tấm thay cho cả chuỗi chấm sáng.
uniform sampler2D grain : filter_linear, repeat_enable;
uniform float streak = 0.3;

void fragment() {
	float y = UV.y * 2.0 - 1.0;
	// Tấm dài gấp ba bề cao; tâm đầu đạn cách mép phải một bán kính.
	float x = (UV.x - 1.0) * 6.0 + 1.4;
	float torn = texture(grain, vec2(UV.x * 0.6 + t * 1.6 + seed, y * mix(0.2, 0.45, streak) + seed)).r;
	float back = clamp(-x / 4.4, 0.0, 1.0);
	float wide = mix(0.62, 0.08, pow(back, 0.75)) + (torn - 0.5) * 0.5 * smoothstep(0.0, 0.5, back);
	float side = x > 0.0 ? 1.0 - length(vec2(x, y)) / 0.62 : 1.0 - abs(y + (torn - 0.5) * 0.35 * back) / max(wide, 0.02);
	float body = smoothstep(0.0, 0.55, side) * smoothstep(1.0, 0.35, back) * mix(1.0, smoothstep(0.25, 0.6, torn), back);
	body *= smoothstep(0.0, 0.12, t) * color.a;
	float hot = smoothstep(0.3, 0.95, side) * (1.0 - back * 0.8);
	ALBEDO = mix(color.rgb, core.rgb, hot) * body;
	ALPHA = body * (1.0 - hot * 0.35);
}
