shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, blend_premul_alpha, shadows_disabled;
#include "fx_common.gdshaderinc"
#include "fx_book.gdshaderinc"
// Hơi thở phun từ miệng (UV.x = 0), đập vào mục tiêu ở 72% bề ngang rồi cuộn quanh nó. Mọi nguyên tố dùng chung khối cuộn;
// nước, gió, ánh sáng (thick thấp) phủ thêm sợi sáng chạy xiết theo luồng.
uniform sampler2D grain : filter_linear, repeat_enable;
uniform float streak = 0.3;

void fragment() {
	float x = UV.x;
	float solid = smoothstep(0.55, 0.75, thick);
	vec4 puff = book_at(UV, vec2(4.0, 8.0), t * 31.0);
	// Thắt lại ở gốc cho luồng chui ra đúng khe miệng.
	float throat = mix(0.035, 0.6, smoothstep(0.0, 0.22, x));
	float clump = smoothstep(0.03, 0.55, puff.r) * smoothstep(throat, throat * 0.6, abs(UV.y - 0.52));
	float open = mix(0.07, 0.5, x);
	float across = (UV.y * 2.0 - 1.0) / open;
	// Vân nở cùng độ loe nên nhìn như bị đẩy ra. Hai lớp chạy lệch tốc độ cho luồng có chiều sâu.
	float run = sqrt(x) * mix(0.8, 0.4, streak) - t * mix(1.6, 2.6, streak) + seed;
	float broad = texture(grain, vec2(run * 0.8, across * mix(0.2, 0.34, streak) + seed)).r;
	float fine = texture(grain, vec2(run * 1.5 + broad * 0.15, across * mix(0.5, 0.95, streak) - seed)).r;
	float front = min(t * 4.4, 1.0) * 1.05;
	float tail = smoothstep(0.55, 1.0, t) * 1.2;
	float along = smoothstep(front, front - 0.25, x + (broad - 0.5) * 0.3) * smoothstep(tail - 0.25, tail + 0.05, x + (broad - 0.5) * 0.3 + 0.05);
	float side = 1.0 - abs(across) - (1.0 - broad) * mix(0.1, 0.6, x);
	float jet = smoothstep(0.0, 0.2, side) * along * smoothstep(0.95, 0.68, x + (1.0 - fine) * 0.12);
	float silk = smoothstep(0.44, 0.66, fine);
	float stream = jet * mix(0.34, 0.95, silk);
	// Vành loe lúc luồng vừa chạm: nhạt đi, nếu không trông như cái bát.
	clump *= 1.0 - 0.75 * smoothstep(0.68, 0.76, x) * smoothstep(0.4, 0.28, t);
	float body = mix(max(clump * 0.85, stream * silk * 0.7), clump, solid) * smoothstep(0.0, 0.02, x) * color.a;
	// Loãng bớt ngay chỗ thân mục tiêu, để vẫn thấy nó oằn trong lửa.
	float heart = length(vec2((x - 0.7) * 5.5, (UV.y - 0.52) * 3.4));
	body *= mix(0.5, 1.0, smoothstep(0.35, 1.0, heart));
	// Sợi sáng nhất ở giữa luồng và gần miệng.
	float glint = silk * smoothstep(1.1, 0.0, abs(across)) * mix(1.0, 0.55, x);
	vec3 paint = mix(burn(puff.g, puff.b), core.rgb, clamp(glint * jet, 0.0, 1.0) * 0.85 * (1.0 - solid));
	float halo = smoothstep(1.4, 0.2, abs(across)) * smoothstep(0.0, 0.15, x) * smoothstep(1.0, 0.4, x) * smoothstep(0.0, 0.15, t) * smoothstep(0.75, 0.4, t) * 0.3 * heat;
	ALBEDO = paint * body + color.rgb * halo * (1.0 - body);
	ALPHA = body;
}
