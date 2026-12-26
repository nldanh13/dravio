shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, blend_premul_alpha, shadows_disabled;
#include "fx_common.gdshaderinc"
#include "fx_book.gdshaderinc"
// Mỏm đá trồi lên, đá vụn văng ra rồi rơi, bụi tỏa ở chân.
void fragment() {
	vec2 p = UV * 2.0 - 1.0;
	float h = 1.0 - UV.y;
	float dust = smoothstep(0.9, 0.0, length(vec2(p.x / mix(0.4, 0.95, ease_out(t)), h / 0.42)) + (fbm(p * 3.0 + seed * 9.0) - 0.5) * 0.7) * smoothstep(0.9, 0.2, t);
	float body = dust * 0.55;
	float hot = 0.75;
	vec4 crag = book_at(UV, vec2(3.0), min(t * 6.0, 1.0) * 8.0);
	float stone = crag.r * crumble(UV, smoothstep(0.6, 0.95, t));
	body = max(body, stone);
	hot = mix(hot, clamp((crag.g - 0.3) * 1.25 + crag.b * 0.3, 0.0, 1.0), stone);
	for (int i = 0; i < 7; i++) {
		float own = float(i);
		float luck = hash(vec2(own, floor(seed * 40.0)));
		float way = (own - 3.0) * 0.26 + (luck - 0.5) * 0.2;
		vec2 at = vec2(way * (0.35 + t), 0.06 + (2.1 + luck * 1.1) * t - 3.3 * t * t);
		// Bề ngang tấm bằng 0,85 bề cao: đổi về cùng đơn vị cho đá khỏi méo.
		vec2 q = vec2(p.x * 0.425, h) - at * vec2(0.425, 1.0);
		float size = 0.032 + 0.05 * fract(luck * 7.0);
		float a = (atan(q.y, q.x) + t * 8.0 * (luck - 0.5)) / 6.28318 * 5.0 + luck * 5.0;
		float line = size * (0.85 + 0.35 * hash(vec2(floor(a), own))) - size * 0.2 * abs(fract(a) - 0.5);
		float rock = smoothstep(line, line - 0.015, length(q)) * step(0.0, at.y);
		body = max(body, rock);
		hot = mix(hot, clamp(0.3 + q.y / size * 0.4, 0.0, 0.85), rock);
	}
	body = clamp(body, 0.0, 1.0) * smoothstep(1.0, 0.85, t) * smoothstep(1.0, 0.85, abs(p.x)) * smoothstep(0.0, 0.04, h) * color.a;
	ALBEDO = mix(color.rgb * mix(0.62, 1.0, smoothstep(0.0, 0.3, hot)), core.rgb, hot) * body;
	ALPHA = body;
}
