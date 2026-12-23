class_name EnemyPortrait
extends TextureRect
## Ảnh nhỏ của kẻ địch, chụp một lần từ chính hình 3D trên sân. Mỗi loại chỉ chụp một lần trong phiên.

static var _shots: Dictionary[String, Texture2D] = {}

var _enemy: PveCatalog.Enemy
var _pixels: int


func _init(enemy: PveCatalog.Enemy, side: float) -> void:
	_enemy = enemy
	_pixels = 192
	expand_mode = TextureRect.EXPAND_IGNORE_SIZE
	stretch_mode = TextureRect.STRETCH_KEEP_ASPECT_CENTERED
	custom_minimum_size = Vector2(side, side)
	mouse_filter = Control.MOUSE_FILTER_IGNORE
	tooltip_text = enemy.title()


func _ready() -> void:
	if _shots.has(_enemy.id):
		texture = _shots[_enemy.id]
		return
	var view: SubViewport = SubViewport.new()
	view.size = Vector2i(_pixels, _pixels)
	view.own_world_3d = true
	view.transparent_bg = true
	view.msaa_3d = Viewport.MSAA_DISABLED if Gpu.is_software() else Viewport.MSAA_4X
	view.render_target_update_mode = SubViewport.UPDATE_ONCE
	add_child(view)
	var model: EnemyModel = EnemyModel.new(_enemy)
	model.rotation_degrees.y = -28
	view.add_child(model)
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
	camera.environment.ambient_light_energy = 0.6
	view.add_child(camera)
	var middle: Vector3 = Vector3(0, model.height * 0.48, 0)
	camera.look_at_from_position(middle + Vector3(0, 0.35, 1) * model.height * 2.9, middle)
	texture = view.get_texture()
	# Giữ lại ảnh tĩnh rồi bỏ khung dựng, để không tốn thêm lượt vẽ.
	await RenderingServer.frame_post_draw
	if not is_inside_tree():
		return
	var image: Image = view.get_texture().get_image()
	if image != null and not image.is_empty():
		_shots[_enemy.id] = ImageTexture.create_from_image(image)
		texture = _shots[_enemy.id]
	view.queue_free()
