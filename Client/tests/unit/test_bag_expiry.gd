extends TestCase

## Chỉ đọc lệnh gắn vào nút Dùng, không gửi lệnh hoặc tiêu vật phẩm.
class BagProbe extends BagScreen:
	var payload: String = ""

	func dialog_actions(ok: String, action: Callable, disabled: bool = false) -> HBoxContainer:
		if not disabled:
			payload = action.get_bound_arguments()[2]
		return super(ok, action, disabled)


func _state() -> IslandState:
	var state: IslandState = IslandCodec.decode_reply(FileAccess.get_file_as_bytes("res://tests/fixtures/battle_reply.bin"), 0).state
	state.inventory = {"ITM_002": 10, "ITM_087": 2}
	state.jobs.clear()
	return state


func _press(bag: BagProbe, key: String) -> void:
	for node: Button in bag.body.find_children("*", "Button", true, false):
		if node.text == I18n.t(key) and not node.disabled:
			node.pressed.emit()
			return
	check(false, "missing button " + key)


func test_speedup_does_not_switch_to_another_building_after_expiry() -> void:
	var previous: IslandState = Session.state
	Session.state = _state()
	var now: int = Session.server_now()
	for id: String in ["A", "B"]:
		var job: JobState = JobState.new()
		job.id = id
		job.kind = JobState.Kind.UPGRADE
		job.end_at = now + (120 if id == "A" else 720)
		Session.state.jobs.append(job)
	var bag := BagProbe.new()
	bag.args = {"job": "A"}
	Session.add_child(bag)
	check(bag.payload.contains("quantity=2&target_id=A&"), "building card picked A")
	bag.payload = ""
	Session.state.jobs[0].end_at = now
	bag.render()
	equal(bag.payload, "", "do not rebind A's confirmation to B")
	bag.close_dialog()
	_press(bag, "ui.bag.use")
	check(bag.payload.contains("target_id=B&"), "a new confirmation can pick B")
	bag.close_dialog()
	# Việc cuối cùng kết thúc sau khi vẽ nút, trước lúc chạm.
	Session.state.jobs[1].end_at = now
	_press(bag, "ui.bag.use")
	check(bag._dialog == null, "no dialog after the last job ends")
	bag.free()
	Session.state = previous


func test_catalyst_does_not_switch_dragons_during_refresh() -> void:
	var previous: IslandState = Session.state
	Session.state = _state()
	var herd: Array[DragonState] = Session.state.dragons
	for i: int in herd.size():
		herd[i].grows_at = Session.server_now() + 500 + i * 100
		herd[i].catalyst_cut = 40 if i < 2 else 0
	var bag := BagProbe.new()
	Session.add_child(bag)
	bag._pick(BagRules.CATALYST)
	_press(bag, "ui.bag.use_on_dragon")
	equal(bag.payload, BagRules.growth_payload(herd[0]), "default target")
	herd[1].grows_at = herd[0].grows_at - 100
	bag.render()
	equal(bag.payload, BagRules.growth_payload(herd[0]), "reordering must not change the target")
	bag._set_young(herd[1].id)
	equal(bag.payload, BagRules.growth_payload(herd[1]), "explicit selection")
	bag.payload = ""
	herd[1].catalyst_cut = 0
	bag.render()
	equal(bag.payload, "", "do not rebind the catalyst to the remaining dragon")
	bag.close_dialog()
	_press(bag, "ui.bag.use_on_dragon")
	equal(bag.payload, BagRules.growth_payload(herd[0]), "new confirmation")
	bag.free()
	Session.state = previous
