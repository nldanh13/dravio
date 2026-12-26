shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, blend_premul_alpha, shadows_disabled;
#include "fx_common.gdshaderinc"
#include "fx_matte.gdshaderinc"
// Tiếng gầm: bốn làn cong nối nhau lan từ miệng (UV.x = 0), dày ở giữa, nhọn hai đầu, càng xa càng rộng và mảnh.
void fragment() {
	// Đơn vị là nửa bề cao tấm; tấm dài gấp đôi bề cao.
	vec2 p = vec2(UV.x * 4.0, 1.0 - UV.y * 2.0);
	float deep = -1.0;
	for (int i = 0; i < 4; i++) {
		float at = clamp((t - float(i) * 0.13) * 1.75, 0.0, 1.0);
		float far = 0.2 + 3.4 * at;
		float tall = mix(0.12, 0.85, at);
		// Cung tròn thoải: càng ra rìa càng lùi về sau.
		float side = p.y / tall;
		float wide = 0.13 * sqrt(max(0.0, 1.0 - side * side)) * smoothstep(0.0, 0.08, at) * smoothstep(1.0, 0.55, at);
		wide *= 0.8 + 0.4 * noise(vec2(p.y * 6.0, float(i) + t * 9.0));
		float here = (wide - abs(p.x - far + side * side * tall * 0.55)) * 5.0;
		deep = max(deep, abs(side) < 1.0 && at > 0.0 ? here : -1.0);
	}
	float body = cut(deep, 0.0) * 0.9 * color.a;
	ALBEDO = matte(deep * 1.6 + 0.3, deep) * body;
	ALPHA = body;
}
