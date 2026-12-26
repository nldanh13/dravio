shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, blend_premul_alpha, shadows_disabled;
#include "fx_common.gdshaderinc"
// Nước bắn: vành nước mỏng loe ra, mép gợn, giọt văng quanh rồi rơi.
void fragment() {
	// Tấm rộng 1,7 mà h chỉ chạy 0 đến 1 trên bề cao 2, nên quy cả hai về cùng một đơn vị.
	vec2 q = vec2((UV.x * 2.0 - 1.0) * 0.425, 1.0 - UV.y);
	float up = sin(pow(t, 0.6) * PI);
	float open = 0.2 + 0.12 * ease_out(t);
	float side = q.x / (open + q.y * 0.35);
	float lip = up * (0.24 + 0.1 * side * side + 0.05 * sin(side * 6.0 + seed * 6.0) + 0.035 * sin(side * 13.0 - seed * 9.0 + t * 5.0));
	float sheet = smoothstep(0.0, 0.012, lip - q.y) * smoothstep(1.0, 0.86, abs(side));
	float rim = smoothstep(0.045, 0.012, lip - q.y);
	float folds = 0.5 + 0.5 * sin(side * 17.0 + seed * 6.0);
	float body = sheet * mix(0.38 + 0.18 * folds, 0.9, rim);
	float hot = sheet * max(rim * 0.8, folds * folds * 0.35);
	for (int i = 0; i < 9; i++) {
		float own = float(i);
		float luck = hash(vec2(own, floor(seed * 40.0)));
		float way = (own - 4.0) * 0.08 + (luck - 0.5) * 0.06;
		vec2 at = vec2(way * (0.75 + 0.35 * t), 0.12 + (1.7 + luck * 0.9) * t - 2.9 * t * t);
		float bead = smoothstep(0.0, 0.01, 0.014 + 0.026 * fract(luck * 7.0) - length(q - at)) * smoothstep(0.05, 0.15, t);
		body = max(body, bead * 0.85);
		hot = max(hot, bead * smoothstep(0.03, 0.0, length(q - at - vec2(-0.006, 0.01))) * 0.8);
	}
	body = clamp(body, 0.0, 1.0) * smoothstep(1.0, 0.75, t) * smoothstep(0.0, 0.05, q.y) * color.a;
	// Màu đã nhân độ đục: phần nóng cộng thêm ánh sáng, phần còn lại che nền như thường.
	ALBEDO = mix(color.rgb, core.rgb, hot) * body;
	ALPHA = body * (1.0 - hot * 0.25);
}
