shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, blend_premul_alpha, shadows_disabled;
#include "fx_common.gdshaderinc"
// Đất rạn dưới chân: khe tối gãy khúc theo ô, ánh nguyên tố lóe lên trong khe rồi nguội.
void fragment() {
	vec2 p = UV * 2.0 - 1.0;
	float r = length(p);
	vec2 at = p * 5.0 + seed * 30.0;
	vec2 id = floor(at);
	float first = 9.0;
	float second = 9.0;
	for (int i = 0; i < 9; i++) {
		vec2 cell = id + vec2(float(i % 3), float(i / 3)) - 1.0;
		float d = distance(at, cell + vec2(hash(cell + 3.0), hash(cell + 8.0)));
		second = d < first ? first : min(second, d);
		first = min(first, d);
	}
	// Khe rộng ở giữa, mảnh dần ra rìa; rìa ngoài lởm chởm.
	float spread = ease_out(min(t * 6.0, 1.0)) * (0.7 + 0.3 * fbm(p * 4.0 + seed * 9.0));
	float width = 0.2 * smoothstep(spread, spread * 0.1, r);
	float gap = smoothstep(width, width * 0.4, second - first) * step(0.004, width);
	float sunk = 0.3 * smoothstep(spread * 0.9, 0.0, r);
	float body = max(gap * 0.8, sunk) * smoothstep(1.0, 0.55, t) * color.a;
	float hot = gap * smoothstep(0.35, 0.0, t);
	ALBEDO = mix(color.rgb * 0.28, core.rgb, hot) * body;
	ALPHA = body * (1.0 - hot * 0.3);
}
