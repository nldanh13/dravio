shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, blend_premul_alpha, shadows_disabled;
#include "fx_common.gdshaderinc"
#include "fx_matte.gdshaderinc"
// Sóng xung kích sát đất lúc nổ: vành mảnh vọt ra, các tia thuôn ngắn dài bắn theo rồi rút gốc ra ngoài.
void fragment() {
	vec2 p = UV * 2.0 - 1.0;
	float r = length(p);
	float front = 0.95 * ease_out(min(t * 1.8, 1.0));
	float deep = (0.04 * smoothstep(0.5, 0.0, t) - abs(r - front)) * 9.0;
	float at = (atan(p.y, p.x) / 6.28318 + 0.5) * 11.0;
	float luck = hash(vec2(floor(at), floor(seed * 40.0)));
	float head = front * mix(0.6, 0.98, luck);
	float back = mix(head * 0.55, head, smoothstep(0.1, 0.7, t));
	float part = clamp((r - back) / max(head - back, 0.01), 0.0, 1.0);
	float ray = (0.075 * part * (1.0 - part) * 3.0 - abs(fract(at) - 0.5) * r * 0.57) * 9.0;
	deep = max(deep, part > 0.0 && part < 1.0 ? ray : -1.0);
	float body = cut(deep, 0.0) * color.a;
	ALBEDO = mix(color.rgb, core.rgb, mix(0.9, 0.35, smoothstep(0.0, 0.5, t))) * body;
	ALPHA = body;
}
