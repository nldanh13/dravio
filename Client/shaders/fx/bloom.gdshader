shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, blend_premul_alpha, shadows_disabled;
#include "fx_common.gdshaderinc"
#include "fx_book.gdshaderinc"
// Vòng khói bụi lăn sát đất từ chỗ trúng ra ngoài.
void fragment() {
	vec4 puff = book_at(UV, vec2(5.0), pow(t, 0.75) * 24.0);
	// Vệt xung kích mảnh chạy trước khói.
	float r = length(UV * 2.0 - 1.0);
	float front = 0.98 * ease_out(min(t * 2.6, 1.0));
	float wave = smoothstep(0.05, 0.0, abs(r - front)) * smoothstep(0.3, 0.05, t);
	float body = puff.r * color.a * mix(0.95, 0.5, t) * mix(1.0, thick, smoothstep(0.0, 0.25, t));
	ALBEDO = burn(puff.g * 0.8, puff.b) * body + core.rgb * wave * (1.0 - body);
	ALPHA = max(body, wave * 0.45);
}
