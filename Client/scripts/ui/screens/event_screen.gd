class_name EventScreen
extends SmallWindow
## Cuối tuần nghiên cứu (S76): được gì, còn bao lâu và đường tới Học viện. Chỉ mở được khi sự kiện đang diễn ra.


func _init() -> void:
	super("ui.event.weekend.name")


func _draw_body(body: VBoxContainer, state: IslandState) -> void:
	var cut: String = str(ResearchCatalog.p2().weekend_cut)
	var head: HBoxContainer = UiKit.row(20)
	head.add_child(UiKit.image(Art.event("weekend"), 120))
	var info: VBoxContainer = UiKit.column(6)
	info.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	info.alignment = BoxContainer.ALIGNMENT_CENTER
	info.add_child(UiKit.paragraph(I18n.t("ui.event.weekend.effect", {"n": cut}), "HeadingLabel", 200))
	info.add_child(UiKit.paragraph(I18n.t("ui.event.weekend.rule"), "SoftLabel", 200))
	info.add_child(UiKit.label(I18n.t("ui.godot.time_left", {"t": I18n.countdown(EventRules.weekend_end(Session.server_now()) - Session.server_now())}), "NumberLabel"))
	head.add_child(info)
	body.add_child(UiKit.panel("CardPanel", head))
	body.add_child(go_button(state))


## Tới Học viện, hoặc tới chỗ xây nếu đảo chưa có.
static func go_button(state: IslandState) -> Button:
	var ready: bool = ResearchRules.academy_level(state) > 0
	return UiKit.button(I18n.t("ui.event.weekend.go" if ready else "ui.event.weekend.build"), _go.bind("research" if ready else "build"), "PrimaryButton")


## Mở từ chính Học viện thì chỉ cần quay lại.
static func _go(screen: String) -> void:
	Router.back()
	if Router.depth() == 0:
		Router.open(screen)
