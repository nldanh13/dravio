shader_type spatial;
// Shader Stylized Hand-Painted cho Wings to Light (Godot 4.8 Compatibility / GLES3).
// Đặt tại: res://assets/shaders/dragon_hand_painted.gdshader
// Tối ưu cho mobile Android: Half-Lambert bóng ấm + Fresnel Rim Light + Emission mask + Hit Flash.

render_mode cull_back, depth_draw_opaque, diffuse_lambert, specular_disabled;

group_uniforms Base_Texture;
uniform sampler2D albedo_tex : source_color, filter_linear_mipmap, repeat_disable;
uniform vec4 albedo_tint : source_color = vec4(1.0, 1.0, 1.0, 1.0);

group_uniforms HandPainted_Shading;
// Màu bóng đổ ấm (nâu/tím ấm thay vì đen xám bệt) giữ chất vẽ tay.
uniform vec4 shadow_tint : source_color = vec4(0.52, 0.42, 0.40, 1.0);
// Độ ôm sáng quanh khối tròn (0.5 = Half-Lambert chuẩn).
uniform float wrap_amount : hint_range(0.0, 1.0) = 0.55;
// Độ mềm của ranh giới sáng - tối (lớn = mượt painterly, nhỏ = sắc toon).
uniform float shadow_softness : hint_range(0.05, 0.9) = 0.40;
// Độ nâng sáng tối thiểu để texture vẽ tay không bị chìm trong cảnh tối.
uniform float ambient_boost : hint_range(0.0, 0.4) = 0.12;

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
// Dùng cho rồng có chi tiết phát sáng (DRG_008 Sấm, DRG_013 Núi Lửa, DRG_030 Vực Sâu).
uniform sampler2D emission_tex : source_color, hint_default_black, filter_linear_mipmap, repeat_disable;
uniform float emission_strength : hint_range(0.0, 4.0) = 1.2;
// Tween tham số này từ 1.0 -> 0.0 khi rồng trúng đòn trong battle_actor.gd.
uniform float hit_flash : hint_range(0.0, 1.0) = 0.0;

void fragment() {
	vec4 base_sample = texture(albedo_tex, UV) * albedo_tint;
	vec3 col = mix(base_sample.rgb, vec3(1.0), hit_flash * 0.72);
	ALBEDO = col;

	vec3 glow = texture(emission_tex, UV).rgb * emission_strength;
	EMISSION = glow + (col * ambient_boost) + vec3(hit_flash * 0.42);
	if (rarity_rim > 0.0) {
		EMISSION += rarity_light.rgb * rarity_rim * pow(1.0 - clamp(dot(NORMAL, VIEW), 0.0, 1.0), 2.0);
	}
}

void light() {
	// Half-Lambert wrap lighting: ôm mềm quanh khối rồng, rất nhẹ trên GLES3.
	float ndl = dot(NORMAL, LIGHT);
	float wrapped = clamp((ndl + wrap_amount) / (1.0 + wrap_amount), 0.0, 1.0);
	float half_soft = shadow_softness * 0.5;
	float lit = smoothstep(0.5 - half_soft, 0.5 + half_soft, wrapped) * ATTENUATION;

	// Pha bóng ấm thay vì nhân về 0 (đen kịt).
	vec3 shade = mix(shadow_tint.rgb, vec3(1.0), lit);
	vec3 light_energy = LIGHT_COLOR / PI;
	DIFFUSE_LIGHT += shade * light_energy;

	// Fresnel Rim Light tách silhouette rồng khỏi nền đảo và sàn đấu.
	float fresnel = pow(1.0 - clamp(dot(NORMAL, VIEW), 0.0, 1.0), rim_power);
	float rim_mask = mix(1.0, lit, rim_light_mask);
	DIFFUSE_LIGHT += rim_color.rgb * (fresnel * rim_strength * rim_mask) * light_energy;
}
