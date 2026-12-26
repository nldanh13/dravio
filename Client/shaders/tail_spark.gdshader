shader_type spatial;
render_mode unshaded, cull_disabled, shadows_disabled, depth_draw_never, blend_add;
// Tia điện nhỏ nhảy quanh chót đuôi, đổi hình theo từng nhịp.
uniform vec4 color : source_color = vec4(1.0, 0.86, 0.25, 1.0);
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

void fragment() {
	vec2 p = UV * 2.0 - 1.0;
	float beat = floor(TIME * speed * 9.0 + seed * 7.0);
	float far = length(p);
	float line = 0.0;
	float heart = 0.0;
	for (int i = 0; i < 3; i++) {
		float key = beat * 3.0 + float(i) * 17.0;
		float on = step(0.35, hash(key + 5.0));
		float turn = hash(key) * TAU;
		vec2 way = vec2(cos(turn), sin(turn));
		float along = dot(p, way);
		float side = dot(p, vec2(-way.y, way.x));
		float cell = along * 5.0;
		float bend = mix(hash(floor(cell) + key), hash(floor(cell) + 1.0 + key), fract(cell)) - 0.5;
		float gap = abs(side - bend * 0.32 * smoothstep(0.1, 0.35, along));
		float reach = step(0.12, along) * smoothstep(0.95, 0.6, along) * on;
		line = max(line, smoothstep(0.1, 0.03, gap) * reach);
		heart = max(heart, smoothstep(0.045, 0.01, gap) * reach);
	}
	float halo = smoothstep(0.8, 0.0, far) * 0.1 * (0.7 + 0.3 * hash(beat));
	ALBEDO = color.rgb * (line * 0.9 + halo) + core.rgb * heart;
}
