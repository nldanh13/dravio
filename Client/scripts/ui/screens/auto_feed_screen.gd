class_name AutoFeedScreen
extends SmallWindow
## Cài đặt tự cho ăn của cả đàn (S32 §2.7).

## Giữ lựa chọn đang chỉnh qua các lần hộp dựng lại.
var _enabled: bool
var _below: int
var _to: int


func _init() -> void:
	super("ui.feed.title")


func _ready() -> void:
	_enabled = Session.state.feed_enabled
	_below = Session.state.feed_below
	_to = Session.state.feed_to
	super()


func _draw_body(body: VBoxContainer, state: IslandState) -> void:
	var line: HBoxContainer = UiKit.row(20)
	var caption: Label = UiKit.trimmed(UiKit.label(I18n.t("ui.feed.enabled"), "NumberLabel"), 150)
	caption.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	line.add_child(caption)
	line.add_child(ToggleSwitch.new(I18n.t("ui.feed.enabled"), _enabled, func() -> void:
		_enabled = not _enabled
		render()))
	body.add_child(UiKit.panel("CardPanel", line))
	var save: Button = UiKit.button(I18n.t("ui.feed.save"), func() -> void:
		if Session.send(FeedRules.SETTINGS, "", FeedRules.payload(_enabled, _below, _to)):
			Router.back(), "PrimaryButton")
	var check: Callable = func() -> void:
		save.disabled = _enabled == state.feed_enabled and _below == state.feed_below and _to == state.feed_to
	if _enabled:
		var sliders: Array[HSlider] = [
			_slider(body, "ui.feed.below", FeedRules.MIN_BELOW, FeedRules.MAX_BELOW, _below),
			_slider(body, "ui.feed.to", FeedRules.MIN_TO, FeedRules.MAX_TO, _to),
		]
		sliders[0].value_changed.connect(func(value: float) -> void:
			_below = int(value)
			sliders[1].value = maxi(_to, FeedRules.least_to(_below))
			check.call())
		sliders[1].value_changed.connect(func(value: float) -> void:
			_to = maxi(int(value), FeedRules.least_to(_below))
			sliders[1].set_value_no_signal(_to)
			check.call())
		body.add_child(UiKit.centred(I18n.t("ui.feed.reserve", {"n": I18n.number(FeedRules.reserve(state))}), "SoftLabel"))
	else:
		body.add_child(UiKit.centred(I18n.t("ui.feed.off_hint"), "SoftLabel"))
	save.size_flags_horizontal = Control.SIZE_SHRINK_CENTER
	body.add_child(save)
	check.call()


static func _slider(body: VBoxContainer, key: String, low: int, high: int, value: int) -> HSlider:
	var column: VBoxContainer = UiKit.column(0)
	var caption: Label = UiKit.trimmed(UiKit.label("", "NumberLabel"))
	var slider: HSlider = HSlider.new()
	slider.min_value = low
	slider.max_value = high
	slider.step = FeedRules.STEP
	slider.value = value
	slider.custom_minimum_size = Vector2(200, 64)
	slider.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	var tell: Callable = func(now: float) -> void: caption.text = I18n.t(key, {"n": str(int(now))})
	slider.value_changed.connect(tell)
	tell.call(value)
	column.add_child(caption)
	column.add_child(slider)
	body.add_child(UiKit.panel("CardPanel", column))
	return slider
