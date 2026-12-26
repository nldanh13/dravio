class_name DragonDiorama
extends TextureRect
## Một con rồng 3D sống trong khung giao diện: bục hồ sơ và khoảnh khắc trứng nở dùng chung ánh sáng, góc máy này.

## Che thân rồng thành bóng đen, rồi trả lại màu thật dần từ chân lên (AN12 §8.2).
const VEIL: String = """shader_type canvas_item;
uniform float risen = 0.0;
uniform vec4 shade : source_color;
uniform vec4 light : source_color;
void fragment() {
	vec4 real = texture(TEXTURE, UV);
	float line = 1.05 - risen * 1.1;
	float shown = smoothstep(line - 0.02, line + 0.02, UV.y);
	float rim = (1.0 - smoothstep(0.0, 0.05, abs(UV.y - line))) * step(0.001, risen) * step(risen, 0.999);
	COLOR = vec4(mix(mix(shade.rgb, real.rgb, shown), light.rgb, rim * 0.8), real.a * COLOR.a);
}
"""

var model: DragonModel
## Vóc rồng dùng để đặt máy quay và bục.
var reach: float
var _view: SubViewport
var _camera := Camera3D.new()
var _middle: Vector3
var _breath: DragonBreath = DragonBreath.new(2)


## [param distance] là khoảng cách máy quay tính theo vóc rồng.
func _init(dragon: DragonState, form: String, distance: float = 3.8) -> void:
	expand_mode = TextureRect.EXPAND_IGNORE_SIZE
	mouse_filter = Control.MOUSE_FILTER_IGNORE
	var view: SubViewport = SubViewport.new()
	view.own_world_3d = true
	view.transparent_bg = true
	view.msaa_3d = Viewport.MSAA_DISABLED if Gpu.is_software() else Viewport.MSAA_4X
	add_child(view)
	_view = view
	texture = view.get_texture()
	resized.connect(_resize_view)
	view.add_child(_breath)
	_stand(dragon, form)
	reach = maxf(model.height, 1.4)
	var sun: DirectionalLight3D = DirectionalLight3D.new()
	sun.rotation_degrees = Vector3(-45, 25, 0)
	sun.light_energy = 0.7
	view.add_child(sun)
	_camera.fov = 24
	_camera.environment = Environment.new()
	_camera.environment.background_mode = Environment.BG_COLOR
	_camera.environment.background_color = Color.TRANSPARENT
	_camera.environment.ambient_light_source = Environment.AMBIENT_SOURCE_COLOR
	_camera.environment.ambient_light_color = Color.WHITE
	_camera.environment.ambient_light_energy = 0.55
	_middle = Vector3(0, reach * 0.4, 0)
	_camera.look_at_from_position(_middle + Vector3(0, 0.3, 1).normalized() * reach * distance, _middle)
	view.add_child(_camera)


func _enter_tree() -> void:
	get_viewport().size_changed.connect(_resize_view)
	_resize_view()


func _exit_tree() -> void:
	get_viewport().size_changed.disconnect(_resize_view)


## Canvas có thể giữ nguyên kích thước giao diện khi đổi từ 720p sang 1080p.
## Chỉ tăng số pixel dựng rồng, không chạy theo hiệu ứng phóng to khi trứng nở.
func _resize_view() -> void:
	if not is_inside_tree() or size.x <= 0 or size.y <= 0:
		return
	var density := get_viewport().get_stretch_transform().get_scale().max(Vector2.ONE)
	_view.size = Vector2i((size * density).round())


## Giữ cùng góc máy khi xoay, không đọc lưới trong lúc kéo.
## [param extra_sweep] là phần đuôi vươn thêm so với dáng gốc, theo chiều cao thân.
func fit_rotation(extra_sweep: float = 0.0) -> void:
	var bones := model.find_child("Skeleton", true, false) as Skeleton3D
	var body: MeshInstance3D = bones.get_node("Body")
	var box := body.mesh.get_aabb()
	var span := box.position.abs().max(box.end.abs())
	# Đo thêm tầm quét của đuôi khi mừng theo chiều cao thân.
	# Xà long cuộn đuôi ở tư thế nghỉ nên cần chừa nhiều chỗ hơn.
	var sweep := 0.48 if bones.find_bone("spine_04") >= 0 else 0.16
	var radius := (maxf(span.x, span.z) / box.end.y + sweep + extra_sweep) * model.height
	var fit := _fit_width.bind(maxf(0.7 * reach, radius), _camera.position)
	resized.connect(fit)
	fit.call()


func _fit_width(radius: float, original: Vector3) -> void:
	if size.x <= 12 or size.y <= 0:
		return
	# Chừa 6 đơn vị giao diện mỗi bên ở mọi mật độ điểm ảnh.
	# keep_whole đã đặt FOV ngang ở khung hẹp. Chỉ trừ lề một lần theo đúng trục.
	var axis := size.x if _camera.keep_aspect == Camera3D.KEEP_WIDTH else size.y
	var aspect := (size.x - 12.0) / axis
	var half_angle := atan(tan(deg_to_rad(_camera.fov * 0.5)) * aspect)
	var needed := radius / sin(half_angle)
	_camera.position = original if needed <= original.distance_to(_middle) else _middle + _camera.basis.z * needed


## Khung tiến hóa hình vuông. Chừa 5% mỗi mép cho kén, kể cả phía nghiêng về máy quay.
func fit_cocoon(cocoon: Cocoon) -> void:
	var radius := _camera.position.distance_to(_middle) * sin(deg_to_rad(_camera.fov * 0.5))
	cocoon.position = _middle
	cocoon.scale *= 2.0 * radius * 0.9 / cocoon.scale.y
	# Chỉ thu dáng ngủ quanh tâm để cánh và đuôi nằm trong kén khi kén co lại.
	# change() dựng hình mới ở tỉ lệ gốc.
	model.scale = Vector3.ONE * 0.75
	model.position = _middle * (1.0 - model.scale.x)
	model.lift_off()


## Đổi sang hình khác tại chỗ; thân không đổi cỡ nên máy quay giữ nguyên (D08.13).
func change(dragon: DragonState, form: String) -> void:
	model.queue_free()
	_stand(dragon, form)


func _stand(dragon: DragonState, form: String) -> void:
	model = DragonModel.new(dragon.species_id, dragon.age, form, dragon.known_genes)
	RarityGlow.dress(model, dragon)
	model.rotation_degrees.y = 28
	_view.add_child(model)
	_breath.watch([model])


func veil(light: Color) -> void:
	var shader: Shader = Shader.new()
	shader.code = VEIL
	var paint: ShaderMaterial = ShaderMaterial.new()
	paint.shader = shader
	paint.set_shader_parameter(&"shade", Palette.SCRIM.darkened(0.5))
	paint.set_shader_parameter(&"light", light.lightened(0.4))
	paint.set_shader_parameter(&"risen", 0.0)
	material = paint


func unveil() -> void:
	material = null


## Khung hẹp hơn tỷ lệ này thì giữ bề ngang của rồng thay vì bề cao, để sừng và đuôi không bị cắt.
func keep_whole(slimmest: float) -> void:
	resized.connect(func() -> void:
		var camera: Camera3D = _view.get_camera_3d()
		if camera == null or size.y < 1.0:
			return
		var slim: bool = size.x / size.y < slimmest
		camera.keep_aspect = Camera3D.KEEP_WIDTH if slim else Camera3D.KEEP_HEIGHT
		camera.fov = 24 * slimmest if slim else 24.0)
