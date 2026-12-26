shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, shadows_disabled;
// Hạt hơi, khói, bụi: cục đất sét cạnh gọn có mặt sáng mặt tối. Tan bằng cách mòn dần từ mép, không mờ đi.
// Màu và độ tan (alpha) lấy từ hệ hạt.

varying float turn;

void vertex() {
	// Quay mặt về camera, giữ cỡ hạt; góc xoay của hạt nằm ở INSTANCE_CUSTOM.x.
	turn = INSTANCE_CUSTOM.x;
	float size = length(MODEL_MATRIX[1].xyz);
	MODELVIEW_MATRIX = VIEW_MATRIX * mat4(INV_VIEW_MATRIX[0] * size, INV_VIEW_MATRIX[1] * size, INV_VIEW_MATRIX[2] * size, MODEL_MATRIX[3]);
}

float lobe(vec2 p, float at, float far, float size) {
	return size - length(p - vec2(cos(at + turn), sin(at + turn)) * far);
}

void fragment() {
	vec2 p = vec2(UV.x * 2.0 - 1.0, 1.0 - UV.y * 2.0);
	float deep = lobe(p, 0.0, 0.0, 0.52);
	deep = max(deep, lobe(p, 0.4, 0.42, 0.44));
	deep = max(deep, lobe(p, 2.3, 0.4, 0.48));
	deep = max(deep, lobe(p, 4.3, 0.44, 0.4));
	deep -= (1.0 - smoothstep(0.0, 0.7, COLOR.a)) * 0.56;
	float soft = clamp(fwidth(deep), 0.004, 0.12);
	// Nắng từ trên trái: phần dưới phải sẫm hơn, một mảng sáng ở đỉnh.
	float lit = dot(p, vec2(-0.45, 0.89));
	vec3 paint = mix(COLOR.rgb * 0.8, COLOR.rgb, smoothstep(-0.22 - soft, -0.22 + soft, lit));
	paint = mix(paint, mix(COLOR.rgb, vec3(1.0), 0.35), smoothstep(0.3 - soft, 0.3 + soft, lit) * step(0.08, deep));
	ALBEDO = paint;
	ALPHA = smoothstep(0.0, soft * 2.0, deep) * 0.94;
}
