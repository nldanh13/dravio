shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, blend_premul_alpha, shadows_disabled;
#include "fx_common.gdshaderinc"
// Cột lốc xoáy rỗng: vẽ mặt sau rồi mặt trước của ống, dải gió quấn quanh nên thấy rõ nó đang xoay.
uniform sampler2D grain : filter_linear, repeat_enable;

void fragment() {
	float h = 1.0 - UV.y;
	float life_ = live(0.14, 0.62);
	float sway = (sin(h * 4.0 - t * 11.0) * 0.1 + sin(h * 9.0 - t * 17.0) * 0.03) * smoothstep(0.0, 0.3, h);
	float wide = mix(0.16, 0.8, pow(h, 1.4)) * mix(0.5, 1.0, life_);
	float x = (UV.x * 2.0 - 1.0 - sway) / wide;
	float inside = smoothstep(1.0, 0.94, abs(x));
	float round_ = asin(clamp(x, -1.0, 1.0)) / 6.28318;
	float body = 0.0;
	float hot = 0.0;
	for (int i = 0; i < 2; i++) {
		// 0 là mặt sau, 1 là mặt trước; hai mặt chạy ngược chiều nhau trên màn hình.
		float turn = i == 0 ? 0.5 - round_ : round_;
		vec2 at = vec2(turn + t * 2.6 + seed, h * 1.15 - turn * 0.55 - t * 0.7);
		float gust = texture(grain, at * vec2(1.0, 1.3)).r;
		float thread = texture(grain, at * vec2(1.0, 4.0) + 0.37).r;
		float band = smoothstep(0.5, 0.54, gust * 0.65 + thread * 0.35);
		float own = band * (i == 0 ? 0.45 : 0.9);
		// Mép ống dày hơn vì nhìn xiên qua lớp gió.
		own = max(own, smoothstep(0.93, 0.95, abs(x)) * 0.6);
		body = mix(body, 1.0, own);
		hot = mix(hot, i == 0 ? 0.0 : smoothstep(0.54, 0.58, thread) * 0.55 + 0.25, own);
	}
	body *= inside * smoothstep(1.0, 0.72, h) * smoothstep(0.0, 0.05, h) * life_ * color.a;
	ALBEDO = mix(color.rgb, core.rgb, clamp(hot, 0.0, 1.0)) * body;
	ALPHA = body * 0.92;
}
