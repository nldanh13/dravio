shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, blend_premul_alpha, shadows_disabled;
#include "fx_common.gdshaderinc"
#include "fx_book.gdshaderinc"
// Đạn bay, đầu ở bên phải. form chọn hình theo nguyên tố, cùng thứ tự với FxLibrary.FORMS.
uniform sampler2D grain : filter_linear, repeat_enable;
uniform int form = 0;
// Bề dài tấm so với bề cao, để đầu đạn luôn tròn khi đuôi còn ngắn.
uniform float reach = 3.0;

mat2 turn(float a) {
	return mat2(vec2(cos(a), sin(a)), vec2(-sin(a), cos(a)));
}

void fragment() {
	// Gốc ở tâm đầu đạn, đơn vị là nửa bề cao tấm.
	vec2 p = vec2((UV.x - 1.0) * 2.0 * reach + 1.0, 1.0 - UV.y * 2.0);
	float back = clamp(-p.x / max(2.0 * reach - 1.2, 0.1), 0.0, 1.0);
	float torn = texture(grain, vec2(p.x * 0.09 + t * 1.8 + seed, p.y * 0.22 + seed)).r;
	float r = length(p);
	// Đuôi hơi chung, từng nguyên tố dùng đậm nhạt khác nhau.
	float wide = mix(0.5, 0.06, sqrt(back)) + (torn - 0.5) * 0.5 * smoothstep(0.0, 0.4, back);
	float mist = smoothstep(0.0, 0.5, 1.0 - abs(p.y + (torn - 0.5) * 0.5 * back) / max(wide, 0.02)) * step(p.x, 0.0) * smoothstep(1.0, 0.3, back) * smoothstep(0.2, 0.6, torn + 0.3 * (1.0 - back));
	float body = 0.0;
	float hot = 0.0;
	// Đuôi lửa: chính là luồng phun quay ngược, gốc luồng nằm ở đầu đạn.
	vec4 wake = book_at(vec2((0.35 - p.x) * 0.13, 0.52 + p.y * 0.2), vec2(4.0, 8.0), 9.0 + t * 9.0);
	wake.r = smoothstep(0.05, 0.5, wake.r) * smoothstep(1.0, 0.6, back) * smoothstep(0.35, 0.0, p.x);
	mist = max(mist * 0.4, wake.r * smoothstep(-0.1, -0.5, p.x));
	if (form == 0) {
		// Cầu lửa, lưỡi lửa liếm ngược về sau.
		float lick = texture(grain, vec2(atan(p.y, p.x) * 0.32 + seed, r * 0.35 - t * 1.6)).r;
		float ball = smoothstep(0.62, 0.22, r + (lick - 0.45) * 0.75);
		body = max(wake.r, ball);
		hot = max(wake.g * wake.r, ball * 0.95);
	} else if (form == 1) {
		// Chiếc lá xoay, hai lá nhỏ bay theo.
		for (int i = 0; i < 3; i++) {
			float own = float(i);
			vec2 q = turn(t * 9.0 + own * 2.1 + seed * 6.0) * (p - vec2(-own * reach * 0.5, sin(t * 11.0 + own * 2.0) * 0.28 * min(own, 1.0))) / (0.95 - own * 0.22);
			float leaf = 0.36 * (1.0 - q.x * q.x / 0.6) - abs(q.y);
			float shape = smoothstep(0.0, 0.06, leaf) * step(abs(q.x), 0.77);
			body = max(body, shape);
			hot = mix(hot, max(0.75 * smoothstep(0.05, 0.0, abs(q.y)), q.y > 0.0 ? 0.5 : 0.1), shape);
		}
		body = max(body, mist * 0.4);
	} else if (form == 2) {
		// Tảng đá lăn có mặt sáng mặt tối, bụi phía sau.
		vec2 q = turn(-t * 7.0) * p;
		float a = atan(q.y, q.x) / 6.28318 * 6.0 + seed;
		float side = floor(a);
		float edge_at = 0.56 + 0.13 * hash(vec2(side, 7.0)) - 0.1 * abs(fract(a) - 0.5);
		float rock = smoothstep(edge_at, edge_at - 0.05, r);
		body = max(rock, mist * 0.6);
		hot = mix(0.5, clamp(0.35 + 0.5 * p.y + 0.25 * (hash(vec2(side, 3.0)) - 0.5), 0.0, 0.9), rock);
	} else if (form == 3) {
		// Tia sét gãy khúc, đổi dáng liên tục.
		float beat = floor(t * 14.0) + seed * 30.0;
		float path = (zigzag(p.x * 0.55 + beat * 0.37) * 0.2 + zigzag(p.x * 1.3 - beat * 0.61) * 0.1) * smoothstep(0.6, -0.4, p.x);
		float line = abs(p.y - path);
		float along = step(p.x, 0.2) * smoothstep(1.0, 0.5, back);
		body = max((smoothstep(0.16, 0.03, line) + 0.3 * smoothstep(0.5, 0.0, line)) * along, smoothstep(0.55, 0.0, r));
		hot = max(smoothstep(0.08, 0.0, line) * along, smoothstep(0.35, 0.05, r));
	} else if (form == 4) {
		// Khối nước rung, giọt rơi lại phía sau.
		float a = atan(p.y, p.x);
		float blob = 0.52 + 0.05 * sin(a * 3.0 + t * 20.0) - length(vec2(p.x * (p.x > 0.0 ? 1.0 : 0.72), p.y));
		for (int i = 1; i < 4; i++) {
			float own = float(i);
			blob = max(blob, 0.24 - own * 0.045 - length(p - vec2(-0.4 - own * reach * 0.36, sin(own * 2.6 + seed * 6.0 + t * 6.0) * 0.22)));
		}
		body = smoothstep(0.0, 0.05, blob) * 0.88;
		hot = max(smoothstep(0.12, 0.02, blob) * 0.7, smoothstep(0.2, 0.08, length(p - vec2(0.12, 0.2))));
	} else if (form == 5) {
		// Mũi băng nhiều mặt, hơi lạnh kéo sau.
		vec2 q = vec2(p.x > 0.0 ? p.x / 0.95 : p.x / 1.5, p.y / 0.42);
		float crystal = smoothstep(0.0, 0.06, 1.0 - abs(q.x) - abs(q.y));
		body = max(crystal, mist * 0.55);
		hot = mix(0.8, p.y > 0.06 ? 0.9 : p.y > -0.08 ? 0.45 : 0.1, crystal);
	} else if (form == 6) {
		// Ba lưỡi gió hình trăng khuyết nối nhau.
		for (int i = 0; i < 3; i++) {
			float own = float(i);
			vec2 q = (p - vec2(-own * reach * 0.42, 0.0)) / (1.0 - own * 0.2);
			float moon = smoothstep(0.0, 0.1, 0.86 - length(q + vec2(0.35, 0.0))) * smoothstep(0.0, 0.3, length(q + vec2(0.72, 0.0)) - 0.86);
			body = max(body, moon * (1.0 - own * 0.3));
		}
		hot = body * 0.75;
		body = max(body * 0.9, mist * 0.35);
	} else if (form == 7) {
		// Sao bốn cánh, vệt sáng thẳng.
		vec2 q = abs(turn(t * 3.0) * p);
		float ray = max(smoothstep(0.1, 0.0, q.x * q.y * 3.0) * smoothstep(0.85, 0.2, r), smoothstep(0.42, 0.1, r));
		float streak_line = smoothstep(0.3 * (1.0 - back), 0.0, abs(p.y)) * step(p.x, 0.0) * smoothstep(1.0, 0.1, back);
		body = max(ray, streak_line * 0.8);
		hot = max(ray * smoothstep(0.7, 0.1, r), streak_line * 0.5);
	} else {
		// Cầu tối viền sáng, khói cuộn theo sau.
		float rim = smoothstep(0.17, 0.0, abs(r - 0.46 - (torn - 0.5) * 0.12));
		body = max(max(smoothstep(0.56, 0.44, r), rim), mist * 0.85);
		hot = rim * 0.8 * smoothstep(0.65, 0.3, r);
	}
	body = clamp(body, 0.0, 1.0) * smoothstep(0.0, 0.1, t) * color.a;
	hot = clamp(hot, 0.0, 1.0);
	// Màu đã nhân độ đục: phần nóng cộng thêm ánh sáng, phần còn lại che nền như thường.
	float halo = pow(max(1.0 - r, 0.0), 2.0) * 0.8 * heat;
	vec3 paint = form == 0 ? burn(hot, 0.7) : mix(color.rgb, core.rgb, hot);
	ALBEDO = paint * body + color.rgb * halo * (1.0 - body);
	ALPHA = body * (form == 1 || form == 2 || form == 5 ? 1.0 - hot * 0.05 : form == 0 ? 1.0 : 1.0 - hot * 0.35);
}
