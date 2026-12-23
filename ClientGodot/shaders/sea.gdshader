shader_type spatial;
// Biển lặng: hai lớp gợn chậm và bọt sát bờ. Không đọc depth để chạy được trên máy yếu.
render_mode unshaded;

uniform vec3 deep : source_color = vec3(0.36, 0.64, 0.68);
uniform vec3 shallow : source_color = vec3(0.60, 0.83, 0.80);
uniform vec2 center = vec2(32.0, -32.0);
uniform float shore_radius = 23.0;
uniform float motion = 1.0;

varying vec2 world;

void vertex() {
	world = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xz;
}

void fragment() {
	vec2 offset = world - center;
	// Cùng dạng superellipse với bờ đảo trong island_terrain.gd.
	float reach = pow(pow(abs(offset.x), 3.0) + pow(abs(offset.y), 3.0), 1.0 / 3.0);
	float time = TIME * motion;
	vec3 color = mix(shallow, deep, smoothstep(shore_radius, shore_radius + 16.0, reach));
	float ripple = sin(world.x * 0.9 + time * 0.5 + sin(world.y * 0.7 - time * 0.3)) * sin(world.y * 0.8 - time * 0.4);
	color += smoothstep(0.82, 1.0, ripple) * 0.07;
	float beat = shore_radius + 0.9 + 0.35 * sin(time * 0.6 + atan(offset.y, offset.x) * 7.0);
	color = mix(color, vec3(0.97, 0.98, 0.93), (1.0 - smoothstep(0.0, 0.45, abs(reach - beat))) * 0.55);
	ALBEDO = color;
}
