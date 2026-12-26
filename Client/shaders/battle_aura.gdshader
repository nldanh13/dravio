shader_type spatial;
render_mode unshaded, blend_add, depth_draw_never, shadows_disabled, cull_back;
// Lớp phủ thân trong trận. Lúc ra chiêu, ánh nguyên tố chạy từ đuôi lên miệng; lúc trúng đòn, viền thân lóe màu của đòn.
// Chỉ mặc trong chốc lát nên ngoài lúc đó không tốn lượt vẽ nào.
uniform vec4 tint : source_color = vec4(1.0);
uniform float power = 0.0;
// Phần sáng đều khắp thân so với phần chỉ sáng ở viền.
uniform float even = 0.2;
// Vị trí đầu luồng sáng theo trục đuôi → miệng, và bề dài của nó. Lớn hơn miệng thì cả thân đều sáng.
uniform float front = 100.0;
uniform float trail = 1.0;

varying float lit;

void vertex() {
	lit = front > 50.0 ? 1.0 : smoothstep(front - trail, front, VERTEX.z) * smoothstep(front + 0.25, front, VERTEX.z);
}

void fragment() {
	float rim = 1.0 - clamp(dot(NORMAL, VIEW), 0.0, 1.0);
	ALBEDO = tint.rgb * (even + (1.0 - even) * rim * rim) * lit * power;
}
