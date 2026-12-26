// Hình khối nướng sẵn (tools/art/bake_fx.py): ảnh nhiều khung, R là có khối, G là độ sáng từng mặt, B là cạnh sắc.
uniform sampler2D book : filter_linear, repeat_disable;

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
