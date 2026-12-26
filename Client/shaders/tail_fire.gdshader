shader_type spatial;
render_mode unshaded, cull_disabled, shadows_disabled, depth_draw_opaque;
// Ngọn lửa ở chót đuôi: tấm phẳng luôn dựng đứng và quay về máy quay, ba dải màu tô phẳng như tranh vẽ.
uniform vec4 outer : source_color = vec4(0.96, 0.33, 0.1, 1.0);
uniform vec4 middle : source_color = vec4(1.0, 0.62, 0.12, 1.0);
uniform vec4 inner : source_color = vec4(1.0, 0.93, 0.5, 1.0);
// 0 khi người chơi giảm chuyển động.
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

void vertex() {
	vec3 origin = MODEL_MATRIX[3].xyz;
	float size = length(MODEL_MATRIX[1].xyz);
	vec3 side = INV_VIEW_MATRIX[0].xyz;
	vec3 toward = INV_VIEW_MATRIX[2].xyz;
	// Nhìn từ trên xuống lửa vẫn cao: trục đứng ngả nửa đường theo máy quay.
	vec3 up = normalize(mix(vec3(0.0, 1.0, 0.0), INV_VIEW_MATRIX[1].xyz, 0.5));
	vec3 place = origin + (side * VERTEX.x + up * VERTEX.y + toward * 0.06) * size;
	MODELVIEW_MATRIX = VIEW_MATRIX;
	VERTEX = place;
	NORMAL = toward;
}

// Hình giọt nước có ngọn uốn; lớn hơn 0 là trong lửa.
float flame(vec2 p, float h, float clock, float slim) {
	if (h >= 1.0) {
		return -1.0;
	}
	float sway = (noise(vec2(h * 1.8 - clock * 1.7, seed)) - 0.5) * 0.7 * h;
	float lick = noise(vec2(p.x * 3.4 + seed, h * 3.2 - clock * 3.1)) - 0.5;
	lick += (noise(vec2(p.x * 1.4 + seed * 2.0, h * 5.0 - clock * 3.6)) - 0.5) * 0.6;
	float width = 0.56 * slim * sqrt(clamp(h * 5.0, 0.0, 1.0)) * pow(1.0 - h, 0.75);
	// Về ngọn thì lưỡi lửa thu lại để không bị cắt ngang ở mép tấm.
	return width + lick * 0.55 * smoothstep(0.05, 0.5, h) * smoothstep(1.0, 0.6, h) * slim - abs(p.x - sway) - smoothstep(0.85, 1.0, h) * 0.1;
}

void fragment() {
	float clock = TIME * speed + seed;
	vec2 p = vec2(UV.x * 2.0 - 1.0, 0.0);
	float h = 1.0 - UV.y;
	float body = flame(p, h, clock, 1.0);
	// Tàn lửa tách ra bay lên.
	float rise = fract(clock * 0.8);
	vec2 ember = vec2(p.x - sin(seed + floor(clock * 0.8) * 2.4) * 0.35, (h - 0.55 - rise * 0.42) * 1.5);
	body = max(body, 0.075 * (1.0 - rise) - length(ember));
	if (body < 0.0) {
		discard;
	}
	float warm = min(flame(p, h * 1.3, clock, 0.72), body - 0.05);
	float hot = min(flame(p, h * 1.95 - 0.02, clock, 0.5), warm - 0.05);
	vec3 paint = mix(outer.rgb, middle.rgb, smoothstep(0.0, 0.05, warm));
	ALBEDO = mix(paint, inner.rgb, smoothstep(0.0, 0.05, hot));
}
