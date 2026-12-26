shader_type spatial;
// Nền tối nhẹ lúc ra chiêu và vũng sáng màu nguyên tố hắt xuống đất. Nhân vào nền nên cát sáng vẫn nhuộm được màu.
render_mode unshaded, cull_disabled, depth_draw_never, blend_mul, shadows_disabled;

const int LAMPS = 3;
uniform float amount = 0.0;
uniform vec3 night : source_color = vec3(0.60, 0.51, 0.70);
// xy: chỗ trên sân, z: bán kính, w: độ sáng.
uniform vec4 lamps[LAMPS];
uniform vec4 tints[LAMPS] : source_color;

varying vec2 spot;

void vertex() {
	spot = VERTEX.xz;
}

void fragment() {
	// Chỉ tối trong lòng sân, vật cảnh hai bên và biển giữ nguyên.
	vec2 far = abs(spot - vec2(0.0, 0.6)) / vec2(8.6, 6.4);
	float veil = amount * smoothstep(1.0, 0.45, length(far));
	vec3 tone = mix(vec3(1.0), night, veil);
	for (int i = 0; i < LAMPS; i++) {
		float near = max(0.0, 1.0 - distance(spot, lamps[i].xy) / max(lamps[i].z, 0.01));
		near = near * near * (3.0 - 2.0 * near) * lamps[i].w;
		tone = mix(tone, tints[i].rgb, near);
	}
	ALBEDO = tone;
}
