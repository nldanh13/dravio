shader_type canvas_item;
// Khung chân dung của rồng hiếm: một vệt sáng lướt chéo qua mỗi vài giây.
uniform float every = 8.0;
uniform vec4 light : source_color = vec4(1.0);

void fragment() {
	float at = mod(TIME, every) / 1.1;
	float band = 1.0 - smoothstep(0.0, 0.16, abs(UV.x * 0.7 + UV.y * 0.3 - at * 1.5 + 0.2));
	COLOR.rgb = mix(COLOR.rgb, light.rgb, band * 0.65);
}
