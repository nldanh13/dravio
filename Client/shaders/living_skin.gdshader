shader_type spatial;
render_mode unshaded, blend_add, depth_draw_never, shadows_disabled, cull_back;
// Lớp phủ làm phần phát sáng đã vẽ sẵn trên da (dung nham, vân sét, đốm biển sâu) sáng lên và chuyển động. Không đụng tới vật liệu da.
uniform sampler2D albedo_texture : source_color, filter_linear_mipmap;
uniform vec4 glow : source_color = vec4(1.0, 0.35, 0.05, 1.0);
// Phần da nào sáng: sắc màu cần tìm, 0 → 1 như HSV, độ rộng quanh nó, và độ rực tối thiểu.
uniform float hue = 0.04;
uniform float width = 0.06;
uniform float vivid = 0.7;
uniform float bright = 0.6;
// 0 là thở chậm như dung nham, 1 là chớp như sét.
uniform float flash = 0.0;
uniform float power = 0.6;
// Lửa ở chót đuôi hắt ánh ấm lên da quanh đó.
uniform vec3 fire_at = vec3(0.0);
uniform float fire = 0.0;
uniform float speed = 1.0;
uniform float seed = 0.0;

varying vec3 spot;

float hash(float n) {
	return fract(sin(n * 12.9898) * 43758.5453);
}

vec3 to_hsv(vec3 c) {
	vec4 p = mix(vec4(c.bg, -1.0, 2.0 / 3.0), vec4(c.gb, 0.0, -1.0 / 3.0), step(c.b, c.g));
	vec4 q = mix(vec4(p.xyw, c.r), vec4(c.r, p.yzx), step(p.x, c.r));
	float d = q.x - min(q.w, q.y);
	return vec3(abs(q.z + (q.w - q.y) / (6.0 * d + 0.0001)), d / (q.x + 0.0001), q.x);
}

void vertex() {
	spot = VERTEX;
}

void fragment() {
	// Ảnh đã đổi sang tuyến tính; đổi ngược để so sắc màu như mắt nhìn.
	vec3 seen = to_hsv(pow(texture(albedo_texture, UV).rgb, vec3(1.0 / 2.2)));
	float off = abs(fract(seen.x - hue + 0.5) - 0.5);
	float lit = smoothstep(width, width * 0.6, off) * smoothstep(vivid - 0.12, vivid, seen.y) * smoothstep(bright - 0.12, bright, seen.z);
	float clock = TIME * speed + seed;
	float breath = 0.5 + 0.5 * sin(clock * 1.9 + spot.z * 4.0 + spot.y * 2.0);
	// Vệt sét chạy từ đầu tới đuôi rồi nghỉ, mỗi nhịp một chỗ khác.
	float beat = floor(clock * 1.1);
	float run = fract(clock * 1.1) * 4.2 - 1.6;
	float bolt = smoothstep(0.35, 0.0, abs(spot.z + run - hash(beat) * 0.6)) + 0.12;
	float near = max(1.0 - distance(spot, fire_at) / 0.62, 0.0);
	float flicker = 0.8 + 0.12 * sin(clock * 11.0) + 0.08 * sin(clock * 17.3);
	ALBEDO = glow.rgb * (lit * mix(breath, bolt, flash) * power + near * near * flicker * fire);
}
