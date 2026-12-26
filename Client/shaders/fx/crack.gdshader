shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, blend_premul_alpha, shadows_disabled;
#include "fx_common.gdshaderinc"
// Vết nứt còn lại trên đất, nguội dần.
void fragment() {
	vec2 p = UV * 2.0 - 1.0;
	float r = length(p);
	float a = atan(p.y, p.x);
	float body = 0.0;
	float hot = 0.0;
	float sector = (a + 3.14159) / 6.28318 * 9.0;
	float id = floor(sector);
	float bend = (fbm(vec2(r * 6.0, id * 3.7 + seed * 20.0)) - 0.5) * 0.5;
	float across = abs(fract(sector) - 0.5 + bend * r) * r * 0.7;
	float length_here = mix(0.5, 0.98, hash(vec2(id, floor(seed * 50.0)))) * ease_out(min(t * 5.0, 1.0));
	float width = 0.055 * (1.0 - r / max(length_here, 0.01));
	float fade = smoothstep(1.0, 0.45, t);
	body = (smoothstep(width, width * 0.35, across) * step(r, length_here) + 0.35 * smoothstep(0.75, 0.0, r)) * fade;
	hot = smoothstep(width * 0.6, 0.0, across) * step(r, length_here) * smoothstep(0.7, 0.0, t);
	body = clamp(body, 0.0, 1.0) * color.a;
	hot = clamp(hot, 0.0, 1.0);
	// Màu đã nhân độ đục: phần nóng cộng thêm ánh sáng, phần còn lại che nền như thường.
	ALBEDO = mix(color.rgb, core.rgb, hot) * body;
	ALPHA = body * (1.0 - hot * 0.3);
}
