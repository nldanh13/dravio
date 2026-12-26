shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, blend_premul_alpha, shadows_disabled;
#include "fx_common.gdshaderinc"
// Chớp va chạm: lõi trắng, gai dài ngắn không đều bung ra rồi tắt ngay.
void fragment() {
	vec2 p = UV * 2.0 - 1.0;
	float r = length(p);
	float a = atan(p.y, p.x) / 6.28318 + 0.5;
	float grow = ease_out(min(t * 2.2, 1.0));
	float fall = smoothstep(1.0, 0.25, t);
	float spikes = 0.0;
	for (int i = 0; i < 2; i++) {
		float count = i == 0 ? 9.0 : 14.0;
		float at = a * count + seed * 7.0;
		float id = mod(floor(at), count);
		float long = mix(0.35, 1.0, hash(vec2(id, seed * 40.0 + float(i)))) * grow;
		// Gai thuôn: rộng ở gốc, nhọn ở đầu, và rút gốc ra xa lúc tắt.
		float wide = (1.0 - r / long) * 0.34 * fall;
		spikes = max(spikes, smoothstep(0.0, 0.1, wide - abs(fract(at) - 0.5)) * step(r, long) * smoothstep(t * 0.75 - 0.15, t * 0.75, r));
	}
	float heart = smoothstep(0.34, 0.12, r / max(grow, 0.01)) * smoothstep(0.45, 0.15, t);
	float halo = pow(max(1.0 - r, 0.0), 2.0) * fall * 0.7;
	float body = max(spikes, heart) * color.a;
	float hot = max(heart, smoothstep(0.75, 0.2, r));
	ALBEDO = mix(core.rgb, vec3(1.0), hot) * body + color.rgb * halo * (1.0 - body);
	ALPHA = body;
}
