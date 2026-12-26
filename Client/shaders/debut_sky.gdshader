shader_type canvas_item;
// Phông trời của cảnh ra mắt loài mới: ba mảng màu phẳng quanh rồng, tia sáng xoay chậm và một vòng sóng lan ra lúc vỏ vỡ.
// Cả màn chỉ một lượt vẽ, không đọc ảnh, để máy tầm trung vẫn mượt.
uniform vec4 deep : source_color;
uniform vec4 body : source_color;
uniform vec4 bright : source_color;
// Đĩa sáng ngay sau lưng rồng.
uniform vec4 disc : source_color;
// Tia thứ hai mang màu bậc hiếm; bậc thường thì trùng màu nguyên tố.
uniform vec4 second : source_color;
uniform vec2 extent = vec2(1280.0, 720.0);
uniform vec2 heart = vec2(640.0, 360.0);
uniform float turn = 0.0;
// 0 là trời tối lúc chờ, 1 là lúc rồng đã ra mắt.
uniform float lit = 0.0;
// Bán kính vòng sóng tính bằng điểm giao diện, 0 là không có.
uniform float wave = 0.0;
uniform float wave_width = 0.0;
uniform float flash = 0.0;

void fragment() {
	vec2 at = UV * extent - heart;
	float far = length(at);
	float edge = 1.5 * fwidth(far);
	float glow = mix(150.0, 330.0, lit);
	vec3 paint = mix(deep.rgb, body.rgb, 0.16 + 0.12 * lit);
	paint = mix(deep.rgb, paint, 1.0 - smoothstep(glow * 2.0 - edge, glow * 2.0 + edge, far) * 0.7);

	float angle = atan(at.y, at.x);
	float fan = abs(fract((angle + turn) * 14.0 / TAU) - 0.5) * 2.0;
	float soft = clamp(14.0 / max(far, 1.0), 0.01, 0.5);
	float ray = smoothstep(0.52 - soft, 0.52 + soft, fan);
	float other = step(0.5, fract((angle + turn) * 7.0 / TAU + 0.25));
	vec3 beam = mix(body.rgb, second.rgb, other * 0.6);
	paint = mix(paint, beam, ray * lit * 0.6 * (1.0 - smoothstep(glow, glow * 2.9, far)));

	paint = mix(paint, mix(deep.rgb, body.rgb, 0.45 + 0.4 * lit), 1.0 - smoothstep(glow - edge, glow + edge, far));
	paint = mix(paint, mix(body.rgb, disc.rgb, 0.3 + 0.7 * lit), 1.0 - smoothstep(glow * 0.72 - edge, glow * 0.72 + edge, far));

	float ring = 1.0 - smoothstep(wave_width - edge, wave_width + edge, abs(far - wave));
	paint = mix(paint, bright.rgb, ring * step(1.0, wave_width));
	COLOR = vec4(mix(paint, mix(bright.rgb, vec3(1.0), 0.5), flash), COLOR.a);
}
