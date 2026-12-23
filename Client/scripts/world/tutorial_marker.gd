class_name TutorialMarker
extends Node3D
## Vòng sáng trên đất và bàn tay chỉ chỗ cần chạm.

var _ring: MeshInstance3D
var _hand: Sprite3D
var _pulse: Tween


func _ready() -> void:
	var torus: TorusMesh = TorusMesh.new()
	torus.inner_radius = 0.9
	torus.outer_radius = 1.05
	torus.rings = 40
	torus.ring_segments = 6
	_ring = MeshKit.add(self, torus, Color(Palette.HONEY, 0.95), Vector3(0, 0.16, 0))
	_ring.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	_hand = Sprite3D.new()
	_hand.texture = Art.texture("icon.tut.hand")
	_hand.billboard = BaseMaterial3D.BILLBOARD_ENABLED
	_hand.no_depth_test = true
	_hand.fixed_size = true
	_hand.pixel_size = 0.1 / _hand.texture.get_height() / 3.0
	_hand.render_priority = 2
	# Ngón tay nằm góc trên trái của ảnh.
	_hand.centered = false
	_hand.offset = Vector2(-_hand.texture.get_width() * 0.25, -_hand.texture.get_height() * 0.8)
	add_child(_hand)
	hide()


func point_at(place: Vector3, radius: float, height: float) -> void:
	position = place
	show()
	_ring.scale = Vector3(radius, 1, radius)
	_hand.position.y = height
	if _pulse != null:
		_pulse.kill()
	if Settings.reduced_motion:
		return
	_pulse = create_tween().set_loops().set_trans(Tween.TRANS_SINE)
	_pulse.tween_property(_ring, "scale", Vector3(radius * 1.12, 1, radius * 1.12), 0.55)
	_pulse.parallel().tween_property(_hand, "position:y", height + 0.35, 0.55)
	_pulse.tween_property(_ring, "scale", Vector3(radius, 1, radius), 0.55)
	_pulse.parallel().tween_property(_hand, "position:y", height, 0.55)


func stop() -> void:
	if _pulse != null:
		_pulse.kill()
	hide()
