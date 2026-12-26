shader_type spatial;
// Một mặt vẽ cho bóng thân và các bàn chân. Đỉnh đã đi theo xương khi vào vertex().
render_mode unshaded, cull_disabled, blend_mix, depth_draw_never, shadows_disabled, fog_disabled;

uniform vec2 fade_range = vec2(52.0, 66.0);

varying float opacity;

void vertex() {
	float lift = max(VERTEX.y, 0.0);
	float paw = COLOR.r;
	opacity = mix(0.36, 0.64, paw) * (1.0 - smoothstep(0.008, mix(0.72, 0.13, paw), lift));
	opacity *= 1.0 - smoothstep(fade_range.x, fade_range.y, length(MODELVIEW_MATRIX[3].xyz));
	VERTEX.y = 0.009;
}

void fragment() {
	vec2 p = 2.0 * UV - 1.0;
	float fade = max(0.0, 1.0 - dot(p, p));
	ALBEDO = vec3(0.033, 0.046, 0.085);
	ALPHA = opacity * fade * fade;
}
