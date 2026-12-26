// Phần dùng chung của mọi hình hiệu ứng. Mỗi tệp .gdshader trong thư mục này là một hình; tên tệp là tên hình trong data/battle_fx.json.
// t chạy 0 → 1 trong đời hiệu ứng. rough là độ gai: nước mượt, sét và băng gãy khúc. seed khác nhau mỗi lần dùng.
uniform vec4 color : source_color = vec4(1.0);
uniform vec4 core : source_color = vec4(1.0);
uniform float t = 0.0;
uniform float rough = 0.0;
uniform float seed = 0.0;

float hash(vec2 p) {
	p = fract(p * vec2(123.34, 456.21));
	p += dot(p, p + 45.32);
	return fract(p.x * p.y);
}

float noise(vec2 p) {
	vec2 i = floor(p);
	vec2 f = fract(p);
	f = f * f * (3.0 - 2.0 * f);
	return mix(mix(hash(i), hash(i + vec2(1.0, 0.0)), f.x), mix(hash(i + vec2(0.0, 1.0)), hash(i + vec2(1.0, 1.0)), f.x), f.y);
}

float fbm(vec2 p) {
	return noise(p) * 0.65 + noise(p * 2.3 + 7.1) * 0.35;
}

float zigzag(float x) {
	return abs(fract(x) - 0.5) * 4.0 - 1.0;
}

// Độ lệch của viền tròn theo góc.
float edge(float angle) {
	float spikes = zigzag(angle * 1.7507 + seed) * 0.6 + zigzag(angle * 3.0239 - seed * 2.0) * 0.4;
	return mix(sin(angle * 5.0 + seed * 6.0) * 0.35, spikes, clamp(rough, 0.0, 1.0));
}

float ease_out(float x) {
	return 1.0 - (1.0 - x) * (1.0 - x) * (1.0 - x);
}

// Vọt quá đích rồi co lại, cho những thứ mọc lên.
float ease_back(float x) {
	float y = x - 1.0;
	return 1.0 + 2.7 * y * y * y + 1.7 * y * y;
}

// Hiện nhanh, giữ, rồi tan.
float live(float rise, float fall) {
	return smoothstep(0.0, rise, t) * smoothstep(1.0, fall, t);
}

// Vỡ vụn theo ô lưới lệch, từ ngọn xuống.
float crumble(vec2 uv, float gone) {
	vec2 at = uv * 9.0;
	vec2 id = floor(at);
	float near = 9.0;
	float pick = 0.0;
	for (int i = 0; i < 9; i++) {
		vec2 cell = id + vec2(float(i % 3), float(i / 3)) - 1.0;
		float d = distance(at, cell + vec2(hash(cell + 3.0), hash(cell + 8.0)));
		pick = d < near ? hash(cell + 1.0) : pick;
		near = min(near, d);
	}
	return step(gone, pick * 0.6 + uv.y * 0.4);
}
