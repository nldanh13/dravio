shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, blend_premul_alpha, shadows_disabled;
#include "fx_common.gdshaderinc"
// Hơi thở phun từ miệng (UV.x = 0) tới mục tiêu (UV.x = 1), loe dần. streak kéo vân thành tia: lửa và khói thì cuộn, nước và gió thì thành sợi.
uniform sampler2D grain : filter_linear, repeat_enable;
uniform float streak = 0.3;

void fragment() {
	float x = UV.x;
	float y = UV.y * 2.0 - 1.0;
	// Vân chạy theo luồng và nở cùng độ loe, nên nhìn như hơi bị đẩy ra chứ không phải ảnh trượt.
	float open = mix(0.1, 0.8, pow(x, 0.8));
	float across = y / open;
	float run = sqrt(x) * mix(0.9, 0.35, streak) - t * mix(1.5, 2.2, streak) + seed;
	float broad = texture(grain, vec2(run * 0.7, across * mix(0.16, 0.3, streak) + seed)).r;
	float fine = texture(grain, vec2(run * 1.6 + broad * 0.2, across * mix(0.36, 0.9, streak) - seed)).r;
	float puff = smoothstep(0.25, 0.8, broad * 0.55 + fine * 0.45);
	// Đầu luồng vọt tới đích rồi đuôi luồng rời khỏi miệng.
	float front = ease_out(min(t * 3.0, 1.0)) * 1.15;
	float tail = smoothstep(0.62, 1.0, t) * 1.15;
	float along = smoothstep(front, front - 0.3, x + (puff - 0.5) * 0.2) * smoothstep(tail - 0.25, tail + 0.05, x + (puff - 0.5) * 0.25 + 0.05);
	float side = 1.0 - abs(across) - (1.0 - puff) * mix(0.35, 0.85, x);
	float body = smoothstep(0.0, 0.35, side) * along * smoothstep(0.0, 0.03, x) * smoothstep(1.0, 0.72, x + (1.0 - puff) * 0.12);
	body *= mix(0.9, 0.55, x) * color.a;
	float hot = smoothstep(0.15, 0.9, side + (puff - 0.5) * 0.5) * mix(1.0, 0.35, x);
	// Màu đã nhân độ đục: phần nóng cộng thêm ánh sáng, phần còn lại che nền như thường.
	ALBEDO = mix(color.rgb, core.rgb, hot) * body;
	ALPHA = body * (1.0 - hot * 0.35);
}
