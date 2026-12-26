shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, blend_premul_alpha, shadows_disabled;
#include "fx_common.gdshaderinc"
#include "fx_matte.gdshaderinc"
// Cú nổ có đà theo hướng đòn đánh (bên phải tấm), tâm ở (36%, 62%): các cục bung hết trong chớp mắt rồi bị khoét rỗng từ tâm ra.
// Băng, đất, sét văng mảnh có góc; các nguyên tố khác là cục tròn.
uniform sampler2D grain : filter_linear, repeat_enable;
uniform int form = 0;

void fragment() {
	vec2 p = vec2(UV.x - 0.36, 0.62 - UV.y) * 2.0;
	float fine = texture(grain, p * 0.5 + seed - vec2(t * 0.25, t * 0.3)).r;
	float corner = form == 5 || form == 3 ? 4.0 : form == 2 ? 5.0 : 0.0;
	float out_ = ease_out(min(t * 2.2, 1.0));
	float deep = -1.0;
	float height = 0.0;
	for (int i = 0; i < 13; i++) {
		float own = float(i);
		float luck = hash(vec2(own, floor(seed * 40.0)));
		float turn = own * 2.399 + seed * 6.0;
		float far = i == 0 ? 0.0 : mix(0.2, 0.62, luck);
		vec2 at = vec2(cos(turn) + 0.45, sin(turn) + 0.2) * far * out_ + vec2(0.1, 0.12) * t;
		// Không văng xuống dưới mặt đất.
		at.y = max(at.y, -0.16);
		float size = mix(0.3, 0.13, far / 0.62) * mix(0.85, 1.2, fract(luck * 7.3)) * smoothstep(0.0, 0.12, t);
		// Cục xa tâm teo trước.
		size *= smoothstep(0.95, 0.2 + 0.3 * luck, t);
		vec2 q = p - at;
		if (form == 0 || form == 4 || form == 6 || form == 7) {
			// Kéo ngọn ra phía ngoài: cục tròn thành giọt lửa, giọt nước.
			vec2 away = vec2(cos(turn), sin(turn));
			q = vec2(dot(q, away), dot(q, vec2(-away.y, away.x)));
			q = q.x > 0.0 ? vec2(q.x * 0.62, q.y * (1.0 + 1.1 * q.x / max(size, 0.03))) : q;
		}
		float a = atan(q.y, q.x) * corner / 6.28318 + luck * 4.0;
		float line = corner > 0.0 ? cos((fract(a) - 0.5) * 6.28318 / corner) : 1.0;
		float here = (size - length(q) * line) * 3.2;
		height = here > deep ? (p.y - at.y - (p.x - at.x) * 0.5) / max(size, 0.03) : height;
		deep = max(deep, here);
	}
	deep += (fine - 0.5) * (corner > 0.0 ? 0.0 : form == 0 ? 0.55 : 0.2);
	// Khoét rỗng từ tâm: thấy lại mục tiêu trước khi mảnh cuối tan.
	float hole = smoothstep(0.22, 0.8, t) * 0.75;
	deep = min(deep, (length(p - vec2(0.08, 0.02)) - hole + (fine - 0.5) * 0.25) * 3.0 + step(hole, 0.001));
	float body = cut(deep, 0.0) * color.a;
	// Sáng trắng lúc đầu rồi nguội thành màu nguyên tố, mặt trên sáng hơn mặt dưới.
	float tone = deep * 0.8 + height * 0.16 + mix(0.36, 0.0, smoothstep(0.02, 0.35, t));
	ALBEDO = matte(tone, deep) * body;
	ALPHA = body;
}
