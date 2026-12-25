class_name BattleNote
extends VBoxContainer
## Một số nổi trên sân. Màu, cỡ và chữ theo loại (GAME_FEEL §1), nên không chỉ phân biệt bằng màu.

const COLORS: Dictionary[BattleReplay.Tone, Color] = {
	BattleReplay.Tone.HIT: Color("ffffff"),
	BattleReplay.Tone.CRIT: Color("ffd54f"),
	BattleReplay.Tone.COUNTER: Color("ff9166"),
	BattleReplay.Tone.HEAL: Color("a5ec9b"),
	BattleReplay.Tone.BLOCKED: Color("8fdcff"),
	BattleReplay.Tone.DODGED: Color("d5dde1"),
	BattleReplay.Tone.MARK: Color("ffe0a3"),
}
const NUMBER_SIZE: int = 28
const WORD_SIZE: int = 19

## Chỗ lúc mới hiện; số tới sau tránh chỗ này để không đè nhau.
var home: Rect2


func _init(note: BattleReplay.Note) -> void:
	mouse_filter = Control.MOUSE_FILTER_IGNORE
	add_theme_constant_override("separation", -10)
	var big: float = 1.35 if note.tone == BattleReplay.Tone.CRIT else 1.15 if note.tone == BattleReplay.Tone.COUNTER else 1.0
	if not note.word().is_empty():
		add_child(_line(note.word(), int(WORD_SIZE * minf(big, 1.15)), COLORS[note.tone]))
	if not note.number().is_empty():
		add_child(_line(note.number(), int(NUMBER_SIZE * big), COLORS[note.tone]))


## Bay lên rồi mờ dần; [param punch] là nảy cỡ lúc hiện.
func fly(seconds: float, punch: bool) -> void:
	pivot_offset = size / 2.0
	var run: Tween = create_tween().set_parallel()
	if not Settings.reduced_motion:
		run.tween_property(self, "position:y", position.y - 26.0, seconds).set_ease(Tween.EASE_OUT).set_trans(Tween.TRANS_QUAD)
		if punch:
			scale = Vector2.ONE * 1.5
			run.tween_property(self, "scale", Vector2.ONE, 0.12)
	run.tween_property(self, "modulate:a", 0.0, seconds * 0.35).set_delay(seconds * 0.65)
	run.chain().tween_callback(queue_free)


static func _line(text: String, font_size: int, color: Color) -> Label:
	var line: Label = UiKit.label(text, "SceneLabel", HORIZONTAL_ALIGNMENT_CENTER)
	line.add_theme_font_size_override("font_size", font_size)
	line.add_theme_color_override("font_color", color)
	return line
