extends TestCase


func test_new_notice_after_first_opening_an_empty_mailbox() -> void:
	var previous: IslandState = Session.state
	var path: String = SeenItems._path
	SeenItems._path = "user://mail_arrival_%d.cfg" % Time.get_ticks_usec()
	var state := IslandState.new()
	Session.state = state
	var notice := MailState.new()
	notice.id = "notice-1"
	notice.kind = "notice"
	notice.title = Text2.new("Notice")
	for keep_open: bool in [false, true]:
		state.account.uid = "mail-test-" + str(int(keep_open))
		state.mail.clear()
		var screen := _open_notices()
		if not keep_open:
			screen.free()
		state.mail.append(notice)
		if keep_open:
			screen.render()
		else:
			screen = _open_notices()
		_check_marks(screen, 1, "first arrival, kept open = " + str(keep_open))
		screen.free()
		screen = _open_notices()
		_check_marks(screen, 0, "already seen after reopening")
		screen.free()
	# Một tài khoản khác mở hộp thư lần đầu với thư có sẵn.
	state.account.uid = "mail-existing"
	var old := _open_notices()
	_check_marks(old, 0, "old mail on a new device")
	old.free()
	DirAccess.remove_absolute(SeenItems._path)
	SeenItems._path = path
	Session.state = previous


static func _open_notices() -> MailScreen:
	var screen := MailScreen.new()
	Session.add_child(screen)
	screen._set_tab("notice")
	return screen


func _check_marks(screen: MailScreen, expected: int, reason: String) -> void:
	var marks: int = 0
	for label: Label in screen.body.find_children("*", "Label", true, false):
		if label.is_visible_in_tree() and label.text == I18n.t("ui.bag.new"):
			marks += 1
	equal(marks, expected, reason)
	var title: String = I18n.t("ui.mail.tab.notice")
	for button: Button in screen.body.find_children("*", "Button", true, false):
		if button.text.begins_with(title):
			equal(button.text, title + (" (%d)" % expected if expected > 0 else ""), reason)
			return
	check(false, "missing notice tab")
