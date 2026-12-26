// Khói lửa nướng sẵn (tools/art/bake_fx.py): ảnh nhiều khung, R là độ đục, G là nhiệt, B là ánh sáng từ trên.
uniform sampler2D book : filter_linear, repeat_disable;
uniform vec4 smoke : source_color = vec4(0.5, 0.5, 0.5, 1.0);
// Phần tự sáng: lửa và sét cháy trắng, hơi nước và bụi chỉ sáng nhẹ.
uniform float heat = 1.0;
// Khói đặc hay loãng sau lúc lóe đầu tiên.
uniform float thick = 1.0;

vec4 leaf_of(vec2 uv, vec2 grid, float page) {
	// Chừa nửa điểm ảnh ở mép để không lem sang khung bên cạnh.
	vec2 at = vec2(mod(page, grid.x), floor(page / grid.x)) + clamp(uv, 0.004, 0.996);
	return textureLod(book, at / grid, 0.0);
}

// Khung thứ [frame], lẻ thì trộn với khung kế cho chuyển động liền.
vec4 book_at(vec2 uv, vec2 grid, float frame) {
	float last = grid.x * grid.y - 1.0;
	frame = clamp(frame, 0.0, last);
	float page = floor(frame);
	return mix(leaf_of(uv, grid, page), leaf_of(uv, grid, min(page + 1.0, last)), frame - page);
}

// Màu theo nhiệt: khói, màu nguyên tố sẫm, màu chính, rồi lõi sáng. Chỉ chỗ nóng nhất mới trắng.
vec3 burn(float hot, float light) {
	float glow = hot * mix(0.8, 1.0, heat);
	vec3 paint = mix(smoke.rgb * mix(0.55, 1.1, light), color.rgb * 0.5, smoothstep(0.02, 0.12, glow));
	paint = mix(paint, color.rgb, smoothstep(0.1, 0.26, glow));
	paint = mix(paint, mix(color.rgb, core.rgb, 0.45), smoothstep(0.24, 0.42, glow));
	paint = mix(paint, core.rgb, smoothstep(0.42, 0.7, glow));
	// Mặt khuất dưới tối hơn, cho luồng có khối.
	paint *= mix(mix(0.62, 1.08, light), 1.0, smoothstep(0.3, 0.6, glow));
	return mix(paint, vec3(1.0), smoothstep(0.7, 0.95, glow) * 0.8);
}
