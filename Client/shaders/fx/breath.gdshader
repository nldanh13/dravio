shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, blend_premul_alpha, shadows_disabled;
#include "fx_common.gdshaderinc"
#include "fx_book.gdshaderinc"
// Hơi thở phun từ miệng (UV.x = 0) tới mục tiêu (UV.x = 1). Lửa, đất, băng, bóng tối (thick cao) là khói cuộn từng khối;
// nước, gió, ánh sáng (thick thấp) là luồng sợi chạy xiết, chỉ lẫn chút bọt ở cuối.
uniform sampler2D grain : filter_linear, repeat_enable;
uniform float streak = 0.3;

void fragment() {
	float x = UV.x;
	float solid = smoothstep(0.55, 0.75, thick);
	vec4 puff = book_at(UV, vec2(4.0, 8.0), pow(t, 0.68) * 31.0);
	float clump = puff.r * mix(0.97, 0.55, smoothstep(0.3, 1.0, x)) * mix(1.0, 0.6, smoothstep(0.55, 0.8, t));
	float open = mix(0.09, 0.72, pow(x, 0.85));
	float across = (UV.y * 2.0 - 1.0) / open;
	// Vân nở cùng độ loe nên nhìn như bị đẩy ra. Hai lớp chạy lệch tốc độ cho luồng có chiều sâu.
	float run = sqrt(x) * mix(0.8, 0.4, streak) - t * mix(1.6, 2.6, streak) + seed;
	float broad = texture(grain, vec2(run * 0.8, across * mix(0.2, 0.34, streak) + seed)).r;
	float fine = texture(grain, vec2(run * 1.5 + broad * 0.15, across * mix(0.5, 0.95, streak) - seed)).r;
	float front = ease_out(min(t * 4.5, 1.0)) * 1.2;
	float tail = smoothstep(0.55, 1.0, t) * 1.2;
	float along = smoothstep(front, front - 0.25, x + (broad - 0.5) * 0.3) * smoothstep(tail - 0.25, tail + 0.05, x + (broad - 0.5) * 0.3 + 0.05);
	float side = 1.0 - abs(across) - (1.0 - broad) * mix(0.1, 0.6, x);
	float jet = smoothstep(0.0, 0.2, side) * along * smoothstep(1.0, 0.7, x + (1.0 - fine) * 0.2);
	float silk = smoothstep(0.44, 0.66, fine);
	float stream = jet * mix(0.34, 0.95, silk);
	float froth = puff.r * smoothstep(0.35, 0.8, x) * 0.35 * smoothstep(0.7, 0.4, t);
	float body = mix(max(stream, froth), clump, solid) * smoothstep(0.0, 0.03, x) * color.a;
	// Sợi sáng nhất ở giữa luồng và gần miệng.
	float glint = silk * smoothstep(1.1, 0.0, abs(across)) * mix(1.0, 0.55, x);
	vec3 thread = mix(color.rgb * mix(0.8, 1.0, broad), core.rgb, clamp(glint * 0.9 + smoothstep(0.35, 0.0, abs(across)) * 0.35, 0.0, 1.0));
	vec3 paint = mix(thread, burn(puff.g * 0.86, puff.b), solid);
	float halo = smoothstep(1.4, 0.2, abs(across)) * smoothstep(0.0, 0.15, x) * smoothstep(1.0, 0.4, x) * smoothstep(0.0, 0.15, t) * smoothstep(0.75, 0.4, t) * 0.3 * heat;
	ALBEDO = paint * body + color.rgb * halo * (1.0 - body);
	ALPHA = body;
}
