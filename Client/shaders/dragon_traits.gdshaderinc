// Màu và họa tiết theo vùng da. Tính trên bảng màu sRGB trước khi chiếu sáng.
// Màu gốc của loài, màu bảng B, và phần thân mà bảng B phủ.
uniform vec3 skin_from = vec3(1.0);
uniform vec3 skin_to = vec3(1.0);
uniform float skin_share = 0.0;
uniform vec3 belly_from = vec3(1.0);
uniform vec3 belly_to = vec3(1.0);
uniform float belly_share = 0.0;
uniform vec4 eye = vec4(0.0);
uniform vec4 mark_color = vec4(1.0);
uniform int motif = 1;
uniform float flanks = 0.0;
uniform float ends = 0.0;
uniform float relief = 0.0;
uniform vec4 edge_color = vec4(1.0);
uniform float edge = 0.0;
uniform vec4 glow_color : source_color = vec4(1.0);
uniform float glow = 0.0;
uniform float pulse = 1.0;
uniform bool glowing = true;

vec3 to_linear(vec3 c) {
	return mix(pow((c + 0.055) / 1.055, vec3(2.4)), c / 12.92, lessThan(c, vec3(0.04045)));
}

float hash(vec2 p) {
	return fract(sin(dot(p, vec2(41.3, 289.1))) * 9137.7);
}

// 1 ở nơi có nét, 0 ở nền. cover là phần diện tích cần phủ.
float strokes(vec2 at, float cover) {
	float soft = 0.06;
	if (motif == 1) {
		vec2 grid = vec2(at.x * 13.0, at.y * 5.0);
		vec2 cell = floor(grid);
		vec2 middle = vec2(0.5) + (vec2(hash(cell), hash(cell + 7.0)) - 0.5) * 0.4;
		float size = sqrt(cover / 3.14) * mix(0.8, 1.4, hash(cell + 3.0));
		return 1.0 - smoothstep(size - soft, size + soft, distance(fract(grid), middle));
	}
	float wave;
	if (motif == 2) {
		wave = at.x * 11.0 + sin(at.y * 5.0) * 0.25;
	} else if (motif == 3) {
		wave = at.y * 6.0 + sin(at.x * 34.0) * 0.32;
	} else {
		// Nhánh xiên tỏa từ sống lưng xuống, gãy khúc như gân lá.
		wave = at.x * 9.0 + at.y * 3.0 + abs(fract(at.y * 5.0) - 0.5) * 0.7;
	}
	float gap = abs(fract(wave) - 0.5);
	float width = cover * (motif == 2 ? mix(0.9, 0.35, smoothstep(0.3, 0.75, at.y)) : 0.75);
	return 1.0 - smoothstep(width - soft, width + soft, gap);
}

vec3 gene_color(vec3 color, float zone, vec2 at, bool painted) {
	float on_skin = step(0.45, zone);
	float on_back = clamp(zone * 2.0 - 1.0, 0.0, 1.0);
	float body = smoothstep(-0.08, 0.02, at.x) * on_skin;
	if (on_skin > 0.5) {
		// Chỉ lộ màu mắt hoặc hiệu ứng thì bỏ qua cả bước tô lại thân.
		if (skin_share + belly_share + flanks + ends + relief + edge == 0.0) {
			return color;
		}
		// Hai bảng màu cùng hiện: bảng B thành yên màu dọc lưng và khoang ngang bụng.
		float saddle = skin_share >= 1.0 ? 1.0 : (skin_share <= 0.0 ? 0.0 : 1.0 - smoothstep(skin_share - 0.05, skin_share + 0.05, at.y + sin(at.x * 30.0) * 0.035));
		float bands = belly_share >= 1.0 ? 1.0 : (belly_share <= 0.0 ? 0.0 : 1.0 - smoothstep(belly_share * 0.5 - 0.06, belly_share * 0.5 + 0.06, abs(fract(at.x * 14.0) - 0.5)));
		// Nhân theo tỷ lệ để giữ chỗ khuất và vệt loang đã tô sẵn ở đỉnh.
		vec3 before = mix(belly_from, skin_from, on_back);
		color *= mix(mix(belly_from, belly_to, bands), mix(skin_from, skin_to, saddle), on_back) / before;
		float on_side = smoothstep(0.2, 0.27, at.y) * (1.0 - smoothstep(0.6, 0.68, at.y)) * smoothstep(0.05, 0.12, at.x) * (1.0 - smoothstep(0.55, 0.62, at.x));
		float at_ends = max(1.0 - smoothstep(0.1, 0.16, at.x), smoothstep(0.62, 0.68, at.x)) * (1.0 - smoothstep(0.6, 0.7, at.y));
		float ink = max(flanks > 0.0 ? strokes(at, flanks) * on_side : 0.0, ends > 0.0 ? strokes(at, ends * 1.6) * at_ends : 0.0);
		// Nét vẽ tối theo chỗ khuất như da quanh nó.
		color = mix(color, mark_color.rgb * mix(0.75, 1.0, smoothstep(0.1, 0.6, max(color.r, max(color.g, color.b)))), ink * body * on_back * 0.85);
		if (relief + edge > 0.0) {
			vec2 grid = vec2(at.x * 22.0, at.y * 9.0);
			grid.y += 0.5 * mod(floor(grid.x), 2.0);
			vec2 cell = fract(grid) - vec2(0.0, 0.5);
			// Mép vảy hình cung úp về phía đuôi.
			float rim = length(vec2(cell.x, cell.y * 1.5)) - 0.75;
			float line = 1.0 - smoothstep(0.03 + edge, 0.09 + edge, abs(rim));
			float upper = body * on_back * (1.0 - smoothstep(0.55, 0.68, at.y));
			color *= 1.0 - relief * upper * (0.16 * line + 0.05 * smoothstep(-0.7, 0.0, rim) - 0.05);
			color = mix(color, edge_color.rgb, edge > 0.0 ? line * upper * 0.5 : 0.0);
		}
	} else if (zone > 0.12 && eye.a > 0.0) {
		if (painted) {
			// Mắt vẽ trên ảnh: chỉ đổi phần tròng có màu, giữ lòng trắng, đồng tử và đốm sáng.
			float most = max(color.r, max(color.g, color.b));
			float least = min(color.r, min(color.g, color.b));
			float iris = smoothstep(0.3, 0.5, (most - least) / max(most, 0.01)) * smoothstep(0.2, 0.35, most);
			color = mix(color, eye.rgb * mix(0.8, 1.0, most), iris);
		} else {
			color = eye.rgb * mix(0.8, 1.0, color.r);
		}
	}
	return clamp(color, 0.0, 1.0);
}

vec3 gene_glow(vec3 normal, vec3 view, float time) {
	if (glowing && glow > 0.0) {
		float edge_light = pow(1.0 - clamp(dot(normal, view), 0.0, 1.0), 2.0);
		return glow_color.rgb * glow * (0.6 + 3.0 * edge_light) * mix(1.0, 0.65 + 0.35 * sin(time * 1.8), pulse);
	}
	return vec3(0.0);
}
