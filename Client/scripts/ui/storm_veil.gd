class_name StormVeil
extends Control
## Bão băng phủ trên đảo: màn xanh nhạt và tuyết bay. Chỉ là hình, không chặn chạm; bật Giảm chuyển động thì không có tuyết.

const FLAKES: int = 70

var _snow: CPUParticles2D
var _phase: CoreRules.Phase = CoreRules.Phase.CLOSED


func _init() -> void:
	mouse_filter = Control.MOUSE_FILTER_IGNORE
	_snow = CPUParticles2D.new()
	_snow.amount = FLAKES
	_snow.lifetime = 2.4
	_snow.emission_shape = CPUParticles2D.EMISSION_SHAPE_RECTANGLE
	_snow.direction = Vector2(-1, 0.6)
	_snow.spread = 12.0
	_snow.gravity = Vector2.ZERO
	_snow.initial_velocity_min = 420.0
	_snow.initial_velocity_max = 760.0
	_snow.scale_amount_min = 3.0
	_snow.scale_amount_max = 8.0
	_snow.color = Color(1, 1, 1, 0.8)
	_snow.emitting = false
	add_child(_snow)
	hide()


func _ready() -> void:
	UiKit.fill(self)


func show_phase(phase: CoreRules.Phase) -> void:
	if phase == _phase:
		return
	_phase = phase
	visible = phase == CoreRules.Phase.WARNING or phase == CoreRules.Phase.STORM
	_snow.amount = FLAKES / 3 if Settings.battery_saver else FLAKES
	_snow.emitting = phase == CoreRules.Phase.STORM and not Settings.reduced_motion
	_snow.position = Vector2(size.x * 0.7, size.y * 0.2)
	_snow.emission_rect_extents = Vector2(size.x * 0.7, size.y * 0.5)
	queue_redraw()


func _draw() -> void:
	draw_rect(Rect2(Vector2.ZERO, size), Color(Palette.STORM, 0.34 if _phase == CoreRules.Phase.STORM else 0.18))
