shader_type spatial;
// Đom đóm: mỗi con một ô vuông quay về máy ảnh, tự bay lượn và nhấp nháy theo số riêng của nó. Chạy hết trên GPU.
render_mode unshaded, blend_add, shadows_disabled, depth_draw_never;

uniform vec3 tint : source_color = vec3(1.0, 0.92, 0.5);
uniform float strength = 0.0;
uniform float motion = 1.0;

varying float glow;

void vertex() {
	float own = INSTANCE_CUSTOM.x * 6.283;
	float time = TIME * motion;
	vec3 drift = vec3(sin(time * 0.31 + own), 0.35 * sin(time * 0.7 + own * 3.0), cos(time * 0.27 + own * 2.0)) * 1.3;
	vec4 middle = VIEW_MATRIX * (MODEL_MATRIX * vec4(0.0, 0.0, 0.0, 1.0) + vec4(drift, 0.0));
	POSITION = PROJECTION_MATRIX * (middle + vec4(VERTEX.xy, 0.0, 0.0));
	glow = mix(0.7, smoothstep(-0.3, 0.9, sin(time * 1.6 + own * 5.0)), motion);
}

void fragment() {
	float soft = max(0.0, 1.0 - length(UV - 0.5) * 2.0);
	ALBEDO = tint;
	ALPHA = (soft * soft * 0.5 + smoothstep(0.62, 0.9, soft)) * glow * strength;
}
