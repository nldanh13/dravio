shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, blend_premul_alpha, shadows_disabled;
#include "fx_common.gdshaderinc"
#include "fx_matte.gdshaderinc"
// Ở miệng ngay trước lúc phun (UV.x = 0 là miệng): vòng nén co lại, rồi bật ra thành vành và mấy tia ngắn.
void fragment() {
	vec2 p = vec2(UV.x * 2.0, 1.0 - UV.y * 2.0);
	float squeeze = clamp(t / 0.4, 0.0, 1.0);
	float pop = clamp((t - 0.4) / 0.6, 0.0, 1.0);
	// Vành nhìn nghiêng nên dẹt theo hướng phun.
	float size = mix(mix(0.62, 0.16, squeeze * squeeze), 0.85, ease_out(pop));
	vec2 q = (p - vec2(0.12 + 0.5 * ease_out(pop), 0.0)) / vec2(0.36, 1.0);
	float width = mix(mix(0.05, 0.13, squeeze), 0.0, pop);
	float deep = (width - abs(length(q) - size)) * 4.0;
	float a = atan(p.y, p.x + 0.05);
	float ray = (0.5 - abs(fract(a * 2.2 + seed) - 0.5) - 0.32) * 2.0 * step(abs(a), 1.2);
	float r = length(p);
	float far = 0.25 + 1.1 * ease_out(pop);
	ray = min(ray, min(far - r, r - far * mix(0.35, 1.0, pop)) * 3.0);
	deep = t > 0.4 ? max(deep, ray) : deep;
	float body = cut(deep, 0.0) * color.a;
	ALBEDO = mix(mix(color.rgb, core.rgb, 0.5), core.rgb, cut(deep, 0.12)) * body;
	ALPHA = body;
}
