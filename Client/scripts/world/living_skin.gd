class_name LivingSkin
extends RefCounted
## Phần phát sáng vẽ sẵn trên da của vài loài được làm thở nhẹ: dung nham, vân sét, đốm biển sâu.
## Lớp này vẽ thân rồng thêm một lần, nên mức đồ họa thấp thì bỏ.

const SHADER: Shader = preload("res://shaders/living_skin.gdshader")
const LOOKS: Dictionary[String, Dictionary] = {
	"DRG_008": {"glow": Color("ffc94a"), "pick": Vector3(0, 1, -1), "from": 0.42, "full": 0.6, "power": 0.4},
	"DRG_013": {"glow": Color("ff7a1e"), "pick": Vector3(1, 0, -1), "from": 0.35, "full": 0.7, "power": 0.55},
	"DRG_030": {"glow": Color("49e6e0"), "pick": Vector3(-1.5, 1, 0), "from": 0.4, "full": 0.65, "power": 0.35},
}
## Con non sáng yếu, lớn lên rực dần.
const STRENGTH: PackedFloat32Array = [0.45, 0.75, 1.0]


static func dress(body: MeshInstance3D, species_id: String, age: DragonState.Age) -> ShaderMaterial:
	if not LOOKS.has(species_id) or PaceKeeper.level(Settings.quality, PaceKeeper.memory()) == PaceKeeper.LOW:
		return null
	var look: Dictionary = LOOKS[species_id]
	var paint: ShaderMaterial = ShaderMaterial.new()
	paint.shader = SHADER
	for key: String in look:
		paint.set_shader_parameter(key, look[key])
	paint.set_shader_parameter(&"power", (look["power"] as float) * STRENGTH[age])
	paint.set_shader_parameter(&"albedo_texture", (body.material_override as StandardMaterial3D).albedo_texture)
	paint.set_shader_parameter(&"seed", randf() * 10.0)
	body.material_overlay = paint
	return paint
