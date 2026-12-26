group_uniforms Base_Texture;
uniform sampler2D albedo_tex : source_color, filter_linear_mipmap, repeat_disable;
uniform sampler2D orm_tex : hint_default_white, filter_linear_mipmap, repeat_disable;
uniform bool vertex_paint = false;
// Hai ô mắt trong ảnh màu: tâm và bán kính theo UV. Bán kính 0 là loài không có ô riêng.
uniform vec3 eye_left = vec3(0.0);
uniform vec3 eye_right = vec3(0.0);
// Hướng liếc của từng con, mỗi trục từ -1 đến 1: x sang phải của người xem, y lên trên.
instance uniform vec2 gaze = vec2(0.0);
// Hơi trong lồng ngực: 0 là dáng nghỉ, 1 là hít căng, âm là hóp lại. CUSTOM0.x là mỗi đỉnh nở ra bao nhiêu mét.
instance uniform float breath = 0.0;
uniform vec4 albedo_tint : source_color = vec4(1.0, 1.0, 1.0, 1.0);

group_uniforms HandPainted_Shading;
// Hắt sáng lạnh dưới tán lá và nắng ấm trên lưng.
uniform vec4 shadow_tint : source_color = vec4(0.36, 0.49, 0.72, 1.0);
uniform vec4 sun_tint : source_color = vec4(1.0, 0.96, 0.85, 1.0);
// Độ ôm sáng quanh khối tròn (0.5 = Half-Lambert chuẩn).
uniform float wrap_amount : hint_range(0.0, 1.0) = 0.55;
// Độ mềm của ranh giới sáng - tối (lớn = mượt painterly, nhỏ = sắc toon).
uniform float shadow_softness : hint_range(0.05, 0.9) = 0.40;

group_uniforms Rim_Light;
uniform vec4 rim_color : source_color = vec4(1.0, 0.95, 0.82, 1.0);
uniform float rim_strength : hint_range(0.0, 1.5) = 0.35;
uniform float rim_power : hint_range(1.0, 8.0) = 3.2;
// 1.0 = chỉ sáng viền phía có đèn; 0.0 = sáng viền đều 360 độ.
uniform float rim_light_mask : hint_range(0.0, 1.0) = 0.65;
// Cùng tham số với dragon_genes.gdshaderinc để giữ viền theo bậc hiếm khi dùng da vẽ tay.
uniform vec4 rarity_light : source_color = vec4(1.0);
uniform float rarity_rim = 0.0;

group_uniforms VFX_And_Emission;
// Chỉ thêm mask khi vật liệu đặc biệt được duyệt.
uniform sampler2D emission_tex : source_color, hint_default_black, filter_linear_mipmap, repeat_disable;
uniform float emission_strength : hint_range(0.0, 4.0) = 0.0;
// Tween tham số này từ 1.0 -> 0.0 khi rồng trúng đòn trong battle_actor.gd.
uniform float hit_flash : hint_range(0.0, 1.0) = 0.0;

#ifdef WITH_GENES
group_uniforms Genes;
#include "res://shaders/dragon_traits.gdshaderinc"

vec3 to_srgb(vec3 c) {
	return mix(1.055 * pow(c, vec3(1.0 / 2.4)) - 0.055, c * 12.92, lessThan(c, vec3(0.0031308)));
}
#endif

varying float wet_eye;

// Dời tròng mắt trong ô mà giữ yên đường viền, nên mắt liếc được không cần thêm xương hay lưới.
vec2 look(vec2 at, vec3 tile) {
	vec2 from_middle = (at - tile.xy) / max(tile.z, 0.0001);
	float inside = max(1.0 - dot(from_middle, from_middle), 0.0);
	return at - vec2(gaze.x * 0.3, -gaze.y * 0.2) * inside * tile.z;
}

// Da ngực và bụng nở theo hơi thở. Không kéo giãn xương, nên cổ, chân và cánh giữ nguyên cỡ.
void vertex() {
	VERTEX += NORMAL * (CUSTOM0.x * breath);
}

void fragment() {
	// Hai ô rời nhau, nên mỗi điểm chỉ bị nhiều nhất một ô dời.
	vec3 paint = vertex_paint ? COLOR.rgb : texture(albedo_tex, look(look(UV, eye_left), eye_right)).rgb;
	// Màu đỉnh gốc dùng alpha 0,25 ở tròng mắt.
	float vertex_finish = abs(COLOR.a - 0.25) < 0.05 ? 0.15 : 0.94;
	vec2 surface = vertex_paint ? vec2(1.0, vertex_finish) : texture(orm_tex, UV).rg;
	// Khoang miệng đắp thêm (tools/models/dragon_face.gd): UV.x từ 1 là họng, từ 2 là lưỡi, không ăn theo ảnh da và gen.
	float mouth = vertex_paint ? 0.0 : step(1.001, UV.x);
	surface = mix(surface, vec2(1.0, 0.62), mouth);
	// R giữ độ sâu ở kẽ, G tách tròng mắt khỏi mi khép và các mặt lì.
	wet_eye = 1.0 - smoothstep(0.20, 0.48, surface.g);
	ROUGHNESS = surface.g;
	SPECULAR = 0.0;
	AO = surface.r;
#ifdef WITH_GENES
	// Ảnh màu dùng UV, họa tiết dùng UV2. Lưới màu đỉnh lưu họa tiết ngay ở UV.
	vec3 srgb = OUTPUT_IS_SRGB ? paint : to_srgb(paint);
	srgb = gene_color(srgb, COLOR.a, vertex_paint ? UV : UV2, !vertex_paint);
	paint = OUTPUT_IS_SRGB ? srgb : to_linear(srgb);
#endif
	paint = mix(paint, mix(vec3(0.115, 0.020, 0.026), vec3(0.58, 0.150, 0.150), step(2.0, UV.x)), mouth);
	ALBEDO = mix(paint * albedo_tint.rgb, vec3(1.0), hit_flash * 0.72);

	EMISSION = vec3(hit_flash * 0.42);
#ifdef WITH_GENES
	EMISSION += gene_glow(NORMAL, VIEW, TIME);
#endif
	if (emission_strength > 0.0) {
		EMISSION += texture(emission_tex, UV).rgb * emission_strength;
	}
	if (rarity_rim > 0.0) {
		EMISSION += rarity_light.rgb * rarity_rim * pow(1.0 - clamp(dot(NORMAL, VIEW), 0.0, 1.0), 2.0);
	}
}

void light() {
	float ndl = dot(NORMAL, LIGHT);
	float wrapped = clamp((ndl + wrap_amount) / (1.0 + wrap_amount), 0.0, 1.0);
	float half_soft = shadow_softness * 0.5;
	float lit = smoothstep(0.5 - half_soft, 0.5 + half_soft, wrapped) * ATTENUATION;
	vec3 energy = LIGHT_COLOR / PI;
	vec3 shade = mix(shadow_tint.rgb, sun_tint.rgb, lit);
	float view_edge = 1.0 - clamp(dot(NORMAL, VIEW), 0.0, 1.0);
	float fresnel = pow(view_edge, rim_power);
	float rim_mask = mix(1.0, lit, rim_light_mask);
	// Tán xạ giả ở mép mỏng ngược nắng, không tự phát sáng trong tối.
	float back = max(0.0, -ndl) * view_edge * view_edge * ATTENUATION;
	vec3 scatter = vec3(0.15, 0.075, 0.025) * back * (1.0 - wet_eye);
	DIFFUSE_LIGHT += (shade + scatter + rim_color.rgb * fresnel * rim_strength * rim_mask) * energy;

	if (wet_eye > 0.0 && ndl > 0.0) {
		float glint = pow(max(dot(normalize(LIGHT + VIEW), NORMAL), 0.0), 80.0);
		SPECULAR_LIGHT += energy * (glint * wet_eye * ATTENUATION * 0.86);
	}
}
