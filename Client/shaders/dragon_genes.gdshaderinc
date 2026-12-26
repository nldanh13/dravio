// Phần chung của da rồng theo gen. PAINTED: model của họa sĩ có ảnh màu, UV là chỗ trên ảnh, chỗ trên thân ở UV2.
uniform vec4 tint : source_color = vec4(1.0);
#include "dragon_traits.gdshaderinc"
// Viền sáng của rồng hiếm, xem rarity_glow.gd.
uniform vec4 rarity_light : source_color = vec4(1.0);
uniform float rarity_rim = 0.0;

#ifdef PAINTED
// Không gắn source_color: tính trên số sRGB như màu đỉnh.
uniform sampler2D albedo_texture : repeat_enable, filter_linear_mipmap, hint_default_white;
uniform sampler2D roughness_texture : repeat_enable, filter_linear_mipmap, hint_default_white;
uniform float roughness = 1.0;
uniform float rim_light = 0.0;
uniform float rim_tint = 0.0;
#endif

void fragment() {
#ifdef PAINTED
	vec3 color = gene_color(COLOR.rgb * texture(albedo_texture, UV).rgb, COLOR.a, UV2, true);
#else
	vec3 color = gene_color(COLOR.rgb, COLOR.a, UV, false);
#endif
	// Giống StandardMaterial3D với màu đỉnh sRGB: bộ dựng Compatibility tính thẳng trên sRGB.
	ALBEDO = (OUTPUT_IS_SRGB ? color : to_linear(color)) * tint.rgb;
#ifdef PAINTED
	ROUGHNESS = roughness * texture(roughness_texture, UV).g;
	RIM = rim_light;
	RIM_TINT = rim_tint;
#else
	ROUGHNESS = 1.0;
#endif
	EMISSION = gene_glow(NORMAL, VIEW, TIME);
	if (rarity_rim > 0.0) {
		EMISSION += rarity_light.rgb * rarity_rim * pow(1.0 - clamp(dot(NORMAL, VIEW), 0.0, 1.0), 2.0);
	}
}
