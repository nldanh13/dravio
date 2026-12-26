shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, blend_premul_alpha, shadows_disabled;
#include "fx_common.gdshaderinc"
#include "fx_book.gdshaderinc"
// Cú nổ có đà theo hướng đòn đánh (bên phải tấm): phồng hết trong chớp mắt, rách ra rồi tan.
void fragment() {
	vec4 puff = book_at(UV, vec2(5.0), pow(t, 1.35) * 21.0 + 1.0);
	float body = smoothstep(0.03, 0.55, puff.r) * mix(1.0, thick, smoothstep(0.1, 0.4, t)) * color.a;
	// Quầng sáng quanh tâm nổ, chỉ cộng thêm chứ không che.
	float halo = max(0.0, 1.0 - length((UV - vec2(0.42, 0.6)) * 2.4));
	halo = halo * halo * smoothstep(0.35, 0.0, t) * mix(0.3, 0.8, heat);
	ALBEDO = burn(puff.g, puff.b) * body + color.rgb * halo * (1.0 - body);
	ALPHA = body;
}
