shader_type spatial;
// Một quad opaque, không depth/scene color, không phản chiếu, không nhận bóng.
// Màu biển ngọc gần bờ, xanh sâu xa đảo; hai lớp gợn và bọt bờ mềm.
render_mode unshaded;

uniform vec3 deep : source_color = vec3(0.26, 0.52, 0.62);
uniform vec3 lagoon : source_color = vec3(0.37, 0.72, 0.73);
uniform vec3 shallow : source_color = vec3(0.66, 0.86, 0.78);
uniform vec3 foam : source_color = vec3(0.96, 0.98, 0.90);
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
	float distance_to_shore = reach - shore_radius;
	float time = TIME * motion;
	vec3 color = mix(shallow, lagoon, smoothstep(0.0, 6.0, distance_to_shore));
	color = mix(color, deep, smoothstep(5.0, 30.0, distance_to_shore));
	float wave_a = sin(world.x * 0.9 + time * 0.5 + sin(world.y * 0.7 - time * 0.3));
	float wave_b = sin(world.y * 0.8 - time * 0.4);
	float ripple = wave_a * wave_b;
	float detail_weight = 1.0 - smoothstep(0.20, 0.75, max(fwidth(world.x), fwidth(world.y)));
	color = mix(color, foam, smoothstep(0.70, 1.0, ripple) * 0.13 * detail_weight);
	// Dải bọt gắn vào tọa độ thế giới, không trôi khi di chuyển camera.
	float beat = 0.9 + 0.35 * sin(time * 0.6 + atan(offset.y, offset.x) * 7.0);
	float antialias = max(fwidth(reach), 0.04);
	float crest = 1.0 - smoothstep(0.12, 0.48 + antialias, abs(distance_to_shore - beat));
	float wash = 1.0 - smoothstep(0.0, 0.55 + antialias, abs(distance_to_shore - 0.12));
	color = mix(color, foam, max(crest * 0.65, wash * 0.25));
	ALBEDO = color;
}
