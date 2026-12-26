shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, blend_premul_alpha, shadows_disabled;
#include "fx_common.gdshaderinc"
#include "fx_book.gdshaderinc"
// Cú nổ tại chỗ mục tiêu: lõi trắng phồng ra, ngả sang màu nguyên tố rồi nguội thành khói tan từng mảng.
void fragment() {
	// Phồng thật nhanh, tan chậm.
	vec4 puff = book_at(UV, vec2(6.0), pow(t, 0.8) * 35.0);
	float body = puff.r * color.a * mix(1.0, 0.72, smoothstep(0.35, 0.8, t)) * mix(1.0, thick, smoothstep(0.0, 0.22, t));
	// Quầng sáng quanh cú nổ, chỉ cộng thêm chứ không che.
	float halo = smoothstep(1.0, 0.0, length((UV - vec2(0.5, 0.62)) * 2.0));
	halo = halo * halo * smoothstep(0.0, 0.06, t) * smoothstep(0.5, 0.1, t) * 0.75 * heat;
	ALBEDO = burn(puff.g, puff.b) * body + color.rgb * halo * (1.0 - body);
	ALPHA = body;
}
