shader_type spatial;
// Mặt đảo: mảng cỏ ấm, cỏ non ở ven bờ, cát khô/ướt. Giữ lưới xây và cùng hai mẫu noise.
render_mode diffuse_lambert, specular_disabled;

uniform vec3 grass_a : source_color = vec3(0.45, 0.56, 0.30);
uniform vec3 grass_b : source_color = vec3(0.65, 0.72, 0.43);
uniform vec3 meadow : source_color = vec3(0.73, 0.76, 0.46);
uniform vec3 sand : source_color = vec3(0.95, 0.84, 0.63);
uniform vec3 wet_sand : source_color = vec3(0.70, 0.66, 0.48);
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
	float broad = noise(cell * 0.35);
	float detail = noise(cell * 1.7);
	// Giảm tương phản chi tiết nhỏ khi zoom xa, không thêm mẫu texture.
	float detail_weight = 0.3 * (1.0 - smoothstep(0.18, 0.65, max(fwidth(cell.x), fwidth(cell.y))));
	float blotch = mix(broad, detail, detail_weight);
	vec3 color = mix(grass_a, grass_b, smoothstep(0.22, 0.78, blotch));
	color = mix(color, meadow, smoothstep(0.10, 0.32, shore) * 0.35);
	float sandy = smoothstep(0.27, 0.44, shore + (blotch - 0.5) * 0.16);
	vec3 beach = mix(sand, wet_sand, smoothstep(0.56, 0.67, shore));
	color = mix(color, beach * (0.96 + 0.06 * blotch), sandy);

	// Lưới đặt sau màu nền để các ô xây vẫn rõ khi đặt công trình.
	vec2 low = unlocked.xy;
	vec2 high = unlocked.xy + unlocked.zw;
	vec2 inside = step(low, cell) * step(cell, high);
	vec2 width = fwidth(cell) * 1.2 + 0.02;
	vec2 edge = abs(fract(cell - 0.5) - 0.5);
	float line = 1.0 - min(smoothstep(0.0, width.x, edge.x), smoothstep(0.0, width.y, edge.y));
	color = mix(color, vec3(1.0, 0.98, 0.82), line * grid_strength * inside.x * inside.y);
	ALBEDO = color;
	ROUGHNESS = 1.0;
}
