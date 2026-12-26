shader_type spatial;
render_mode unshaded, cull_disabled, shadows_disabled, depth_draw_never, blend_premul_alpha;
// Ngọn lửa nhỏ ở chót đuôi: tấm phẳng quay về máy quay. Chỉ hai lần đọc ảnh nhiễu nhỏ cho mỗi điểm, không vòng lặp, để máy yếu vẫn nhẹ.
uniform sampler2D noise : filter_linear, repeat_enable;
uniform float speed = 1.0;
uniform float seed = 0.0;

void vertex() {
	vec3 origin = MODEL_MATRIX[3].xyz;
	float size = length(MODEL_MATRIX[1].xyz);
	vec3 up = normalize(mix(vec3(0.0, 1.0, 0.0), INV_VIEW_MATRIX[1].xyz, 0.5));
	VERTEX = origin + (INV_VIEW_MATRIX[0].xyz * VERTEX.x + up * VERTEX.y + INV_VIEW_MATRIX[2].xyz * 0.12) * size;
	MODELVIEW_MATRIX = VIEW_MATRIX;
	NORMAL = INV_VIEW_MATRIX[2].xyz;
}

void fragment() {
	float clock = TIME * speed + seed;
	float x = UV.x * 2.0 - 1.0;
	float h = 1.0 - UV.y;
	float bend = texture(noise, vec2(x * 0.22 + seed, h * 0.2 - clock * 0.16)).r - 0.5;
	float tongues = smoothstep(0.25, 0.75, texture(noise, vec2(x * 0.42 + bend * 0.2, h * 0.28 - clock * 0.3)).r);
	// Chân tròn ôm lấy đuôi, phình ở một phần ba rồi vuốt nhọn.
	float width = 0.8 * smoothstep(0.0, 0.26, h) * (1.0 - h) + 0.05;
	float heat = 1.15 - 1.15 * abs(x + bend * (0.25 + 1.1 * h)) / width - (1.0 - tongues) * (0.15 + h * 0.75);
	heat *= smoothstep(1.0, 0.75, h) * smoothstep(0.0, 0.06, h);
	float body = smoothstep(0.0, 0.35, heat);
	float core = clamp(heat * 1.1 - h * 0.75, 0.0, 1.0);
	vec3 paint = mix(vec3(1.0, 0.24, 0.02), vec3(1.0, 0.5, 0.07), smoothstep(0.05, 0.35, core));
	paint = mix(paint, vec3(1.0, 0.78, 0.34), smoothstep(0.35, 0.85, core));
	ALPHA = body * 0.88 * smoothstep(0.0, 0.3, h + 0.08);
	ALBEDO = paint * ALPHA;
}
