shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, blend_premul_alpha, shadows_disabled;
#include "fx_common.gdshaderinc"
// Hố tối co lại, viền sáng cuộn xoáy.
void fragment() {
	vec2 p = UV * 2.0 - 1.0;
	float r = length(p);
	float a = atan(p.y, p.x);
	float body = 0.0;
	float hot = 0.0;
	float size = 0.85 * live(0.25, 0.45);
	float swirl = fbm(vec2(cos(a + r * 4.0 + t * 6.0), sin(a + r * 4.0 + t * 6.0)) * (1.2 + r) + seed * 9.0);
	float rim = smoothstep(0.24, 0.0, abs(r - size * 0.72 - (swirl - 0.5) * 0.25));
	float hole = smoothstep(size * 0.8, size * 0.6, r);
	body = max(hole * 0.6, rim) * smoothstep(1.0, 0.85, t);
	hot = rim * (1.0 - hole * 0.4) * smoothstep(0.35, 0.8, swirl);
	body = clamp(body, 0.0, 1.0) * color.a;
	hot = clamp(hot, 0.0, 1.0);
	// Màu đã nhân độ đục: phần nóng cộng thêm ánh sáng, phần còn lại che nền như thường.
	ALBEDO = mix(color.rgb, core.rgb, hot) * body;
	ALPHA = body * (1.0 - hot * 0.3);
}
