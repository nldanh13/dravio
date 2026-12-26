shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, blend_premul_alpha, shadows_disabled;
#include "fx_common.gdshaderinc"
#include "fx_matte.gdshaderinc"
// Chớp va chạm: ngôi sao gai dài ngắn không đều bung ra, rỗng dần từ giữa rồi tắt.
void fragment() {
	vec2 p = UV * 2.0 - 1.0;
	float r = length(p);
	float a = atan(p.y, p.x) / 6.28318 + 0.5;
	float grow = ease_out(min(t * 2.2, 1.0));
	float at = a * 9.0;
	float id = floor(at);
	float long = mix(0.5, 0.98, hash(vec2(id, floor(seed * 40.0)))) * grow;
	float tip = 1.0 - abs(fract(at) - 0.5) * 2.0;
	// Mép sao nối các gai với phần giữa.
	float line = mix(0.26 * grow, long, tip * tip * tip);
	float deep = (line - r) * 2.6;
	deep = min(deep, (r - smoothstep(0.3, 1.0, t) * 1.05) * 3.0 + step(t, 0.3));
	float body = cut(deep, 0.0) * color.a;
	ALBEDO = mix(matte(deep * 1.2 + 0.35, deep), vec3(1.0), cut(deep, 0.42) * 0.8) * body;
	ALPHA = body;
}
