shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, blend_premul_alpha, shadows_disabled;
#include "fx_common.gdshaderinc"
// Quầng tròn mềm: tụ lực, đạn bay.
void fragment() {
	vec2 p = UV * 2.0 - 1.0;
	float r = length(p);
	float body = 0.0;
	float hot = 0.0;
	body = smoothstep(1.0, 0.15, r) * live(0.15, 0.8) * 0.9;
	hot = smoothstep(0.6, 0.05, r);
	body = clamp(body, 0.0, 1.0) * color.a;
	hot = clamp(hot, 0.0, 1.0);
	// Màu đã nhân độ đục: phần nóng cộng thêm ánh sáng, phần còn lại che nền như thường.
	ALBEDO = mix(color.rgb, core.rgb, hot) * body;
	ALPHA = body * (1.0 - hot * 0.6);
}
