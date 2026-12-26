shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, blend_premul_alpha, shadows_disabled;
#include "fx_common.gdshaderinc"
#include "fx_matte.gdshaderinc"
// Ba vệt móng quét chéo: thuôn hai đầu, lõi sáng, đứt dần từ chỗ quét trước.
void fragment() {
	vec2 p = UV * 2.0 - 1.0;
	vec2 q = vec2(p.x + p.y, p.y - p.x) * 0.7071;
	float deep = -1.0;
	for (int i = -1; i <= 1; i++) {
		float own = float(i);
		float along = (q.x + 0.95) / 1.9 - own * 0.05;
		float head = min(ease_out(min(t * 2.6, 1.0)) * 1.15 - own * 0.08, 1.0);
		float back = smoothstep(0.35, 0.95, t) * 1.05;
		// Bề rộng thuôn giữa đuôi và đầu đang chạy.
		float part = clamp((along - back) / max(head - back, 0.01), 0.0, 1.0);
		float wide = 0.15 * pow(sin(part * PI), 0.8) * (i == 0 ? 1.25 : 0.9) * step(back, along);
		deep = max(deep, (wide - abs(q.y + q.x * q.x * 0.22 - 0.12 - own * 0.38)) * 5.0);
	}
	float body = cut(deep, 0.0) * color.a;
	ALBEDO = matte(deep * 1.7 + 0.12, deep) * body;
	ALPHA = body;
}
