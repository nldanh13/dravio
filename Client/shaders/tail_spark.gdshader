shader_type spatial;
render_mode unshaded, cull_disabled, shadows_disabled, depth_draw_never, blend_premul_alpha;
// Tia điện nhỏ nhảy quanh chót đuôi, đổi hình theo từng nhịp.
uniform vec4 color : source_color = vec4(1.0, 0.72, 0.22, 1.0);
uniform vec4 core : source_color = vec4(1.0, 1.0, 0.88, 1.0);
uniform float speed = 1.0;
uniform float seed = 0.0;

float hash(float n) {
	return fract(sin(n * 12.9898) * 43758.5453);
}

void vertex() {
	vec3 origin = MODEL_MATRIX[3].xyz;
	float size = length(MODEL_MATRIX[1].xyz);
	VERTEX = origin + (INV_VIEW_MATRIX[0].xyz * VERTEX.x + INV_VIEW_MATRIX[1].xyz * VERTEX.y + INV_VIEW_MATRIX[2].xyz * 0.1) * size;
	MODELVIEW_MATRIX = VIEW_MATRIX;
	NORMAL = INV_VIEW_MATRIX[2].xyz;
}

// Khoảng cách tới một tia gãy khúc nhiều tầng, từ tâm ra ngoài.
float arc(vec2 p, float key) {
	float turn = hash(key) * TAU;
	vec2 way = vec2(cos(turn), sin(turn));
	float along = dot(p, way);
	float side = dot(p, vec2(-way.y, way.x));
	float bend = 0.0;
	float tall = 0.2;
	float cells = 4.0;
	for (int i = 0; i < 3; i++) {
		float cell = along * cells + 40.0;
		bend += (mix(hash(floor(cell) + key), hash(floor(cell) + 1.0 + key), fract(cell)) - 0.5) * tall;
		tall *= 0.5;
		cells *= 2.3;
	}
	float reach = 0.45 + 0.5 * hash(key + 3.0);
	return abs(side - bend * smoothstep(0.0, 0.25, along)) + step(along, 0.0) + smoothstep(reach - 0.15, reach, along);
}

void fragment() {
	vec2 p = UV * 2.0 - 1.0;
	float clock = TIME * speed * 1.4 + seed;
	float light = 0.0;
	for (int i = 0; i < 3; i++) {
		// Mỗi tia lóe rất nhanh rồi tắt dần, xen những quãng nghỉ dài ngắn khác nhau.
		float own = clock * (1.0 + 0.23 * float(i)) + float(i) * 0.37;
		float key = floor(own) * 5.0 + float(i) * 17.0;
		float life = fract(own) * 4.0;
		float fade = exp(-life * 2.2) * step(0.15, hash(key + 9.0)) * step(life, 1.6) * (0.7 + 0.3 * sin(life * 60.0));
		float gap = arc(p, key);
		light += (0.0045 / (gap * gap * 9.0 + 0.0045) + smoothstep(0.25, 0.0, gap) * 0.12) * fade;
	}
	light *= smoothstep(1.0, 0.7, length(p));
	ALBEDO = mix(color.rgb, core.rgb, clamp(light * 1.2 - 0.2, 0.0, 1.0)) * light;
	ALPHA = clamp(light * 0.8, 0.0, 1.0);
}
