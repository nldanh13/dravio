shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, blend_premul_alpha, shadows_disabled;
#include "fx_common.gdshaderinc"
#include "fx_matte.gdshaderinc"
// Khiên cầu: vỏ mỏng trong, vành dày cạnh gọn, ô lục giác hiện theo làn sáng quét từ dưới lên, vệt bóng ở góc trên.
void fragment() {
	vec2 p = UV * 2.0 - 1.0;
	float r = length(p);
	float h = 1.0 - UV.y;
	vec2 g = p * 4.0;
	vec2 s = vec2(1.0, 1.7320508);
	vec2 h1 = mod(g, s) - s * 0.5;
	vec2 h2 = mod(g - s * 0.5, s) - s * 0.5;
	vec2 c = dot(h1, h1) < dot(h2, h2) ? h1 : h2;
	float cell = max(abs(c.x), dot(abs(c), normalize(s)));
	float rise = t * 2.4;
	float swell = 0.95 * ease_back(min(t * 5.0, 1.0));
	float ball = cut(swell - r, 0.0) * cut(rise - h, 0.0);
	float near_wave = smoothstep(0.35, 0.0, abs(h - rise + 0.15));
	float lines = cut(cell - mix(0.47, 0.4, near_wave), 0.0) * max(near_wave, 0.35 * smoothstep(0.4, 0.9, r));
	float rim = cut(r - swell + 0.085, 0.0);
	float shine_mark = cut(0.07 - abs(length(p - vec2(0.06, 0.06)) - 0.74), 0.0) * cut(-p.x - p.y - 0.75, 0.0);
	float edge_dark = cut(r - swell + 0.02, 0.0);
	float body = ball * max(max(0.16, lines * 0.85), max(rim * 0.9, shine_mark * 0.9)) * smoothstep(1.0, 0.75, t) * color.a;
	vec3 paint = mix(color.rgb, core.rgb, max(max(lines, shine_mark), rim * 0.55));
	ALBEDO = mix(paint, color.rgb * 0.7, edge_dark) * body;
	ALPHA = body;
}
