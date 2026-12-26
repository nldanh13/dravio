shader_type spatial;
render_mode unshaded, blend_add, depth_draw_never, shadows_disabled, cull_back;
// Lớp phủ làm phần phát sáng đã vẽ sẵn trên da (dung nham, vân sét, đốm biển sâu) thở nhẹ. Nhịp thở tính theo đỉnh; mỗi điểm ảnh chỉ đọc ảnh da một lần.
uniform sampler2D albedo_texture : source_color, filter_linear_mipmap;
uniform vec4 glow : source_color = vec4(1.0, 0.35, 0.05, 1.0);
// Phần da nào sáng: trọng số ba kênh màu (tuyến tính) và ngưỡng bắt đầu, sáng hết.
uniform vec3 pick = vec3(1.0, 0.0, -1.0);
uniform float from = 0.4;
uniform float full = 0.6;
uniform float power = 0.3;
uniform float speed = 1.0;
uniform float seed = 0.0;

varying float breath;

void vertex() {
	breath = (0.5 + 0.5 * sin((TIME * speed + seed) * 1.5 + VERTEX.z * 3.0 + VERTEX.y * 2.0)) * power;
}

void fragment() {
	ALBEDO = glow.rgb * smoothstep(from, full, dot(texture(albedo_texture, UV).rgb, pick)) * breath;
}
