shader_type spatial;
// Nền sân đấu vẽ trong một lượt: biển và bọt phía sau, cát ướt, ô sân nét đứt, cỏ hai bên.
render_mode specular_disabled;

uniform vec3 sand : source_color;
uniform vec3 grass : source_color;
uniform vec3 deep : source_color = vec3(0.16, 0.50, 0.70);
uniform vec3 lagoon : source_color = vec3(0.30, 0.72, 0.76);
uniform vec3 foam : source_color = vec3(1.0, 1.0, 0.97);
uniform sampler2D grain : repeat_enable, filter_linear_mipmap;
// Mép nước theo trục z, nửa bề rộng bãi cát, và số ô: x là số cột mỗi đội, y là số hàng trên và dưới hàng giữa.
uniform float shore = -5.6;
uniform float beach = 7.0;
uniform vec2 reach = vec2(3.0, 1.0);
uniform vec2 cell = vec2(2.2, 2.1);
uniform float motion = 1.0;

varying vec2 spot;

void vertex() {
	spot = VERTEX.xz;
}

vec3 land(float rough, float fine, float blur) {
	vec3 ground = sand * (0.95 + 0.10 * fine) * (0.94 + 0.12 * rough);
	// Cỏ hai bên, mép lượn theo vân.
	float edge = abs(spot.x) - beach - sin(spot.y * 0.8 + sign(spot.x)) * 0.6 - (rough - 0.5) * 2.4 + smoothstep(shore + 2.6, shore + 0.6, spot.y) * 5.0;
	ground = mix(ground, sand * 0.84, smoothstep(-0.35, 0.0, edge) * 0.8);
	ground = mix(ground, grass * (0.90 + 0.2 * fine), smoothstep(-0.05, 0.06, edge));
	// Ô sân: ô đậm nhạt xen kẽ và viền nét đứt.
	vec2 at = spot / cell + vec2(0.0, 0.5);
	vec2 id = floor(at);
	if (abs(id.x + 0.5) > reach.x || abs(id.y) > reach.y) {
		return ground;
	}
	vec2 inside = abs(fract(at) - 0.5) * cell;
	vec2 straight = cell * 0.5 - 0.23;
	vec2 over = inside - straight;
	float box = length(max(over, 0.0)) - 0.16 + min(max(over.x, over.y), 0.0);
	float pick = fract(sin(dot(id, vec2(12.99, 78.23))) * 437.58);
	ground *= 1.0 - 0.09 * step(0.62, pick) * (1.0 - smoothstep(-blur, blur, box));
	float along = over.x > over.y ? spot.y : spot.x;
	float dash = smoothstep(0.18, 0.30, abs(fract(along * 4.4) - 0.5));
	float line = 1.0 - smoothstep(0.012, 0.012 + blur * 1.2, abs(box));
	return mix(ground, sand * 0.72, line * dash * 0.75);
}

vec3 sea(float away, float time) {
	vec3 water = mix(mix(sand, lagoon, 0.55), lagoon, smoothstep(0.0, 1.3, away));
	water = mix(water, deep, smoothstep(1.6, 8.0, away));
	float ripple = textureLod(grain, vec2(spot.x * 0.05 + time * 0.006, spot.y * 0.17 - time * 0.012), 0.0).r;
	water = mix(water, foam, smoothstep(0.64, 0.70, ripple) * 0.38);
	return mix(water, deep, (1.0 - smoothstep(0.32, 0.40, ripple)) * 0.22);
}

void fragment() {
	float rough = texture(grain, spot * 0.09).r;
	float fine = texture(grain, spot * 0.45).r;
	float blur = max(fwidth(spot.x), fwidth(spot.y));
	float time = TIME * motion;
	float bank = shore + sin(spot.x * 0.42) * 0.45 + sin(spot.x * 0.95 + 1.7) * 0.2;
	// Dương là ngoài biển. Phần lớn điểm ảnh chỉ tính một bên.
	float away = bank - spot.y + sin(time * 0.7 + spot.x * 0.12) * 0.16;
	vec3 color = vec3(0.0);
	if (away < 0.05) {
		color = land(rough, fine, blur);
		color = mix(color, sand * 0.80, smoothstep(-0.75, -0.25, away) * 0.85);
	}
	if (away > -0.4) {
		color = mix(color, sea(away, time), smoothstep(-0.03, 0.05, away));
		float lace = (rough - 0.5) * 0.7;
		float wash = 1.0 - smoothstep(0.10, 0.16 + blur, abs(away - 0.08 + lace * 0.2));
		float second = 1.0 - smoothstep(0.03, 0.08 + blur, abs(away - 0.95 - lace - 0.12 * sin(time * 0.5 + spot.x)));
		color = mix(color, foam, max(wash * 0.95, second * 0.7));
	}
	ALBEDO = color;
	ROUGHNESS = 1.0;
}
