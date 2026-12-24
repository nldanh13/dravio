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


func test_expiry_while_mailbox_stays_open() -> void:
	var previous: IslandState = Session.state
	var base: int = Session._clock_base
	var path: String = SeenItems._path
	SeenItems._path = "user://mail_expiry_%d.cfg" % Time.get_ticks_usec()
	var state := IslandState.new()
	state.account.uid = "mail-expiry"
	Session.state = state
	var now: int = Session.server_now()
	var mail := MailState.new()
	mail.id = "reward-1"
	mail.kind = "reward"
	mail.created_at = now
	mail.expires_at = now + 3 * 86400 + 60
	var gift := Reward.new()
	gift.id = "gold"
	gift.qty = 5
	mail.rewards.append(gift)
	state.mail.append(mail)
	var screen := MailScreen.new()
	Session.add_child(screen)
	var notice := MailState.new()
	notice.id = "notice-1"
	notice.kind = "notice"
	notice.created_at = now
	notice.expires_at = now + 120
	state.mail.append(notice)
	screen.render()
	var notices: String = I18n.t("ui.mail.tab.notice")
	var rewards: String = I18n.t("ui.mail.tab.reward")
	var buttons: PackedStringArray = _buttons(screen)
	check(notices + " (1)" in buttons and rewards + " (1)" in buttons, "both badges")
	check(I18n.t("ui.btn.claim") in buttons and I18n.t("ui.mail.claim_all") in buttons, "gift available")
	_check_days(screen, 4)
	# Chỉ đồng hồ chạy, không chuyển tab hay nhận bản cập nhật từ máy chủ.
	Session._clock_base += 60
	screen._on_clock()
	_check_days(screen, 3)
	Session._clock_base += 60
	screen._on_clock()
	buttons = _buttons(screen)
	check(notices in buttons and rewards + " (1)" in buttons, "hidden notice expires first")
	Session._clock_base += 3 * 86400 - 60
	screen._on_clock()
	buttons = _buttons(screen)
	check(rewards in buttons, "expired gift no longer counted")
	check(I18n.t("ui.btn.claim") not in buttons, "expired gift cannot be claimed")
	check(I18n.t("ui.mail.claim_all") not in buttons, "no bulk claim for expired gifts")
	check(screen._clock.is_stopped(), "no deadlines left")
	equal(state.mail.size(), 2, "client keeps server state intact")
	screen.free()
	Session._clock_base = base
	Session.state = previous
	DirAccess.remove_absolute(SeenItems._path)
	SeenItems._path = path


static func _buttons(screen: MailScreen) -> PackedStringArray:
	var texts: PackedStringArray = []
	for button: Button in screen.body.find_children("*", "Button", true, false):
		texts.append(button.text)
	return texts


func _check_days(screen: MailScreen, days: int) -> void:
	var suffix: String = I18n.t("ui.mail.expires", {"n": str(days)})
	for label: Label in screen.body.find_children("*", "Label", true, false):
		if label.text.ends_with(suffix):
			return
	check(false, "missing expiry label: " + suffix)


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
