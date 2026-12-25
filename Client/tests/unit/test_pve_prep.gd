extends TestCase
## Dựng và đóng màn xếp đội nhiều lần, kể cả khi cỡ chữ chuyển hàng hiệu ứng thành lưới.

const FIXTURE: String = "res://tests/fixtures/battle_reply.bin"


func test_closing_formation_frees_the_perks_row_at_both_text_sizes() -> void:
	var previous_state := Session.state
	var previous_scale := Settings.text_scale
	Session.state = IslandCodec.decode_reply(FileAccess.get_file_as_bytes(FIXTURE), 0).state
	for scale: float in [1.3, 1.5] as Array[float]:
		Settings.set_text_scale(scale)
		var before := Node.get_orphan_node_ids()
		for attempt: int in 3:
			var screen := PvePrepScreen.new()
			Session.add_child(screen)
			check(screen.body.get_child_count() > 0, "formation was drawn")
			screen.free()
		var rows := 0
		for id: int in Node.get_orphan_node_ids():
			if before.has(id):
				continue
			var node := instance_from_id(id) as Node
			if node is HBoxContainer and node.get_parent() == null and not node.is_queued_for_deletion():
				rows += 1
		equal(rows, 0, "unowned rows left after closing formation at %d%%" % roundi(100 * scale))
	Settings.set_text_scale(previous_scale)
	Session.state = previous_state


## Màn năm kẻ địch từng cao tới mức cả cửa sổ bị thu còn 83% khi chữ 130%.
func test_five_foes_fit_the_window_height() -> void:
	var previous_state := Session.state
	var previous_scale := Settings.text_scale
	Session.state = IslandCodec.decode_reply(FileAccess.get_file_as_bytes(FIXTURE), 0).state
	for scale: float in [1.0, 1.3, 1.5] as Array[float]:
		Settings.set_text_scale(scale)
		for stage: PveCatalog.Stage in PveCatalog.p1().stages:
			if stage.foes.size() < 5:
				continue
			PvePrepScreen._requested = stage.id
			var screen := PvePrepScreen.new()
			Session.add_child(screen)
			var room: float = 720.0 * (screen._window.anchor_bottom - screen._window.anchor_top)
			var need: float = screen._window.get_combined_minimum_size().y
			check(room / need >= 0.9, "%s at %d%% needs %d of %d px" % [stage.id, roundi(100 * scale), need, room])
			screen.free()
	PvePrepScreen._requested = ""
	Settings.set_text_scale(previous_scale)
	Session.state = previous_state
