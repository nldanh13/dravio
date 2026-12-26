shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, blend_premul_alpha, shadows_disabled;
#include "fx_common.gdshaderinc"
// Sóng xung kích sát đất: một vành sáng mảnh vọt ra và chút bụi mờ bám theo.
uniform sampler2D grain : filter_linear, repeat_enable;

void fragment() {
	vec2 p = UV * 2.0 - 1.0;
	float r = length(p);
	float front = 0.95 * ease_out(min(t * 1.6, 1.0));
	float cloud = texture(grain, p * 0.45 + seed).r;
	float wave = smoothstep(0.07, 0.0, abs(r - front)) * smoothstep(0.5, 0.0, t);
	float dust = smoothstep(front + 0.02, front - 0.08, r) * smoothstep(front - 0.55, front - 0.1, r) * smoothstep(0.35, 0.7, cloud) * smoothstep(1.0, 0.2, t) * 0.4;
	float body = max(dust, wave * 0.55) * color.a;
	ALBEDO = mix(color.rgb, core.rgb, wave) * body + core.rgb * wave * 0.4 * (1.0 - body);
	ALPHA = body;
}
