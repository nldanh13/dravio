// Chất đất sét: màu chia mảng phẳng, cạnh gọn vừa một điểm ảnh, viền sẫm mỏng như nét vẽ.
// Núm chỉnh theo phong cách, khai trong FxLibrary.KNOBS.
uniform float outline = 0.045;
uniform float shine = 0.0;

float cut(float value, float at) {
	float soft = clamp(fwidth(value), 0.004, 0.12);
	return smoothstep(at - soft, at + soft, value);
}

// [tone]: 0 là mảng tối, 1 là lõi sáng. [deep]: ở trong mép bao nhiêu, để kẻ viền.
vec3 matte(float tone, float deep) {
	tone += shine;
	vec3 paint = mix(color.rgb * 0.78, color.rgb, cut(tone, 0.16));
	paint = mix(paint, mix(color.rgb, core.rgb, 0.5), cut(tone, 0.4));
	paint = mix(paint, core.rgb, cut(tone, 0.66));
	return mix(color.rgb * 0.66, paint, cut(deep, outline));
}
