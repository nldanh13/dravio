shader_type spatial;
// Mặt đảo: cỏ hai tông, vành cát, lưới ô vuông mờ trong vùng đã mở.
render_mode diffuse_lambert, specular_disabled;

uniform vec3 grass_a : source_color = vec3(0.51, 0.60, 0.36);
uniform vec3 grass_b : source_color = vec3(0.58, 0.66, 0.41);
uniform vec3 sand : source_color = vec3(0.93, 0.82, 0.60);
// Góc và cạnh vùng đã mở, tính bằng ô.
uniform vec4 unlocked = vec4(16.0, 16.0, 32.0, 32.0);
uniform float grid_strength = 0.10;

varying vec3 world;
varying float shore;

float hash(vec2 p) {
	return fract(sin(dot(p, vec2(41.3, 289.1))) * 4375.5);
}

float noise(vec2 p) {
	vec2 i = floor(p);
	vec2 f = smoothstep(0.0, 1.0, fract(p));
	return mix(mix(hash(i), hash(i + vec2(1.0, 0.0)), f.x), mix(hash(i + vec2(0.0, 1.0)), hash(i + vec2(1.0, 1.0)), f.x), f.y);
}

void vertex() {
	world = VERTEX;
	shore = UV.x;
}

void fragment() {
	vec2 cell = vec2(world.x, -world.z);
	float blotch = noise(cell * 0.35) * 0.7 + noise(cell * 1.7) * 0.3;
	vec3 color = mix(grass_a, grass_b, smoothstep(0.3, 0.7, blotch));
	vec2 low = unlocked.xy;
	vec2 high = unlocked.xy + unlocked.zw;
	vec2 inside = step(low, cell) * step(cell, high);
	vec2 width = fwidth(cell) * 1.2 + 0.02;
	vec2 edge = abs(fract(cell - 0.5) - 0.5);
	float line = 1.0 - min(smoothstep(0.0, width.x, edge.x), smoothstep(0.0, width.y, edge.y));
	color = mix(color, vec3(1.0, 0.98, 0.82), line * grid_strength * inside.x * inside.y);
	color = mix(color, sand * (0.96 + 0.06 * blotch), smoothstep(0.30, 0.42, shore + (blotch - 0.5) * 0.16));
	ALBEDO = color;
	ROUGHNESS = 1.0;
}
