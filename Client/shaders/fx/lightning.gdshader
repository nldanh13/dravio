shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, blend_premul_alpha, shadows_disabled;
#include "fx_common.gdshaderinc"
// Tia sét giáng từ trên xuống, có nhánh.
void fragment() {
	vec2 p = UV * 2.0 - 1.0;
	float h = 1.0 - UV.y;
	float body = 0.0;
	float hot = 0.0;
	float beat = floor(t * 7.0) + seed * 30.0;
	float path = (noise(vec2(h * 5.0, beat)) - 0.5) * 0.9 * h + zigzag(h * 3.5 + beat) * 0.07;
	float main_line = abs(p.x - path);
	float split = 0.62;
	float branch_path = path + (split - h) * 0.9 * sign(hash(vec2(beat, 3.0)) - 0.5) + zigzag(h * 6.0 + beat) * 0.05;
	float branch = abs(p.x - branch_path) + step(split, h) + step(h, 0.22);
	float flash = smoothstep(1.0, 0.35, t) * smoothstep(1.0, 0.7, h) * smoothstep(0.0, 0.05 + 0.15 * p.x * p.x, h);
	body = (smoothstep(0.13, 0.02, main_line) + 0.3 * smoothstep(0.45, 0.0, main_line) + 0.8 * smoothstep(0.07, 0.01, branch)) * flash;
	body += smoothstep(0.55, 0.0, length(vec2(p.x, h * 2.2))) * flash;
	hot = max(smoothstep(0.07, 0.0, main_line), max(smoothstep(0.04, 0.0, branch), smoothstep(0.35, 0.0, length(vec2(p.x, h * 2.2)))));
	body = clamp(body, 0.0, 1.0) * color.a;
	hot = clamp(hot, 0.0, 1.0);
	// Màu đã nhân độ đục: phần nóng cộng thêm ánh sáng, phần còn lại che nền như thường.
	ALBEDO = mix(color.rgb, core.rgb, hot) * body;
	ALPHA = body * (1.0 - hot * 0.6);
}
