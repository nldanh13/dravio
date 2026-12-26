shader_type spatial;
// Vòng sóng loang trên mặt biển: một viền bọt mảnh đi ra ngoài rồi tan. COLOR.r là tiến độ 0 đến 1 của từng vòng.
render_mode unshaded, blend_mix, shadows_disabled, depth_draw_never, cull_disabled;

uniform vec3 foam : source_color = vec3(0.96, 0.98, 0.93);
varying flat float age;

void vertex() {
	age = COLOR.r;
}

void fragment() {
	vec2 spot = UV * 2.0 - 1.0;
	float angle = atan(spot.y, spot.x);
	float away = length(spot) * (1.0 + 0.012 * sin(angle * 3.0 + 0.8) + 0.008 * sin(angle * 7.0 + 1.7));
	float edge = mix(0.25, 0.92, 1.0 - (1.0 - age) * (1.0 - age));
	float wide = mix(0.13, 0.05, age);
	float rim = 1.0 - smoothstep(0.0, wide, abs(away - edge));
	float inner = (1.0 - smoothstep(0.0, wide, abs(away - edge * 0.62))) * 0.45;
	// Lúc mới chạm nước cả lòng vòng còn trắng bọt.
	float froth = (1.0 - smoothstep(edge * 0.6, edge, away)) * 0.55 * (1.0 - smoothstep(0.0, 0.35, age));
	ALBEDO = foam;
	ALPHA = clamp(rim + inner + froth, 0.0, 1.0) * 0.8 * (1.0 - smoothstep(0.35, 1.0, age));
}
