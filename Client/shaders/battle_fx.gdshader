shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, blend_mix, shadows_disabled;
// Mọi hình hiệu ứng phẳng của trận vẽ bằng công thức trên một tấm vuông, không cần ảnh.
// t chạy 0 → 1 trong đời hiệu ứng. rough là độ gai của viền: nước mượt, sét và băng gãy khúc.

uniform int shape = 0;
uniform vec4 color : source_color = vec4(1.0);
uniform vec4 core : source_color = vec4(1.0);
uniform float t = 0.0;
uniform float rough = 0.0;
uniform float seed = 0.0;

float zigzag(float x) {
	return abs(fract(x) - 0.5) * 4.0 - 1.0;
}

float edge(float angle) {
	float spikes = zigzag(angle * 1.7507 + seed) * 0.6 + zigzag(angle * 3.0239 - seed * 2.0) * 0.4;
	return mix(sin(angle * 5.0 + seed * 6.0) * 0.35, spikes, clamp(rough, 0.0, 1.0));
}

void fragment() {
	vec2 p = UV * 2.0 - 1.0;
	float r = length(p);
	float a = atan(p.y, p.x);
	float out_t = 1.0 - (1.0 - t) * (1.0 - t);
	float fade = 1.0 - t * t;
	float body = 0.0;
	float hot = 0.0;
	if (shape == 0) {
		// Vòng lan trên đất.
		float front = mix(0.12, 0.86, out_t) + edge(a) * 0.07;
		float width = mix(0.17, 0.06, t);
		body = smoothstep(width, 0.0, abs(r - front)) + 0.22 * smoothstep(0.3, 1.0, r / front) * step(r, front);
		hot = smoothstep(width * 0.45, 0.0, abs(r - front));
		body *= fade;
	} else if (shape == 1) {
		// Luồng quạt phóng ra từ giữa cạnh dưới.
		vec2 q = vec2(p.x, 1.0 - UV.y);
		float reach = length(vec2(q.x * 0.5, q.y));
		float side = abs(atan(q.x * 0.5, max(q.y, 0.001)));
		float front = out_t * 1.05;
		float streak = 0.5 + 0.5 * sin(side * 34.0 + seed * 9.0 - t * 8.0 + reach * 6.0);
		body = smoothstep(0.52, 0.34, side + edge(reach * 7.0 - t * 6.0) * 0.05) * smoothstep(front, front - 0.22, reach) * smoothstep(0.02, 0.12, reach);
		body *= mix(0.45, 1.0, streak) * smoothstep(1.0, 0.8, reach) * fade;
		hot = smoothstep(0.26, 0.0, side) * streak * 0.8;
	} else if (shape == 2) {
		// Ba vệt móng quét chéo.
		vec2 q = vec2(p.x + p.y, p.y - p.x) * 0.7071;
		for (int i = -1; i <= 1; i++) {
			float bend = q.x * q.x * 0.22;
			float across = abs(q.y + bend - 0.12 - float(i) * 0.36);
			float along = clamp((q.x + 0.95) / 1.9, 0.0, 1.0);
			float tip = sin(along * PI);
			float drawn = smoothstep(out_t * 1.7, out_t * 1.7 - 0.25, along) * smoothstep(t * 1.5 - 0.7, t * 1.5 - 0.35, along);
			body = max(body, smoothstep(0.15 * tip, 0.05 * tip, across) * drawn);
			hot = max(hot, smoothstep(0.08 * tip, 0.01, across) * drawn);
		}
		body *= step(abs(q.x), 0.95);
	} else if (shape == 3) {
		// Dải sáng nối hai đơn vị, dọc theo UV.x.
		float wave = p.y + sin(UV.x * 9.0 - t * 14.0 + seed * 6.0) * 0.18 + edge(UV.x * 6.0 + floor(t * 8.0)) * 0.3 * rough;
		float ends = smoothstep(0.0, 0.08, UV.x) * smoothstep(1.0, 0.92, UV.x);
		body = smoothstep(0.55, 0.1, abs(wave)) * ends * fade * smoothstep(out_t * 2.2, out_t * 2.2 - 0.3, UV.x);
		hot = smoothstep(0.22, 0.0, abs(wave));
	} else if (shape == 4) {
		// Lóe hình sao tại chỗ trúng.
		float ray = pow(abs(cos(a * 3.0 + seed * 6.0)), 6.0);
		float size = mix(0.35, 0.95, out_t) * mix(0.42, 1.0, ray);
		body = smoothstep(size, size * 0.45, r) * (1.0 - t);
		hot = smoothstep(size * 0.6, 0.0, r);
	} else if (shape == 5) {
		// Vùng cảnh báo: viền đậm, lấp đầy dần tới lúc ra chiêu.
		float rim = smoothstep(0.07, 0.03, abs(r - 0.9));
		float ticks = step(0.35, fract(a * 2.5465));
		body = max(rim * mix(0.75, 1.0, ticks), 0.5 * step(r, 0.88 * t)) * smoothstep(0.0, 0.05, t);
		hot = smoothstep(0.05, 0.0, abs(r - 0.88 * t)) * step(r, 0.9);
	} else if (shape == 6) {
		// Khiên cầu với gân lục giác.
		vec2 g = p * 4.0;
		vec2 s = vec2(1.0, 1.7320508);
		vec2 h1 = mod(g, s) - s * 0.5;
		vec2 h2 = mod(g - s * 0.5, s) - s * 0.5;
		vec2 h = dot(h1, h1) < dot(h2, h2) ? h1 : h2;
		float cell = max(abs(h.x), dot(abs(h), normalize(s)));
		float ball = smoothstep(0.96, 0.92, r);
		float shown = smoothstep(0.0, 0.18, t) * smoothstep(1.0, 0.6, t);
		float rim = pow(r, 5.0);
		body = ball * (0.1 + 0.7 * rim + 0.3 * smoothstep(0.42, 0.5, cell)) * shown;
		hot = rim * ball;
	} else {
		// Quầng tròn mềm: tụ lực, đạn bay.
		body = smoothstep(1.0, 0.25, r) * smoothstep(0.0, 0.15, t) * smoothstep(1.0, 0.85, t);
		hot = smoothstep(0.55, 0.1, r);
	}
	ALBEDO = mix(color.rgb, core.rgb, clamp(hot, 0.0, 1.0));
	ALPHA = clamp(body, 0.0, 1.0) * color.a;
}
