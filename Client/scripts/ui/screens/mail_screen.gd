class_name MailScreen
extends GameWindow

## Mọi thư chừa cùng một cột cho nút hoặc trạng thái, để mắt chỉ dò một đường.
const ACTION_WIDTH: float = 190.0

var _tab: String = MailRules.TABS[0]
## Thư tới sau lần mở hộp thư trước trên máy này; giữ dấu cho tới khi đóng màn.
var _fresh: Dictionary[String, bool] = {}
var _known: PackedStringArray = []
var _first_render: bool = true


func _init() -> void:
	super("ui.mail.title")


func _render(state: IslandState) -> void:
	UiKit.clear(body)
	var now: int = Session.server_now()
	var ids: PackedStringArray = []
	var next_change: int = -1
	for mail: MailState in state.mail:
		ids.append(mail.id)
		if mail.expires_at <= now:
			continue
		# Cả hai tab cần đổi số khi thư hết hạn. Chỉ tab đang xem cần đổi số ngày.
		var change: int = mail.expires_at
		if mail.kind == _tab and mail.claimed_at < 0:
			change -= (MailRules.days_left(mail, now) - 1) * 86400
		if next_change < 0 or change < next_change:
			next_change = change
	if next_change > now:
		count_down(maxi(next_change, Session.server_now() + 1), func(_left: int) -> void: pass)
	# Ghi nhận cả lần mở đầu trống để thư đến sau đó được đánh dấu mới.
	if _first_render or ids != _known:
		_first_render = false
		_known = ids
		_fresh.merge(SeenItems.first_look("mail", state, ids))
	var captions: PackedStringArray = []
	for tab: String in MailRules.TABS:
		var count: int = MailRules.tab_count(tab, state, now, _fresh)
		captions.append(I18n.t("ui.mail.tab." + tab) + (" (%d)" % count if count > 0 else ""))
	body.add_child(UiKit.tabs(MailRules.TABS, captions, _tab, _set_tab, 190))
	var mails: Array[MailState] = MailRules.visible(_tab, state, now)
	var safe: Array[MailState] = []
	var list: VBoxContainer = UiKit.column()
	for mail: MailState in mails:
		if MailRules.safe(mail, now):
			safe.append(mail)
		list.add_child(_row(mail, now))
	if mails.is_empty():
		list.free()
		body.add_child(UiKit.empty(UiKit.image(Art.hud("mail"), 140), I18n.t("ui.mail.empty")))
		return
	body.add_child(keep_scroll("mail_" + _tab, list))
	if _tab == "reward":
		var actions: HBoxContainer = UiKit.row(16)
		actions.alignment = BoxContainer.ALIGNMENT_END
		var taken: int = MailRules.claimed_count(state)
		if taken > 0:
			actions.add_child(UiKit.button(I18n.t("ui.mail.tidy", {"n": str(taken)}), confirm.bind(I18n.t("ui.mail.tidy_title"), _tidy_note, I18n.t("ui.mail.tidy_ok"), Session.send.bind(MailRules.TIDY, "", ""))))
		var all: Button = UiKit.button(I18n.t("ui.mail.claim_all"), Session.send.bind(MailRules.CLAIM_ALL, "", MailRules.claim_all_payload(safe)), "PrimaryButton")
		all.disabled = safe.is_empty()
		actions.add_child(all)
		body.add_child(actions)


func _tidy_note(column: VBoxContainer) -> void:
	column.add_child(UiKit.centred(I18n.t("ui.mail.tidy_note"), "SoftLabel"))


func _row(mail: MailState, now: int) -> Control:
	var content: HBoxContainer = UiKit.row(20)
	var info: VBoxContainer = UiKit.column(6)
	info.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	var title: Label = UiKit.trimmed(UiKit.label(I18n.name_of(mail.title), "HeadingLabel"), 200)
	if _fresh.has(mail.id) and mail.claimed_at < 0:
		var line: HBoxContainer = UiKit.row(10)
		title.size_flags_horizontal = Control.SIZE_EXPAND_FILL
		line.add_child(UiKit.new_mark())
		line.add_child(title)
		info.add_child(line)
	else:
		info.add_child(title)
	var age: String = I18n.t("ui.mail.ago", {"t": I18n.ago(now - mail.created_at)})
	var soon: bool = false
	if mail.expires_at >= 0 and mail.claimed_at < 0:
		var days: int = MailRules.days_left(mail, now)
		soon = days <= MailRules.SOON_DAYS
		age += " · " + I18n.t("ui.mail.expires", {"n": str(days)})
	var when: HBoxContainer = UiKit.row(8)
	if soon:
		when.add_child(Glyph.new("clock", Palette.HUNGER, 26))
	var note: Label = UiKit.trimmed(UiKit.label(age, "NumberLabel" if soon else "SoftLabel"), 200)
	note.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	when.add_child(note)
	info.add_child(when)
	var text: String = I18n.name_of(mail.body)
	if not text.is_empty():
		info.add_child(UiKit.paragraph(text, "SoftLabel"))
	if not mail.rewards.is_empty():
		info.add_child(UiKit.rewards(mail.rewards))
	content.add_child(info)
	var action: Control = null
	if mail.rewards.is_empty():
		pass
	elif mail.claimed_at >= 0:
		action = UiKit.centred(I18n.t("ui.quest.claimed"), "SoftLabel")
	elif mail.waiting_reason == "egg_storage_full":
		info.add_child(UiKit.label(I18n.t("ui.mail.wait.egg_storage_full"), "ErrorLabel"))
		action = UiKit.flexible(UiKit.button(I18n.t("ui.mail.go_nest"), Router.open.bind("hatch")))
	elif not mail.waiting_reason.is_empty():
		action = UiKit.centred(I18n.t("ui.mail.waiting"), "SoftLabel")
	elif mail.needs_choice:
		action = UiKit.centred(I18n.t("ui.godot.item_later"), "SoftLabel")
	else:
		action = UiKit.button(I18n.t("ui.btn.claim"), Session.send.bind(MailRules.CLAIM, mail.id, ""))
	if action != null:
		action.custom_minimum_size.x = ACTION_WIDTH
		action.size_flags_horizontal = Control.SIZE_SHRINK_END
		action.size_flags_vertical = Control.SIZE_SHRINK_CENTER
		content.add_child(action)
	var ready: bool = action is Button and mail.waiting_reason.is_empty()
	var card: PanelContainer = UiKit.panel("ReadyPanel" if ready else "CardPanel", content)
	if mail.claimed_at >= 0:
		card.modulate = Color(1, 1, 1, 0.65)
	return card


func _set_tab(tab: String) -> void:
	_tab = tab
	render()
