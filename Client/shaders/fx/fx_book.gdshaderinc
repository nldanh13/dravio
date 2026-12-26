// Khói lửa nướng sẵn (tools/art/bake_fx.py): ảnh nhiều khung, R là độ đục, G là nhiệt, B là ánh sáng hắt.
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

// Khung thứ [frame]. Không trộn hai khung: khói có mép rõ, trộn sẽ thành bóng ma.
vec4 book_at(vec2 uv, vec2 grid, float frame) {
	return leaf_of(uv, grid, floor(clamp(frame, 0.0, grid.x * grid.y - 1.0)));
}

// Từ khói tối, qua màu nguyên tố, tới lõi sáng.
vec3 burn(float hot, float light) {
	// Hai bậc sáng tối rõ như tranh vẽ, giữa hai bậc chuyển mềm.
	float lit = mix(light, smoothstep(0.5, 0.78, light), 0.6);
	vec3 paint = mix(smoke.rgb * mix(color.rgb, vec3(1.0), 0.35) * 0.8, smoke.rgb * 1.12, lit);
	float glow = hot * mix(0.45, 0.94, heat);
	// Thứ nguội (băng, đất, nước) thì khối nổi nhờ mặt hứng sáng, không nhờ tự sáng.
	vec3 bright = mix(mix(color.rgb * 0.72, mix(smoke.rgb, core.rgb, 0.5), lit * 0.85), color.rgb * (0.78 + 0.45 * lit), smoothstep(0.4, 0.9, heat));
	paint = mix(paint, bright, smoothstep(0.08, 0.4, glow));
	paint = mix(paint, core.rgb, smoothstep(0.45, 0.86, glow) * mix(0.8, 1.0, lit));
	return mix(paint, vec3(1.0), smoothstep(0.88, 1.0, glow) * 0.8);
}
