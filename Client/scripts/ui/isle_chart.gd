class_name IsleChart
extends SubViewport
## Biển và các đảo của một bản đồ, dựng một lần bằng shader rồi dùng như ảnh tĩnh nên không tốn GPU mỗi khung hình.

const DEEP: Color = Color("2f9fcb")
const LAGOON: Color = Color("45c0d2")
const SHALLOW: Color = Color("9fe3d6")
const SAND: Color = Color("f7e2b4")
const FOAM: Color = Color("fbfffb")
const MOST: int = 64
## Ảnh không rộng quá chừng này, để máy yếu mở bản đồ lớn không khựng.
const WIDEST: float = 1600.0

var _paper: ColorRect = ColorRect.new()


func _init() -> void:
	disable_3d = true
	render_target_update_mode = SubViewport.UPDATE_DISABLED
	var ink: ShaderMaterial = ShaderMaterial.new()
	ink.shader = load("res://shaders/isles.gdshader")
	for part: Array in [["deep", DEEP], ["lagoon", LAGOON], ["shallow", SHALLOW], ["sand", SAND], ["foam", FOAM]]:
		ink.set_shader_parameter(part[0] as String, part[1])
	_paper.material = ink
	add_child(_paper)


## [param legs] là hai đầu của từng đoạn đường mà đảo ôm theo, [param soils] là màu đất của từng đoạn.
func paint(area: Vector2, legs: PackedVector4Array, soils: PackedColorArray, reach: float) -> void:
	var places: PackedVector4Array = legs.slice(0, MOST)
	var colors: PackedVector3Array = []
	for soil: Color in soils.slice(0, MOST):
		colors.append(Vector3(soil.r, soil.g, soil.b))
	var count: int = places.size()
	places.resize(MOST)
	colors.resize(MOST)
	# Dựng theo điểm ảnh thật của màn hình để nét không bị nhòe, nhưng không quá mức cần.
	var sharp: float = minf(clampf(get_tree().root.get_final_transform().get_scale().x, 1.0, 2.0), WIDEST / area.x)
	size = Vector2i((area * sharp).ceil())
	_paper.size = Vector2(size)
	tune("area", area)
	tune("legs", places)
	tune("soils", colors)
	tune("count", count)
	tune("reach", reach)
	render_target_update_mode = SubViewport.UPDATE_ONCE


func tune(id: String, value: Variant) -> void:
	(_paper.material as ShaderMaterial).set_shader_parameter(id, value)
