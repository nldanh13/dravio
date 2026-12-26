class_name LivingSkin
extends RefCounted
## Phần phát sáng vẽ sẵn trên da của vài loài được làm cho sống: dung nham thở, vân sét chạy, đốm biển sâu lập lòe.

const SHADER: Shader = preload("res://shaders/living_skin.gdshader")
const LOOKS: Dictionary[String, Dictionary] = {
	"DRG_006": {"glow": Color("ff7a24"), "power": 0.0},
	"DRG_008": {"glow": Color("ffc94a"), "hue": 0.14, "width": 0.028, "vivid": 0.6, "bright": 0.75, "flash": 1.0, "power": 1.3},
	"DRG_013": {"glow": Color("ff8a1e"), "hue": 0.035, "width": 0.06, "vivid": 0.72, "bright": 0.62, "flash": 0.0, "power": 1.3},
	"DRG_030": {"glow": Color("49e6e0"), "hue": 0.49, "width": 0.05, "vivid": 0.5, "bright": 0.62, "flash": 0.0, "power": 0.7},
}
## Con non sáng yếu, lớn lên rực dần.
const STRENGTH: PackedFloat32Array = [0.45, 0.75, 1.0]


static func dress(body: MeshInstance3D, species_id: String, age: DragonState.Age) -> ShaderMaterial:
	if not LOOKS.has(species_id):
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
