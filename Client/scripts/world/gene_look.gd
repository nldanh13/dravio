class_name GeneLook
extends RefCounted
## Gen ngoại hình hiện trên thân rồng (species_phenotypes.json): màu da và bụng, màu mắt, hoa văn, vảy, sừng, chót đuôi, ánh sáng.
## Chỉ vẽ gen người chơi đã biết; gen chưa biết và gen thường giữ hình gốc của loài. Chỉ để nhìn, không đổi cỡ thân hay sức mạnh.

const SHADER: Shader = preload("res://shaders/dragon_genes.gdshader")
const HAND_PAINTED: Shader = preload("res://assets/shaders/dragon_hand_genes.gdshader")
## Cho model của họa sĩ, có ảnh màu.
const PAINTED: Shader = preload("res://shaders/dragon_genes_painted.gdshader")
const PLAIN: Array[String] = ["", "standard", "palette_a"]
const BOTH: String = "palette_a+palette_b"
const GENES: Array[String] = ["base_color", "secondary_color", "eye_color", "pattern_a", "pattern_b", "scale_a", "scale_b", "horn", "tail", "vfx"]


## Khác nhau khi và chỉ khi hình vẽ ra khác nhau; rỗng là hình gốc của loài.
static func key(genes: Dictionary[String, String]) -> String:
	var shown: PackedStringArray = []
	for gene: String in GENES:
		if _differs(genes, gene):
			shown.append(gene + "=" + genes[gene])
	return ",".join(shown)


## Trả về vật liệu riêng của con rồng này, hoặc null khi bề mặt da vẫn như gốc.
static func dress(skeleton: Skeleton3D, body: MeshInstance3D, species_id: String,
		genes: Dictionary[String, String], paint: ShaderMaterial = null) -> ShaderMaterial:
	var look: Dictionary = Catalog.p1().phenotypes[species_id]
	if _differs(genes, "horn"):
		var length: float = look["horn"]
		skeleton.set_bone_pose_scale(skeleton.find_bone("horns"), Vector3(lerpf(1.0, length, 0.4), length, lerpf(1.0, length, 0.4)))
	if _differs(genes, "tail"):
		skeleton.set_bone_pose_scale(skeleton.find_bone("tip"), Vector3.ONE * (look["tail"] as float))
	if not GENES.any(func(gene: String) -> bool: return gene != "horn" and gene != "tail" and _differs(genes, gene)):
		return null
	var skin: ShaderMaterial
	if paint != null:
		# Giữ ảnh màu, độ nhám và ánh sáng của loài. Mỗi cá thể có màu gen riêng.
		skin = paint.duplicate()
		skin.shader = HAND_PAINTED
	else:
		skin = skin_of(body)
	var back: Color = body.get_meta("skin")
	var belly: Color = body.get_meta("belly")
	_paint(skin, &"skin", back, look["base"], genes.get("base_color", ""), look["base_share"])
	_paint(skin, &"belly", belly, look["second"], genes.get("secondary_color", ""), look["second_share"])
	if _differs(genes, "eye_color"):
		skin.set_shader_parameter(&"eye", Color(look["eye"] as String))
	var marks: Color = _against(back, _moved(back, look["base"]))
	skin.set_shader_parameter(&"mark_color", marks)
	skin.set_shader_parameter(&"motif", look["motif"])
	skin.set_shader_parameter(&"flanks", look["flanks"] if _differs(genes, "pattern_a") else 0.0)
	skin.set_shader_parameter(&"ends", look["ends"] if _differs(genes, "pattern_b") else 0.0)
	skin.set_shader_parameter(&"relief", 1.0 if _differs(genes, "scale_a") else 0.0)
	skin.set_shader_parameter(&"edge_color", Color(look["edge"] as String))
	skin.set_shader_parameter(&"edge", look["edge_width"] if _differs(genes, "scale_b") else 0.0)
	skin.set_shader_parameter(&"glow_color", Color(look["glow"] as String))
	skin.set_shader_parameter(&"glow", look["glow_power"] if _differs(genes, "vfx") else 0.0)
	body.material_override = skin
	return skin


## Da vẽ bằng shader mà vẫn giống hệt vật liệu gốc, để thêm gen hay ánh sáng lên trên.
static func skin_of(body: MeshInstance3D) -> ShaderMaterial:
	var plain: StandardMaterial3D = body.material_override
	var skin: ShaderMaterial = ShaderMaterial.new()
	skin.shader = SHADER
	if plain.rim_enabled:
		skin.shader = PAINTED
		skin.set_shader_parameter(&"albedo_texture", plain.albedo_texture)
		skin.set_shader_parameter(&"roughness_texture", plain.roughness_texture)
		skin.set_shader_parameter(&"roughness", plain.roughness)
		skin.set_shader_parameter(&"rim_light", plain.rim)
		skin.set_shader_parameter(&"rim_tint", plain.rim_tint)
	# Rồng đã tiến hóa ngả màu cả thân; giữ nguyên sắc ngả ấy.
	skin.set_shader_parameter(&"tint", plain.albedo_color)
	return skin


static func _differs(genes: Dictionary[String, String], gene: String) -> bool:
	return not PLAIN.has(genes.get(gene, ""))


## Model tô theo chân dung nên màu gốc khác mã màu trong dữ liệu: chỉ dời màu gốc theo đúng khoảng từ bảng A sang bảng B.
static func _moved(from: Color, palettes: Array) -> Color:
	var a: Color = Color(palettes[0] as String)
	var b: Color = Color(palettes[1] as String)
	return Color(clampf(from.r + b.r - a.r, 0.08, 1), clampf(from.g + b.g - a.g, 0.08, 1), clampf(from.b + b.b - a.b, 0.08, 1))


## Bảng B phủ cả vùng, hoặc một phần khi hai bảng cùng hiện.
static func _paint(skin: ShaderMaterial, area: String, from: Color, palettes: Array, allele: String, share: float) -> void:
	var to: Color = _moved(from, palettes)
	skin.set_shader_parameter(area + "_from", Vector3(maxf(from.r, 0.08), maxf(from.g, 0.08), maxf(from.b, 0.08)))
	skin.set_shader_parameter(area + "_to", Vector3(to.r, to.g, to.b))
	skin.set_shader_parameter(area + "_share", 0.0 if PLAIN.has(allele) else (share if allele == BOTH else 1.0))


## Màu hoa văn phải đọc được trên da: quá gần thì đẩy sáng hoặc tối thêm.
static func _against(skin: Color, mark: Color) -> Color:
	var gap: float = mark.get_luminance() - skin.get_luminance()
	if absf(gap) > 0.2:
		return mark
	return mark.lightened(0.4) if skin.get_luminance() < 0.5 else mark.darkened(0.35)
