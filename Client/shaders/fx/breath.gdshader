shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, blend_premul_alpha, shadows_disabled;
#include "fx_common.gdshaderinc"
#include "fx_matte.gdshaderinc"
// Luồng phun từ miệng (UV.x = 0), dừng ngay sau thân mục tiêu ở 72% bề ngang. Mảng phẳng cạnh gọn như đất sét,
// mỗi nguyên tố một dáng: lửa thành lưỡi, nước và gió thành dải, băng thành phiến, tối thành đốm mực, sét gãy khúc.
uniform sampler2D grain : filter_linear, repeat_enable;
uniform int form = 0;
// Núm chỉnh theo phong cách, khai trong FxLibrary.KNOBS.
uniform float mouth = 0.05;
uniform float spread = 0.46;
uniform float flow = 1.0;

// Đốm tròn nối đuôi nhau từ miệng tới đích, to dần. Trả về khoảng cách vào trong, dương là trong.
float blobs(vec2 p, float corner, float when) {
	float deep = -1.0;
	for (int i = 0; i < 16; i++) {
		float own = float(i);
		float luck = hash(vec2(own, floor(seed * 40.0)));
		float way = fract(own / 16.0 + when * 1.5);
		float size = mix(mouth * 1.4, spread * 0.65, way) * mix(0.7, 1.15, luck) * smoothstep(1.0, 0.86, way);
		vec2 at = vec2(way * 3.15 + 0.05, (fract(luck * 7.3) - 0.5) * 1.35 * spread * way);
		vec2 q = p - at;
		float a = atan(q.y, q.x) * corner / 6.28318 + luck * 4.0;
		// corner = 0 thì tròn, lớn hơn thì là đa giác.
		float line = corner > 0.0 ? cos((fract(a) - 0.5) * 6.28318 / corner) : 1.0;
		deep = max(deep, (size - length(q) * line) / max(size, 0.02) * 0.34);
	}
	return deep;
}

// Mép một lưỡi lửa: dốc lên từ từ rồi hụt xuống gấp, nên ngọn nào cũng chĩa về phía trước.
float lick(float along) {
	float part = fract(along);
	return pow(part, 1.4) * smoothstep(1.0, 0.8, part);
}

void fragment() {
	float x = UV.x;
	// Đơn vị là nửa bề cao tấm; tấm dài gấp đôi bề cao.
	vec2 p = vec2(x * 4.0, 1.0 - UV.y * 2.0);
	float reach = clamp(x / 0.72, 0.0, 1.0);
	// Hẹp bằng khe miệng ở gốc rồi mới bung nón; chụm tròn lại ngay sau mục tiêu.
	float cone = mix(mouth, spread, pow(reach, 1.5));
	cone *= sqrt(max(0.0, 1.0 - pow(max(x - 0.62, 0.0) / 0.19, 2.0)));
	float front = t * 5.5;
	float tail = smoothstep(0.62, 1.0, t) * 0.95;
	float rush = t * 5.0 * flow;
	float broad = texture(grain, vec2(p.x * 0.13 - rush * 0.2 + seed, p.y * 0.3 + seed)).r;
	float fine = texture(grain, vec2(p.x * 0.24 - rush * 0.42 - seed, p.y * 0.62 - seed)).r;
	float deep;
	float tone;
	if (form == 4 || form == 6 || form == 1) {
		// Dải nước, dải gió, dải lá uốn theo nhau.
		deep = -1.0;
		float lanes = form == 4 ? 5.0 : 4.0;
		for (int i = 0; i < 5; i++) {
			float own = float(i) - (lanes - 1.0) * 0.5;
			if (float(i) >= lanes) {
				break;
			}
			float path = own / lanes * 1.8 * cone + sin(p.x * 2.6 - rush * 3.2 + own * 2.0 + seed * 6.0) * cone * (form == 4 ? 0.16 : 0.34);
			float wide = cone * (form == 4 ? 0.3 : 0.2) * (0.55 + 0.9 * texture(grain, vec2(p.x * 0.2 - rush * 0.4, own * 0.37 + seed)).r) + 0.012;
			deep = max(deep, (wide - abs(p.y - path)) / max(cone, 0.05));
		}
		tone = deep * 2.4 + 0.2 * (1.0 - reach);
	} else if (form == 3) {
		// Ba tia sét gãy khúc, đổi dáng liên tục.
		deep = -1.0;
		float beat = floor(t * 22.0);
		for (int i = 0; i < 3; i++) {
			float own = float(i) - 1.0;
			float path = own * cone * 0.62 + (zigzag(p.x * 0.8 + beat * 0.37 + own * 0.3) * 0.5 + zigzag(p.x * 1.9 - beat * 0.61 + own) * 0.28) * cone;
			float wide = mix(0.04, 0.085, hash(vec2(beat, own))) * (i == 1 ? 1.5 : 1.0);
			deep = max(deep, (wide - abs(p.y - path)) * 3.0);
		}
		deep = min(deep, (cone * 1.4 - abs(p.y)) * 3.0);
		tone = deep * 4.0 + 0.15;
	} else if (form == 7) {
		// Chùm sáng thẳng, mép rung nhẹ.
		deep = (cone * (0.42 + 0.3 * abs(sin(p.x * 1.7 - rush * 3.0))) - abs(p.y)) / max(cone, 0.05);
		tone = deep * 1.6 + 0.1;
	} else if (form == 8 || form == 2 || form == 5) {
		deep = blobs(p, form == 8 ? 0.0 : form == 2 ? 5.0 : 4.0, t * flow);
		tone = deep * 1.6 + p.y / max(cone, 0.1) * 0.25 + 0.1;
	} else {
		// Lưỡi lửa bong ra ở hai mép, hai nhịp to nhỏ chồng nhau; càng gần đích càng bung.
		float side = p.y > 0.0 ? 0.0 : 0.43;
		float bend = p.x + (broad - 0.5) * 0.5;
		float tongue = lick(bend * 0.62 - rush * 0.5 + side + seed) * 0.75 + lick(bend * 1.45 - rush * 0.95 - side + seed * 3.0) * 0.4;
		float edge_at = mix(0.75, 0.42, reach) + tongue * mix(0.3, 1.15, reach);
		deep = edge_at - abs(p.y) / max(cone, 0.02);
		// Khe hở chạy trong thân lửa gần đích.
		deep = min(deep, (fine - mix(0.05, 0.4, reach * reach)) * 3.0 + smoothstep(0.35, 0.0, abs(p.y) / max(cone, 0.02)) * 0.5);
		tone = deep * 0.85 + (broad - 0.5) * 0.5 + 0.28 * (1.0 - reach);
	}
	// Bọt trắng sôi quanh chỗ nước đập vào.
	float foam = -1.0;
	for (int i = 0; i < 12 && form == 4; i++) {
		float luck = hash(vec2(float(i), floor(seed * 40.0) + 3.0));
		float age = fract(luck * 9.0 + t * 5.0);
		vec2 at = vec2(2.8 + (luck - 0.5) * 0.5, (fract(luck * 5.7) - 0.45) * 0.8 + age * 0.12);
		foam = max(foam, (mix(0.06, 0.15, fract(luck * 3.1)) * sin(age * PI) - length(p - at)) * 4.0);
	}
	foam = min(foam, (front - 0.75) * 4.0);
	tone = max(tone, foam > 0.0 ? 1.0 : 0.0);
	deep = max(deep, foam);
	// Đầu luồng nhọn, đuôi luồng đứt từng mảng chứ không mờ dần.
	deep = min(deep, (front - x - 0.35 * abs(p.y)) * 4.0 + (fine - 0.5) * 0.5);
	deep = tail > 0.0 ? min(deep, (x - tail) * 5.0 - abs(p.y) * 1.4 / max(cone, 0.1) * 0.5 - (1.0 - fine) * 0.9 + 0.4) : deep;
	deep -= smoothstep(0.75, 1.0, t) * 0.7;
	float body = cut(deep, 0.0) * smoothstep(0.0, 0.015, x) * step(x, 0.808 + 0.1 * step(0.0, foam) + (form == 8 || form == 2 || form == 5 ? 0.1 : 0.0)) * color.a;
	ALBEDO = matte(tone, deep) * body;
	ALPHA = body;
}
