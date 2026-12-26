shader_type canvas_item;
render_mode unshaded;
// Quần đảo nhìn từ trên: biển sâu ngả dần sang nước nông, bọt sóng đứt quãng, cát ướt, cát khô rồi tới đất của vùng.
// Mọi lớp tính từ khoảng cách tới các đoạn đường, nên bờ biển ôm theo đường đi ở mọi cỡ màn.
// Chỉ dựng một lần vào ảnh, không chạy lại mỗi khung hình.

const int MOST = 64;
// Hai đầu của từng đoạn theo px giao diện; đảo một điểm thì hai đầu trùng nhau.
uniform vec4 legs[MOST];
uniform vec3 soils[MOST];
uniform int count = 0;
uniform vec2 area = vec2(640.0, 500.0);
uniform float reach = 48.0;
// Đảo dẹt theo chiều dọc bao nhiêu lần, cho bản đồ nhìn nghiêng.
uniform float squash = 1.0;
// Có vẽ lối mòn dọc các đoạn không.
uniform bool trodden_ways = true;
// Bề rộng dải mép mà nước về một màu, để ghép với nền phẳng quanh bản đồ.
uniform float calm = 0.0;
uniform vec3 deep : source_color;
uniform vec3 lagoon : source_color;
uniform vec3 shallow : source_color;
uniform vec3 sand : source_color;
uniform vec3 foam : source_color;

float hash(vec2 p) {
	p = fract(p * vec2(0.1031, 0.1130));
	p += dot(p, p.yx + 33.33);
	return fract((p.x + p.y) * p.x * 7.13);
}

float noise(vec2 p) {
	vec2 cell = floor(p);
	vec2 at = fract(p);
	at = at * at * (3.0 - 2.0 * at);
	return mix(mix(hash(cell), hash(cell + vec2(1.0, 0.0)), at.x), mix(hash(cell + vec2(0.0, 1.0)), hash(cell + vec2(1.0, 1.0)), at.x), at.y);
}

float cloud(vec2 p) {
	return noise(p) * 0.6 + noise(p * 2.1 + 7.0) * 0.28 + noise(p * 4.3 + 19.0) * 0.12;
}

void fragment() {
	vec2 p = UV * area;
	vec2 bent = p + (vec2(cloud(p / 46.0), cloud(p / 46.0 + 31.0)) - 0.5) * 26.0;
	float shore = 1e5;
	float road = 1e5;
	vec3 soil = sand;
	for (int i = 0; i < count; i++) {
		vec2 way = legs[i].zw - legs[i].xy;
		float along = dot(way, way) + 0.001;
		vec2 gap = bent - legs[i].xy - way * clamp(dot(bent - legs[i].xy, way) / along, 0.0, 1.0);
		float near = length(gap * vec2(1.0, squash));
		if (near < shore) {
			shore = near;
			soil = soils[i];
		}
		road = min(road, distance(p, legs[i].xy + way * clamp(dot(p - legs[i].xy, way) / along, 0.0, 1.0)));
	}
	shore -= reach;
	float grain = cloud(p / 9.0);
	float patches = cloud(p / 60.0 + 4.0);

	// Nước: càng xa bờ càng sâu, có mảng sẫm và ánh nắng lăn tăn.
	vec3 water = mix(shallow, lagoon, smoothstep(0.0, 20.0, shore + patches * 8.0));
	water = mix(water, deep, smoothstep(14.0, 74.0, shore + patches * 34.0));
	water += (cloud(p * vec2(0.03, 0.085)) - 0.5) * 0.07;
	float glint = abs(cloud(p * vec2(0.028, 0.075) + 50.0) - 0.5);
	water = mix(water, foam, (1.0 - smoothstep(0.0, 0.01, glint)) * 0.14 * smoothstep(8.0, 30.0, shore));
	// Đáy cát hiện mờ ở mép nước.
	water = mix(sand * 0.94, water, smoothstep(-3.0, 9.0, shore));

	// Hai vệt bọt gợn theo bờ, đứt chỗ này nối chỗ kia.
	float curl = (cloud(p / 15.0 + 11.0) - 0.5) * 13.0;
	float torn = smoothstep(0.34, 0.5, noise(p / 24.0 + 3.0));
	float lace = 1.0 - smoothstep(0.7, 2.1, abs(shore - 5.0 + curl));
	float swell = (1.0 - smoothstep(0.5, 1.7, abs(shore - 14.0 + curl * 1.3))) * torn;
	water = mix(water, foam, max(lace * 0.8, swell * 0.45));

	// Cát ướt sát nước, cát khô ở trong, rồi mép cỏ răng cưa và đất của vùng.
	vec3 beach = mix(sand, sand * vec3(0.86, 0.79, 0.68), smoothstep(-9.0, 1.0, shore));
	beach *= 0.97 + grain * 0.06;
	float turf = shore + 13.0 + (cloud(p / 13.0 + 23.0) - 0.5) * 16.0;
	vec3 ground = soil * (0.9 + patches * 0.2);
	ground = mix(ground, soil * 1.1, smoothstep(0.56, 0.7, cloud(p / 17.0 + 40.0)) * 0.55);
	ground = mix(ground, soil * 0.8, smoothstep(-4.5, -0.5, turf) * 0.8);
	vec3 land = mix(ground, beach, smoothstep(-0.8, 0.8, turf));
	land = mix(land, beach * 0.93, smoothstep(0.8, 1.6, turf) * (1.0 - smoothstep(2.0, 6.0, turf)) * 0.6);

	// Lối mòn cát nối các ải.
	road = trodden_ways ? road : 1e5;
	float track = road + (cloud(p / 10.0 + 60.0) - 0.5) * 7.0;
	vec3 trodden = mix(sand * 1.03, soil, 0.12) * (0.97 + grain * 0.06);
	land = mix(land, trodden * 0.86, 1.0 - smoothstep(9.5, 11.0, track));
	land = mix(land, trodden, 1.0 - smoothstep(7.5, 9.0, track));

	vec2 inland = min(p, area - p);
	water = mix(water, deep, 1.0 - smoothstep(0.0, max(calm, 0.001), min(inland.x, inland.y)));
	COLOR = vec4(mix(land, water, smoothstep(-0.9, 0.9, shore)), 1.0);
}
