shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, blend_premul_alpha, shadows_disabled;
#include "fx_common.gdshaderinc"
// Vệt nguyên tố còn lại trên đất dưới chân mục tiêu, tan dần. form chọn hình, cùng thứ tự với FxLibrary.FORMS.
uniform sampler2D grain : filter_linear, repeat_enable;
uniform int form = 0;

void fragment() {
	vec2 p = UV * 2.0 - 1.0;
	float r = length(p);
	float a = atan(p.y, p.x);
	float cloud = texture(grain, p * 0.3 + seed).r;
	float fine = texture(grain, p * 0.8 - seed).r;
	float spread = 0.88 * ease_out(min(t * 6.0, 1.0));
	// Mép loang lổ, không tròn đều.
	float patch_ = smoothstep(0.0, 0.035, spread - r - (cloud - 0.5) * 0.7);
	float fade = smoothstep(1.0, 0.5, t);
	float body = 0.0;
	float hot = 0.0;
	vec3 base = color.rgb;
	if (form == 0) {
		// Đất cháy sém, than hồng nguội dần.
		base = vec3(0.12, 0.05, 0.03);
		float ember = smoothstep(0.1, 0.0, abs(fine - 0.5 + 0.08 * sin(t * 9.0))) * smoothstep(1.0, 0.1, t);
		body = patch_ * 0.55;
		hot = ember;
	} else if (form == 1) {
		// Rêu cỏ mọc lên, điểm hoa nhỏ.
		vec2 cell = floor(p * 5.0);
		vec2 spot = fract(p * 5.0) - 0.5 - (vec2(hash(cell + 1.0), hash(cell + 5.0)) - 0.5) * 0.5;
		body = patch_ * (0.35 + 0.35 * smoothstep(0.4, 0.6, fine));
		hot = smoothstep(0.17, 0.11, length(spot)) * step(0.62, hash(cell + floor(seed * 50.0)));
	} else if (form == 2) {
		// Đất nứt và sỏi vụn.
		float lines = smoothstep(0.05, 0.0, abs(cloud - 0.5)) + smoothstep(0.035, 0.0, abs(fine - 0.45));
		base = color.rgb * 0.55;
		body = patch_ * (0.22 + 0.6 * clamp(lines, 0.0, 1.0));
	} else if (form == 3) {
		// Tia điện nhỏ còn chạy quanh, thưa dần.
		float beat = floor(t * 16.0);
		float web = abs(texture(grain, p * 0.4 + beat * 0.37 + seed).r - 0.5);
		hot = smoothstep(0.035, 0.0, web) * step(hash(vec2(beat, floor(seed * 90.0))), 1.0 - t);
		body = patch_ * max(0.22, hot);
	} else if (form == 4) {
		// Vũng nước có gợn lan.
		float wave = sin(r * 22.0 - t * 34.0) * smoothstep(1.0, 0.2, t);
		float edge_line = smoothstep(0.16, 0.0, abs(spread - r - (cloud - 0.5) * 0.7 - 0.12));
		body = patch_ * 0.5;
		hot = max(smoothstep(0.75, 1.0, wave) * 0.7, edge_line * 0.65);
	} else if (form == 5) {
		// Sương giá với tinh thể sáu cánh.
		float arms = abs(sin(a * 3.0)) * r;
		float twig = abs(fract(r * 5.0 - abs(sin(a * 3.0)) * 1.2) - 0.5) * smoothstep(0.4, 0.0, arms);
		hot = max(smoothstep(0.05, 0.01, arms), smoothstep(0.36, 0.48, twig) * 0.8);
		body = patch_ * (0.4 + 0.5 * hot);
		hot = max(hot, 0.45 * fine + 0.2);
	} else if (form == 6) {
		// Bụi cuốn vòng rồi lắng.
		float swirl = texture(grain, vec2(a / 6.28318 * 2.0 + log(max(r, 0.05)) * 0.35 + t * 1.6, r * 0.35 + seed)).r;
		body = patch_ * smoothstep(0.42, 0.68, swirl) * 0.6 * smoothstep(0.05, 0.3, r);
		hot = 0.5;
	} else if (form == 7) {
		// Vệt sáng ấm với tia mảnh.
		float rays = pow(abs(cos(a * 6.0 + seed * 6.0)), 14.0) * smoothstep(0.95, 0.2, r);
		body = smoothstep(0.9, 0.0, r) * 0.45 + rays * 0.35;
		hot = smoothstep(0.7, 0.0, r) + rays * 0.5;
	} else {
		// Khói tối bò sát đất.
		float creep = texture(grain, p * 0.45 + vec2(t * 0.35, -t * 0.25) + seed).r;
		body = patch_ * smoothstep(0.25, 0.65, creep) * 0.7;
		hot = smoothstep(0.62, 0.75, creep) * 0.35;
	}
	body = clamp(body, 0.0, 1.0) * fade * color.a;
	hot = clamp(hot, 0.0, 1.0);
	// Màu đã nhân độ đục: phần nóng cộng thêm ánh sáng, phần còn lại che nền như thường.
	ALBEDO = mix(base, form == 0 ? color.rgb * 1.2 : core.rgb, hot) * body;
	ALPHA = body * (1.0 - hot * 0.3);
}
