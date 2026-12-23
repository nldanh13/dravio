class_name MailScreen
extends GameWindow

var _tab: String = MailRules.TABS[0]


func _init() -> void:
	super("ui.mail.title")


func _render(state: IslandState) -> void:
	UiKit.clear(body)
	var now: int = Session.server_now()
	var captions: PackedStringArray = []
	for tab: String in MailRules.TABS:
		captions.append(I18n.t("ui.mail.tab." + tab))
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
		body.add_child(UiKit.spacer())
		var icon: TextureRect = UiKit.image(Art.hud("mail"), 120)
		icon.modulate = Color(1, 1, 1, 0.6)
		body.add_child(icon)
		body.add_child(UiKit.label(I18n.t("ui.mail.empty"), "SoftLabel", HORIZONTAL_ALIGNMENT_CENTER))
		body.add_child(UiKit.spacer())
		return
	body.add_child(keep_scroll("mail_" + _tab, list))
	if _tab == "reward":
		var all: Button = UiKit.button(I18n.t("ui.mail.claim_all"), Session.send.bind(MailRules.CLAIM_ALL, "", MailRules.claim_all_payload(safe)), "PrimaryButton")
		all.disabled = safe.is_empty()
		all.size_flags_horizontal = Control.SIZE_SHRINK_END
		body.add_child(all)


func _row(mail: MailState, now: int) -> Control:
	var content: HBoxContainer = UiKit.row(20)
	var info: VBoxContainer = UiKit.column(6)
	info.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	var head: HBoxContainer = UiKit.row(14)
	var title: Label = UiKit.label(I18n.name_of(mail.title), "HeadingLabel")
	title.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	title.text_overrun_behavior = TextServer.OVERRUN_TRIM_ELLIPSIS
	head.add_child(title)
	var age: String = I18n.t("ui.mail.ago", {"t": I18n.ago(now - mail.created_at)})
	if mail.expires_at >= 0 and mail.claimed_at < 0:
		age += " · " + I18n.t("ui.mail.expires", {"n": str(maxi(1, ceili((mail.expires_at - now) / 86400.0)))})
	head.add_child(UiKit.label(age, "SoftLabel"))
	info.add_child(head)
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
		action = UiKit.label(I18n.t("ui.quest.claimed"), "SoftLabel")
	elif mail.waiting_reason == "egg_storage_full":
		var column: VBoxContainer = UiKit.column(4)
		column.add_child(UiKit.label(I18n.t("ui.mail.wait.egg_storage_full"), "ErrorLabel"))
		column.add_child(UiKit.button(I18n.t("ui.mail.go_nest"), Router.open.bind("hatch")))
		action = column
	elif not mail.waiting_reason.is_empty():
		action = UiKit.label(I18n.t("ui.mail.waiting"), "SoftLabel")
	elif mail.needs_choice:
		action = UiKit.paragraph(I18n.t("ui.godot.item_later"), "SoftLabel", 220)
		action.size_flags_horizontal = Control.SIZE_SHRINK_END
	else:
		action = UiKit.button(I18n.t("ui.btn.claim"), Session.send.bind(MailRules.CLAIM, mail.id, ""))
	if action != null:
		action.size_flags_vertical = Control.SIZE_SHRINK_CENTER
		content.add_child(action)
	var card: PanelContainer = UiKit.panel("CardPanel", content)
	if mail.claimed_at >= 0:
		card.modulate = Color(1, 1, 1, 0.65)
	return card


func _set_tab(tab: String) -> void:
	_tab = tab
	render()
