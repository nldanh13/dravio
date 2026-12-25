shader_type spatial;
// Vệt bóng tròn mờ dần ra mép, nằm sát đất dưới chân rồng và người.
render_mode unshaded, blend_mix, shadows_disabled, depth_draw_never, cull_disabled;

uniform vec4 tint : source_color = vec4(0.11, 0.17, 0.12, 0.42);

void fragment() {
	ALBEDO = tint.rgb;
	ALPHA = tint.a * (1.0 - smoothstep(0.45, 1.0, length(UV * 2.0 - 1.0)));
}
