shader_type spatial;
// Kén ánh sáng quanh rồng đang tiến hóa: rìa sáng, giữa mờ để còn thấy bóng rồng, vệt sáng quấn quanh trôi chậm (AN12 §2).
render_mode unshaded, shadows_disabled, depth_draw_never, cull_back;

uniform vec3 tint : source_color = vec3(1.0, 0.92, 0.5);
uniform float strength = 1.0;
// 1 là trắng xóa, che hẳn rồng bên trong để đổi hình.
uniform float flash = 0.0;
// Vòng mỗi giây; 0 khi Giảm chuyển động.
uniform float speed = 0.5;

varying float along;
varying float around;

void vertex() {
	along = UV.y;
	around = UV.x;
}

void fragment() {
	float rim = pow(1.0 - abs(dot(NORMAL, VIEW)), 1.6);
	// Số vòng nguyên để vệt sáng không gãy ở mép lưới.
	float band = sin((along * 5.0 + around * 2.0 - TIME * speed * 0.5) * 6.2832);
	float thread = smoothstep(0.72, 1.0, band) * smoothstep(0.0, 0.15, along) * smoothstep(1.0, 0.85, along);
	float breath = 0.5 + 0.5 * sin(TIME * speed * 6.2832);
	ALBEDO = mix(tint, vec3(1.0), clamp(rim * 0.35 + thread * 0.5 + flash, 0.0, 1.0));
	ALPHA = clamp(0.46 + rim * 0.5 + thread * 0.3 + breath * 0.08 + flash, 0.0, 1.0) * strength;
}
