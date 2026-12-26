extends TestCase
## Cùng dữ liệu với LeaderCreateTests.Validate_names, kể cả dấu rời từ bàn phím điện thoại.

const FULL: String = "Đa\u0323i Vu\u031bo\u031bng 16 chu\u031b\u0303"
const EXPECTED: String = "Đại Vương 16 chữ"


func test_vietnamese_name_validation() -> void:
	for name: String in ["Lê\u0300 An", "Mo\u0323\u0302c Lan", "Mo\u0302\u0323c Lan", FULL, "A\u0306\u0301n1", "An7"]:
		equal(TutorialFlow.leader_name_error(name), "", name)
	for bad: String in ["A\u0301n", FULL + "a", "An²", "An𐐀", "An\u0301", "An  Bình", "Mộc&Lan"]:
		check(not TutorialFlow.leader_name_error(bad).is_empty(), bad)


func test_leader_name_survives_paste() -> void:
	var form := LeaderCreate.new()
	Session.add_child(form)
	form.open()
	form._choose("f")
	var sent: Array[String] = []
	form.submitted.connect(func(payload: String) -> void: sent.append(payload))
	form._name.text = FULL
	form._validate()
	check(not form._submit.disabled, "Tên đủ 16 chữ phải dùng được")
	if not form._submit.disabled:
		form._send()
	equal(sent, ["template=f&name=" + EXPECTED], "Ghép dấu trước khi gửi")
	form._name.text = FULL + "a"
	form._validate()
	check(form._submit.disabled, "Không cắt âm thầm tên quá dài")
	form.free()


func test_dragon_name_compares_composed_text() -> void:
	var state := IslandState.new()
	var dragon := DragonState.new()
	dragon.id = "test"
	dragon.nickname = EXPECTED
	state.dragons.append(dragon)
	var screen := RenameDragonScreen.new()
	screen.args = {"id": dragon.id}
	var body := VBoxContainer.new()
	screen._draw_body(body, state)
	var field := body.get_child(0) as LineEdit
	var save := body.get_child(2) as Button
	field.text = FULL
	field.text_changed.emit(field.text)
	equal(screen._typed, EXPECTED)
	check(save.disabled, "Không bật Lưu nếu chỉ khác cách gõ dấu")
	field.text_changed.emit("Mo\u0323\u0302c Lan")
	equal(screen._typed, "Mộc Lan")
	check(not save.disabled, "Tên mới hợp lệ")
	field.text_changed.emit("")
	check(not save.disabled, "Vẫn xóa được biệt danh")
	body.free()
	screen.free()
