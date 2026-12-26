shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, blend_premul_alpha, shadows_disabled;
#include "fx_common.gdshaderinc"
#include "fx_book.gdshaderinc"
// Cụm tinh thể băng trồi lên, vệt sáng quét qua, rồi vỡ vụn.
void fragment() {
	vec4 ice = book_at(UV, vec2(3.0), min(t * 7.0, 1.0) * 8.0);
	float light = smoothstep(0.3, 0.95, ice.g);
	float body = ice.r * crumble(UV, smoothstep(0.68, 1.0, t)) * color.a;
	vec3 paint = mix(color.rgb * vec3(0.55, 0.72, 0.95), color.rgb * 1.15, smoothstep(0.0, 0.55, light));
	paint = mix(paint, core.rgb, smoothstep(0.5, 1.0, light) * 0.85);
	float sweep = smoothstep(0.1, 0.0, abs(UV.x * 0.8 + UV.y - 1.75 + t * 2.6));
	paint = mix(paint, vec3(1.0), clamp(ice.b * 0.75 + sweep * 0.7, 0.0, 1.0));
	ALBEDO = paint * body;
	// Thân băng hơi trong.
	ALPHA = body * mix(0.82, 1.0, light);
}
