shader_type spatial;
render_mode unshaded, cull_disabled, shadows_disabled, depth_draw_never, blend_premul_alpha;
// Ngọn lửa ôm quanh chót đuôi: tấm phẳng quay về máy quay, viền mềm, lõi sáng ở chân và nguội dần lên ngọn.
// Màu nhân sẵn độ đục, nên phần nóng cộng sáng còn phần khói đỏ thì che nền.
uniform float speed = 1.0;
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
	return noise(p) * 0.55 + noise(p * 2.1 + 3.7) * 0.3 + noise(p * 4.3 + 9.2) * 0.15;
}

void vertex() {
	vec3 origin = MODEL_MATRIX[3].xyz;
	float size = length(MODEL_MATRIX[1].xyz);
	vec3 up = normalize(mix(vec3(0.0, 1.0, 0.0), INV_VIEW_MATRIX[1].xyz, 0.5));
	VERTEX = origin + (INV_VIEW_MATRIX[0].xyz * VERTEX.x + up * VERTEX.y + INV_VIEW_MATRIX[2].xyz * 0.12) * size;
	MODELVIEW_MATRIX = VIEW_MATRIX;
	NORMAL = INV_VIEW_MATRIX[2].xyz;
}

void fragment() {
	float clock = TIME * speed + seed * 3.0;
	float x = UV.x * 2.0 - 1.0;
	float h = 1.0 - UV.y;
	// Gió nhẹ làm cả ngọn lắc, càng lên cao càng nhiều.
	x += (noise(vec2(clock * 0.9, seed)) - 0.5) * 0.7 * h * h;
	// Nhiễu bị kéo dài theo chiều đứng và bị chính nó bẻ cong, để ra lưỡi lửa thay vì đám mây.
	vec2 flow = vec2(x * 2.6 + seed, h * 1.7 - clock * 1.55);
	float bend = fbm(flow + vec2(0.0, clock * 0.3)) - 0.5;
	float tongues = fbm(vec2(x * 3.4 + bend * 1.5 + seed, h * 2.0 - clock * 2.3));
	tongues = smoothstep(0.24, 0.74, tongues);
	// Chân tròn ôm lấy đuôi, phình ở một phần ba rồi vuốt nhọn.
	float width = 0.64 * sqrt(smoothstep(0.02, 0.24, h)) * pow(max(1.0 - h, 0.0), 1.0) + 0.05 * smoothstep(0.02, 0.1, h);
	float shape = 1.0 - abs(x + bend * (0.25 + 0.9 * h)) / max(width, 0.001);
	// Lên cao thì lửa rách ra từng lưỡi, bên trong cũng có vệt nguội chen vệt nóng.
	float heat = shape * 1.15 - (1.0 - tongues) * (0.34 + h * 1.2);
	heat *= smoothstep(1.0, 0.8, h) * smoothstep(1.0, 0.8, abs(x));
	float body = smoothstep(0.0, 0.3, heat);
	float core = clamp(heat * 1.1 - h * 0.75 + (tongues - 0.5) * 0.3, 0.0, 1.0);
	vec3 paint = mix(vec3(0.55, 0.03, 0.0), vec3(0.95, 0.2, 0.01), smoothstep(0.03, 0.3, heat));
	paint = mix(paint, vec3(1.0, 0.45, 0.04), smoothstep(0.12, 0.42, core));
	paint = mix(paint, vec3(1.0, 0.82, 0.36), smoothstep(0.42, 0.85, core));
	// Tàn lửa li ti bay lên quanh ngọn.
	float ember = 0.0;
	for (int i = 0; i < 4; i++) {
		float key = float(i) * 7.3 + seed;
		float life = fract(clock * (0.32 + 0.06 * float(i)) + key);
		float turn = floor(clock * (0.32 + 0.06 * float(i)) + key);
		vec2 at = vec2((hash(vec2(key, turn)) - 0.5) * 0.7 + sin(life * 6.0 + key) * 0.1, 0.3 + life * 0.65);
		vec2 gap = (vec2(UV.x * 2.0 - 1.0, h) - at) * vec2(0.8, 1.0);
		ember += smoothstep(0.022, 0.004, length(gap)) * (1.0 - life) * smoothstep(0.0, 0.15, life);
	}
	// Quầng ấm quanh lửa.
	float halo = pow(max(1.0 - length(vec2(x * 0.95, (h - 0.3) * 1.5)), 0.0), 2.2) * 0.2;
	ALBEDO = paint * body * mix(0.45, 1.0, smoothstep(0.03, 0.34, h)) + vec3(1.0, 0.42, 0.1) * halo + vec3(1.0, 0.6, 0.2) * ember;
	// Chân lửa trong hơn để thấy chót đuôi nằm bên trong.
	float root = mix(0.25, 1.0, smoothstep(0.08, 0.36, h));
	ALPHA = clamp(body * mix(0.8, 0.95, core) * root, 0.0, 1.0);
}
