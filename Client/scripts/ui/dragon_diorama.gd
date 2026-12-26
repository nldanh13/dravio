class_name DragonDiorama
extends SubViewportContainer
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


## [param distance] là khoảng cách máy quay tính theo vóc rồng.
func _init(dragon: DragonState, form: String, distance: float = 3.8) -> void:
	stretch = true
	mouse_filter = Control.MOUSE_FILTER_IGNORE
	var view: SubViewport = SubViewport.new()
	view.own_world_3d = true
	view.transparent_bg = true
	view.msaa_3d = Viewport.MSAA_DISABLED if Gpu.is_software() else Viewport.MSAA_4X
	add_child(view)
	_view = view
	_stand(dragon, form)
	reach = maxf(model.height, 1.4)
	var sun: DirectionalLight3D = DirectionalLight3D.new()
	sun.rotation_degrees = Vector3(-45, 25, 0)
	sun.light_energy = 0.7
	view.add_child(sun)
	var camera: Camera3D = Camera3D.new()
	camera.fov = 24
	camera.environment = Environment.new()
	camera.environment.background_mode = Environment.BG_COLOR
	camera.environment.background_color = Color.TRANSPARENT
	camera.environment.ambient_light_source = Environment.AMBIENT_SOURCE_COLOR
	camera.environment.ambient_light_color = Color.WHITE
	camera.environment.ambient_light_energy = 0.55
	var middle: Vector3 = Vector3(0, reach * 0.4, 0)
	camera.look_at_from_position(middle + Vector3(0, 0.3, 1).normalized() * reach * distance, middle)
	view.add_child(camera)


## Đổi sang hình khác tại chỗ; thân không đổi cỡ nên máy quay giữ nguyên (D08.13).
func change(dragon: DragonState, form: String) -> void:
	model.queue_free()
	_stand(dragon, form)


func _stand(dragon: DragonState, form: String) -> void:
	model = DragonModel.new(dragon.species_id, dragon.age, form, dragon.known_genes)
	RarityGlow.dress(model, dragon)
	model.rotation_degrees.y = 28
	_view.add_child(model)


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
