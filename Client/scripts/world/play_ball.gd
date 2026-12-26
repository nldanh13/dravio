class_name PlayBall
extends MeshInstance3D
## Quả bóng vải người chơi ném cho rồng đi nhặt: bay vòng cung, nảy hai cái, rồi nằm trong miệng rồng lúc mang về.

## Bán kính theo tuổi con rồng, để rồng con ngậm vừa miệng.
const RADIUS: PackedFloat32Array = [0.13, 0.165, 0.2]
const FLIGHT: float = 0.75
const HIGH: float = 2.0
## Hai lần nảy: phần đường còn lại, độ cao, thời gian.
const HOPS: Array[Vector3] = [Vector3(0.7, 0.55, 0.34), Vector3(1.0, 0.2, 0.22)]

static var _skin: StandardMaterial3D
var _carrier: DragonView
var _radius: float
## Móc giữ bóng ở mũi rồng.
var _hook: Node3D


func _init(age: DragonState.Age) -> void:
	_radius = RADIUS[age]
	var ball: SphereMesh = SphereMesh.new()
	ball.radius = _radius
	ball.height = _radius * 2
	ball.radial_segments = 16
	ball.rings = 8
	mesh = ball
	material_override = _paint()


## Bóng bốn múi hai màu, màu đất sét như đồ vật trên đảo.
static func _paint() -> StandardMaterial3D:
	if _skin == null:
		var picture: Image = Image.create_empty(32, 8, false, Image.FORMAT_RGB8)
		for x: int in 32:
			var tint: Color = Color("f2efe2") if x / 4 % 2 == 0 else Color("e0604f")
			for y: int in 8:
				picture.set_pixel(x, y, Color("f3c04e") if y == 0 or y == 7 else tint)
		_skin = StandardMaterial3D.new()
		_skin.albedo_texture = ImageTexture.create_from_image(picture)
		_skin.texture_filter = BaseMaterial3D.TEXTURE_FILTER_NEAREST
		_skin.roughness = 0.9
	return _skin


## Ném từ [param from] tới gần [param to]; lần chạm đất đầu còn cách đích một quãng rồi nảy tới.
func throw(from: Vector3, to: Vector3) -> void:
	position = from
	var floor_to: Vector3 = Vector3(to.x, _radius, to.z)
	var first: Vector3 = from.lerp(floor_to, 0.78)
	first.y = _radius
	var fly: Tween = create_tween()
	fly.tween_method(_arc.bind(from, first, HIGH), 0.0, 1.0, FLIGHT)
	var start: Vector3 = first
	for hop: Vector3 in HOPS:
		var stop: Vector3 = first.lerp(floor_to, hop.x)
		fly.tween_method(_arc.bind(start, stop, hop.y), 0.0, 1.0, hop.z)
		start = stop


func _arc(part: float, from: Vector3, to: Vector3, high: float) -> void:
	position = from.lerp(to, part) + Vector3.UP * sin(part * PI) * high
	rotation.x += 0.16


## Rồng ngậm bóng: từ đây bóng dính vào mũi nó, đầu quay tới đâu bóng theo tới đó.
func carry(view: DragonView) -> void:
	_carrier = view
	_hook = view.model().hold(self)


func _let_go() -> void:
	_carrier = null
	if is_instance_valid(_hook):
		_hook.queue_free()
		# Còn sống tới hết khung hình nên phải tháo ngay, kẻo nó kéo bóng về.
		(_hook.get_child(0) as RemoteTransform3D).remote_path = NodePath()
	_hook = null


## Nhả bóng trước mặt rồng, bóng lăn ra một chút.
func drop(ahead: Vector3) -> void:
	_let_go()
	var spot: Vector3 = Vector3(position.x + ahead.x * 0.5, _radius, position.z + ahead.z * 0.5)
	create_tween().tween_property(self, "position", spot, 0.45).set_trans(Tween.TRANS_BOUNCE).set_ease(Tween.EASE_OUT)


func vanish() -> void:
	_let_go()
	var gone: Tween = create_tween()
	gone.tween_property(self, "scale", Vector3.ONE * 0.01, 0.25).set_trans(Tween.TRANS_BACK).set_ease(Tween.EASE_IN)
	gone.tween_callback(queue_free)
