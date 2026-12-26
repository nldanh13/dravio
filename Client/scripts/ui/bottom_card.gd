class_name BottomCard
extends PanelContainer
## Thẻ nhanh ở cạnh dưới cho công trình, rồng và lúc chọn chỗ xây.

## Bề ngang nhỏ nhất của một nút phụ khi hai nút đứng cạnh nhau.
const CHOICE_WIDTH: float = 130.0
## Hai nút dài hơn chừng này chữ thì mỗi nút một hàng.
const PAIR_LETTERS: int = 26

signal closed
signal move_wanted(id: String)
## Xoay vật đang chọn chỗ một phần tư vòng.
signal turn_wanted
## Bắt đầu hoặc thôi chọn nơi làm việc cho một con rồng.
signal sending_changed

## Con rồng đang chờ được chọn nơi làm việc trên đảo; rỗng khi không.
var sending: String = "":
	set(value):
		if value != sending:
			sending = value
			sending_changed.emit()

## Vì sao chỗ đang chọn không đặt được; rỗng nếu được. Đổi thì thẻ vẽ lại.
var blocked: String = "":
	set(value):
		if value != blocked:
			blocked = value
			redraw()

var _content: HBoxContainer
var _tick: Timer
var _close: Button
var _draw_card: Callable


func _init() -> void:
	_content = UiKit.row(20)
	add_child(_content)
	# Chữ xuống dòng chỉ biết chiều cao thật sau một lượt xếp, nên thẻ co lại theo.
	_content.minimum_size_changed.connect(reset_size, CONNECT_DEFERRED)
	# Nút đóng gắn vào góc trên, nhô ra ngoài thẻ, để không nằm sát nút chính.
	var corner: Control = Control.new()
	corner.mouse_filter = Control.MOUSE_FILTER_IGNORE
	add_child(corner)
	_close = UiKit.glyph_button("close", "ui.btn.close", close)
	_close.set_anchors_and_offsets_preset(Control.PRESET_TOP_RIGHT)
	_close.position = Vector2(-64, -80)
	corner.add_child(_close)
	_tick = Timer.new()
	_tick.timeout.connect(redraw)
	add_child(_tick)
	hide()


func _ready() -> void:
	set_anchors_and_offsets_preset(Control.PRESET_CENTER_BOTTOM)
	grow_horizontal = Control.GROW_DIRECTION_BOTH
	grow_vertical = Control.GROW_DIRECTION_BEGIN
	offset_bottom = -20
	custom_minimum_size.x = 900


## Nút đóng nhô khỏi thẻ. Khoảng trống bên cạnh vẫn để lộ tên công trình.
func covers_label(bounds: Rect2) -> bool:
	if not is_visible_in_tree():
		return false
	return get_global_rect().intersects(bounds) or (_close.visible and _close.get_global_rect().intersects(bounds))


func show_building(id: String) -> void:
	_open(_draw_building.bind(id))


func show_dragon(id: String) -> void:
	_open(_draw_dragon.bind(id))


## Mời chạm một công trình đang sáng để giao việc cho con rồng này (S32 §1).
func show_sending(id: String) -> void:
	_open(_draw_sending.bind(id), id)


func show_obstacle(id: String) -> void:
	_open(_draw_obstacle.bind(id))


func show_decoration(id: String) -> void:
	_open(_draw_decoration.bind(id))


func show_placement(picture: Texture2D, title: String, confirm: Callable, moving: bool = false) -> void:
	_open(_draw_placement.bind(picture, title, confirm, moving))


func show_decorating(kind: Catalog.DecorKind, confirm: Callable) -> void:
	_open(_draw_decorating.bind(kind, confirm))


func show_roads(painter: RoadPainter) -> void:
	_open(_draw_roads.bind(painter))


func redraw() -> void:
	if not visible or not _draw_card.is_valid():
		return
	UiKit.clear(_content)
	_close.hide()
	_tick.stop()
	_draw_card.call()
	reset_size()


func close() -> void:
	if not visible:
		return
	hide()
	_tick.stop()
	sending = ""
	closed.emit()


func _open(draw_card: Callable, sent: String = "") -> void:
	_draw_card = draw_card
	sending = sent
	show()
	redraw()
	Juice.slide_in(self, 60)


func _draw_building(id: String) -> void:
	var state: IslandState = Session.state
	var building: BuildingState = state.building(id)
	var def: Catalog.Building = Catalog.p1().building(building.type_id) if building != null else null
	if def == null:
		close()
		return
	var now: int = Session.server_now()
	var side: VBoxContainer = UiKit.column(8)
	side.alignment = BoxContainer.ALIGNMENT_CENTER
	side.add_child(UiKit.image(Art.building(def.id), 130))
	_content.add_child(side)
	var info: VBoxContainer = _info(I18n.t("ui.bld.title", {"name": I18n.name_of(def.name), "n": str(building.level)}))
	var running: JobState = state.construction_job(id)
	var pause: WorkPause = state.work_pauses.get(id)
	if running != null and pause == null and state.account.tutorial_done and state.account.builders_owned > 1 and running.seconds_left(now) > SpecRules.free_seconds(state):
		_crew(info, id, state)
	# Bên trái là tình trạng, bên phải là mọi việc làm được; dời chỗ nằm dưới hình của chính công trình.
	var choices: Array[Button] = []
	if state.account.tutorial_done:
		side.add_child(UiKit.flexible(UiKit.button(I18n.t("ui.godot.move"), move_wanted.emit.bind(id))))
		choices = _links(def.id, state)
		if SpecRules.is_open(building, state):
			choices.append(_spec_button(building, state))
		if WorkRules.is_open(building, state):
			choices.append(_helper_button(building, state.work_posts.get(building.id) as WorkPost, false, state))
	var job: JobState = state.construction_job(id)
	if building.is_producer():
		var have: int = building.buffer_at(now)
		var line: HBoxContainer = UiKit.row()
		line.add_child(UiKit.image(Art.resource_icon(def.produces), 36))
		var amount: Dictionary[String, String] = {"have": I18n.number(have), "cap": I18n.number(building.buffer_cap)}
		var full_at: int = building.reaches_at(building.buffer_cap, now)
		if full_at > now:
			amount["time"] = I18n.clock(full_at)
		line.add_child(UiKit.bar(float(have) / building.buffer_cap, I18n.t("ui.bld.buffer" if full_at > now else "ui.bld.buffer_full", amount)))
		line.add_child(UiKit.label(I18n.t("ui.bld.rate_value", {"n": I18n.number(building.rate_per_hour_milli / 1000)}), "SoftLabel"))
		info.add_child(line)
		_tick.start(5.0)
	elif def.id == IslandState.NEST and state.account.tutorial_done:
		info.add_child(UiKit.label("%s · %s" % [I18n.t("ui.bld.herd", {"n": str(state.dragons.size()), "cap": str(state.active_cap)}),
			I18n.t("ui.hatch.storage", {"c": str(HatchRules.egg_used(state)), "d": str(HatchRules.egg_cap(state))})], "SoftLabel"))
	var error: String = BuildRules.upgrade_error(building, state)
	var free_end: bool = job != null and state.account.tutorial_done and job.seconds_left(now) <= SpecRules.free_seconds(state)
	if pause != null and job != null:
		info.add_child(UiKit.bar(pause.done(job), I18n.t("ui.crew.paused", {"t": I18n.countdown(pause.left)})))
		if state.free_builders() < 1:
			info.add_child(UiKit.label(I18n.error_text("NO_BUILDER"), "ErrorLabel"))
	elif job != null:
		var left: int = job.seconds_left(now)
		var span: int = maxi(1, job.end_at - job.start_at)
		info.add_child(UiKit.bar(1.0 - float(left) / span, I18n.t("ui.godot.time_left", {"t": I18n.countdown(left)})))
		if not free_end and state.account.tutorial_done:
			choices.append(_helper_button(building, state.work_projects.get(id) as WorkPost, true, state))
			choices.append(UiKit.button(I18n.t("ui.bld.cancel"), Router.open.bind("cancel_build", {"id": id})))
		_tick.start(1.0)
	# Sắp xong thì nút chính là Xong; xong rồi nâng tiếp nên chưa cần xếp hàng.
	var line_up: bool = pause == null and BuildRules.has_queue(state) and not free_end and (error == "BUSY" or error == "NO_BUILDER")
	if line_up:
		_queue_info(info, building, def, state)
	elif job != null:
		pass
	elif error == "MAX_LEVEL":
		info.add_child(UiKit.label(I18n.t("ui.reason.max_level"), "SoftLabel"))
	else:
		var next: Catalog.BuildingLevel = def.level(building.level + 1)
		_gains(info, building, building.level + 1, state)
		var costs := UiKit.amount_flow(next.cost, state)
		costs.add_child(UiKit.label(I18n.t("ui.bld.time", {"t": I18n.countdown(ResearchRules.build_seconds(next.seconds, state))}), "SoftLabel"))
		info.add_child(costs)
		if not error.is_empty():
			info.add_child(_upgrade_reason(error, next, state))
	if job != null and pause == null and not free_end and state.account.tutorial_done and BagRules.best_speedup(job, state, now) != null:
		choices.append(UiKit.button(I18n.t("ui.bag.tab.speedup"), Router.open.bind("bag", {"job": job.id})))
	if building.is_producer() and building.buffer_at(now) > 0:
		choices.append(UiKit.button(I18n.t("ui.btn.collect"), Session.send.bind(BuildRules.COLLECT, id, "")))
	if pause != null and job != null:
		choices.append(UiKit.button(I18n.t("ui.bld.cancel"), Router.open.bind("cancel_build", {"id": id})))
	var actions: VBoxContainer = _actions()
	_pair_up(actions, choices)
	if pause != null and job != null:
		var resume: Button = UiKit.button(I18n.t("ui.crew.resume"), WorkRules.resume(id), "PrimaryButton")
		resume.disabled = state.free_builders() < 1
		actions.add_child(resume)
	elif free_end:
		actions.add_child(UiKit.button(I18n.t("ui.spec.finish"), Session.send.bind(SpecRules.FINISH, id, ""), "PrimaryButton"))
	elif line_up and BuildRules.queue_error(building, state) == "INSUFFICIENT":
		actions.add_child(_shortage_button(def.level(BuildRules.queue_level(building, state)).cost))
	elif line_up:
		var queue: Button = UiKit.button(I18n.t("ui.queue.add"), Session.send.bind(BuildRules.QUEUE, id, ""), "PrimaryButton")
		queue.disabled = not BuildRules.queue_error(building, state).is_empty()
		actions.add_child(queue)
	elif job == null and error == "INSUFFICIENT":
		actions.add_child(_shortage_button(def.level(building.level + 1).cost))
	elif job == null and error != "MAX_LEVEL":
		var upgrade: Button = UiKit.button(I18n.t("ui.btn.upgrade"), Session.send.bind(BuildRules.UPGRADE, id, ""), "PrimaryButton")
		upgrade.disabled = not error.is_empty()
		actions.add_child(upgrade)
	_close_button()


## Giá và lý do chưa thể nâng cấp dùng chung cho cả hàng đợi và nâng ngay.
static func _upgrade_reason(error: String, level: Catalog.BuildingLevel, state: IslandState) -> Label:
	var reason: String
	match error:
		"HQ_LOCKED":
			reason = I18n.t("ui.reason.hq", {"n": str(level.min_hq)})
		"INSUFFICIENT":
			reason = BuildRules.missing_text(level.cost, state)
		_:
			reason = I18n.error_text(error)
	# Khi giá có cả tinh thể, dành thêm chỗ cho danh sách thiếu để nút đóng vẫn nằm trên màn.
	var width := 460 if level.cost.size() >= 4 else 400
	return UiKit.paragraph(reason, "ErrorLabel", width * Settings.text_scale)


## Tên nút dài không được đẩy nút đóng và các hành động khác ra khỏi thẻ.
static func _shortage_button(cost: Dictionary[String, int]) -> Button:
	var button := ShortageView.button(cost)
	button.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	button.custom_minimum_size.x = (180 if cost.size() >= 4 else 200) * Settings.text_scale
	return button


## Cấp kế được gì, đứng ngay trên giá để người chơi cân nhắc.
static func _gains(info: VBoxContainer, building: BuildingState, level: int, state: IslandState) -> void:
	var gains: PackedStringArray = BuildRules.gains(building, level, state)
	if not gains.is_empty():
		# Giá có thể xuống dòng nên không còn giữ bề ngang cho phần mô tả phía trên.
		# Chừa chỗ cho cả hai khi bật chữ lớn để thẻ không che vùng kéo đảo.
		var text := I18n.t("ui.bld.gain", {"n": str(level), "what": " · ".join(gains)})
		if building.type_id == IslandState.HQ:
			# "Cấp 4: Màn PvE 6" dễ đọc thành điều kiện phải thắng màn 6; đây là thứ được mở.
			text = "%s: %s" % [I18n.t("ui.progress.unlocks", {"n": str(level)}), " · ".join(gains)]
		info.add_child(UiKit.paragraph(text, "NumberLabel", 400 * Settings.text_scale))


## Số thợ cùng làm việc này, ngay dưới tên công trình (S23): thêm thợ rảnh cho nhanh, bớt để làm việc khác.
func _crew(info: VBoxContainer, id: String, state: IslandState) -> void:
	var line: HBoxContainer = UiKit.row()
	var count: int = state.work_crews.get(id, 1)
	line.add_child(UiKit.image(Art.hud("build"), 40))
	line.add_child(UiKit.symbol_button("−", "ui.crew.less" if count > 1 else "ui.crew.pause", Session.send.bind(WorkRules.CREW, id, "count=%d" % (count - 1))))
	line.add_child(UiKit.label(str(count), "HeadingLabel"))
	var more: Button = UiKit.symbol_button("+", "ui.crew.more", Session.send.bind(WorkRules.CREW, id, "count=%d" % (count + 1)))
	more.disabled = not WorkRules.can_join(id, state)
	line.add_child(more)
	line.add_child(UiKit.label("×" + I18n.decimal(WorkRules.crew_speed(count) / 100.0), "NumberLabel"))
	info.add_child(line)


func _spec_button(building: BuildingState, state: IslandState) -> Button:
	var current: String = SpecRules.current(building.id, state)
	var text: String = I18n.t("ui.spec.pick") if current.is_empty() else SpecRules.name_of(current)
	var node: Button = UiKit.button(text, Router.open.bind("specialize", {"id": building.id}))
	return node


## Tên rồng đang giúp và phần thêm, hoặc lời mời giao việc.
func _helper_button(building: BuildingState, post: WorkPost, project: bool, state: IslandState) -> Button:
	var text: String = I18n.t("ui.work.help_build" if project else "ui.work.assign")
	if post != null:
		var dragon: DragonState = state.dragon(post.dragon_id)
		text = I18n.t("ui.work.resting") if dragon == null else "%s %s" % [dragon.display_name(I18n.locale), WorkRules.percent_text(post.bonus)]
	# Tên người chơi đặt có thể dài, nên nút này co chữ thay vì đẩy thẻ ra ngoài màn.
	return UiKit.button(text, Router.open.bind("helper", {"id": building.id, "project": project}))


## Thợ đang bận: giá và giờ của cấp xếp tiếp theo.
func _queue_info(info: VBoxContainer, building: BuildingState, def: Catalog.Building, state: IslandState) -> void:
	var level: int = BuildRules.queue_level(building, state)
	var next: Catalog.BuildingLevel = def.level(level)
	if next != null:
		_gains(info, building, level, state)
		var costs := UiKit.amount_flow(next.cost, state)
		costs.add_child(UiKit.label("%s · %s" % [I18n.t("ui.queue.to_level", {"n": str(level)}), I18n.countdown(ResearchRules.build_seconds(next.seconds, state))], "SoftLabel"))
		info.add_child(costs)
	var error: String = BuildRules.queue_error(building, state)
	if error == "MAX_LEVEL":
		info.add_child(UiKit.label(I18n.t("ui.reason.max_level"), "SoftLabel"))
	elif not error.is_empty():
		info.add_child(_upgrade_reason(error, next, state))
	else:
		info.add_child(UiKit.label(I18n.t("ui.queue.places", {"a": str(state.build_orders.size()), "b": str(BuildRules.queue_capacity(state))}), "SoftLabel"))


func _draw_dragon(id: String) -> void:
	var dragon: DragonState = Session.state.dragon(id)
	if dragon == null:
		close()
		return
	_content.add_child(UiKit.sticker(Portraits.image(dragon, 130)))
	var info: VBoxContainer = _info(dragon.display_name(I18n.locale))
	info.add_child(UiKit.paragraph(dragon_line(dragon), "SoftLabel", 320))
	info.add_child(satiety_bar(dragon))
	var choices: Array[Button] = [UiKit.button(I18n.t("ui.dpanel.profile"), Router.open.bind("dragon", {"id": id}))]
	if Session.state.account.tutorial_done and (dragon.task == null or WorkRules.can_recall(dragon)) and not dragon.evolving:
		# Đang ở đảo thì chọn thẳng trên đảo; chưa nhận được việc gì thì danh sách nói vì sao.
		if WorkRules.lit(dragon, Session.state, Session.server_now()).is_empty():
			choices.append(work_button(dragon))
		else:
			choices.append(UiKit.button(I18n.t("ui.work.assign_job"), show_sending.bind(id)))
	var actions: VBoxContainer = _actions()
	_pair_up(actions, choices)
	actions.add_child(UiKit.flexible(feed_button(Session.state, dragon), 230))
	_close_button()


## Thẻ nhanh, hồ sơ và danh sách dùng chung điều kiện để tránh gửi lệnh chắc chắn bị từ chối.
static func feed_button(state: IslandState, dragon: DragonState, compact: bool = false) -> Button:
	var reason: String = FeedRules.manual_block(state, dragon)
	var caption: String = I18n.t("ui.btn.feed" if reason.is_empty() else reason)
	if not compact and reason.is_empty():
		caption += " · " + I18n.number(dragon.feed_cost())
	elif not compact and reason == "ui.reason.no_food":
		caption += "\n%s/%s" % [I18n.number(state.balance("food")), I18n.number(dragon.feed_cost())]
	var feed: Button = UiKit.button(caption, FeedRules.manual_action(dragon), "" if compact else "PrimaryButton")
	feed.disabled = not reason.is_empty()
	return feed


func _draw_sending(id: String) -> void:
	var dragon: DragonState = Session.state.dragon(id)
	if dragon == null or dragon.task != null:
		show_dragon(id) # vừa nhận việc, hoặc không còn trên đảo
		return
	_content.add_child(UiKit.sticker(Portraits.image(dragon, 110)))
	var info: VBoxContainer = _info(dragon.display_name(I18n.locale))
	info.add_child(UiKit.paragraph(I18n.t("ui.work.tap_site"), "SoftLabel", 300))
	_actions().add_child(UiKit.button(I18n.t("ui.work.list"), Router.open.bind("job_sites", {"id": id})))
	_close_button()


## Rồng rảnh thì giao việc, đang giúp ở một công trình thì gọi về.
static func work_button(dragon: DragonState) -> Button:
	var idle: bool = dragon.task == null
	var action: Callable = Router.open.bind("job_sites", {"id": dragon.id}) if idle else Session.send.bind(WorkRules.REST, dragon.id, "")
	return UiKit.button(I18n.t("ui.work.assign_job" if idle else "ui.work.recall"), action)


func _draw_decoration(id: String) -> void:
	var item: Decoration = Session.state.decor.get(id)
	if item == null:
		close()
		return
	_content.add_child(UiKit.image(DecorModel.icon(item.type_id), 130))
	var info: VBoxContainer = _info(DecorRules.name_of(item.type_id))
	info.add_child(UiKit.paragraph(I18n.t("ui.decor.store_hint"), "SoftLabel", 300))
	var actions: VBoxContainer = _actions()
	actions.add_child(UiKit.button(I18n.t("ui.decor.store"), Session.send.bind(DecorRules.STORE, id, "")))
	actions.add_child(UiKit.button(I18n.t("ui.godot.move"), move_wanted.emit.bind(id), "PrimaryButton"))
	_close_button()


## Thẻ ở lại sau mỗi lần đặt, nên giá và số món trong kho luôn vẽ lại theo đảo mới.
func _draw_decorating(kind: Catalog.DecorKind, confirm: Callable) -> void:
	var state: IslandState = Session.state
	var error: String = DecorRules.error(kind, state)
	_content.add_child(UiKit.image(DecorModel.icon(kind.id), 130))
	var info: VBoxContainer = _info(DecorRules.name_of(kind.id))
	_hint(info, I18n.t("ui.decor.place_hint"))
	if state.decor_kept.has(kind.id):
		info.add_child(UiKit.label(I18n.t("ui.decor.kept", {"n": str(state.decor_kept[kind.id])}), "NumberLabel"))
	else:
		info.add_child(UiKit.amounts({"gold": kind.gold}, state))
	if not error.is_empty():
		info.add_child(UiKit.label(I18n.error_text(error), "ErrorLabel"))
	var place: Button = UiKit.button(I18n.t("ui.decor.place" if state.decor_kept.has(kind.id) else "ui.decor.buy"), confirm, "PrimaryButton")
	place.disabled = not error.is_empty() or not blocked.is_empty()
	var actions: VBoxContainer = _actions()
	actions.add_child(UiKit.button(I18n.t("ui.place.turn"), turn_wanted.emit))
	actions.add_child(WriteLock.guard(place))
	_close_button()


func _draw_placement(picture: Texture2D, title: String, confirm: Callable, moving: bool) -> void:
	_content.add_child(UiKit.image(picture, 110))
	var info: VBoxContainer = _info(title)
	_hint(info, I18n.t("ui.godot.move_hint" if moving else "ui.godot.place_hint", {"name": title}))
	var actions: HBoxContainer = UiKit.row()
	actions.alignment = BoxContainer.ALIGNMENT_CENTER
	# Chữ lớn thì hai nút phụ chồng lên nhau, để lời nhắc đủ rộng và thẻ không che mất đảo.
	var minor: BoxContainer = BoxContainer.new()
	minor.vertical = Settings.is_large_text()
	minor.add_theme_constant_override("separation", 12)
	minor.add_child(UiKit.button(I18n.t("ui.place.turn"), turn_wanted.emit))
	minor.add_child(UiKit.button(I18n.t("ui.btn.cancel"), close))
	actions.add_child(minor)
	var place: Button = UiKit.button(I18n.t("ui.place.confirm" if moving else "ui.catalog.build"), confirm, "PrimaryButton")
	place.disabled = not blocked.is_empty()
	actions.add_child(WriteLock.guard(place))
	for button: Control in actions.get_children():
		button.size_flags_vertical = Control.SIZE_SHRINK_CENTER
	_content.add_child(actions)


## Lý do không đặt được thế chỗ lời nhắc, nên thẻ giữ nguyên chiều cao.
func _hint(info: VBoxContainer, text: String) -> void:
	info.add_child(UiKit.paragraph(text if blocked.is_empty() else blocked, "SoftLabel" if blocked.is_empty() else "ErrorLabel", 300))


func _draw_roads(painter: RoadPainter) -> void:
	var state: IslandState = Session.state
	var removing: bool = painter.removing
	var count: int = painter.cells.size()
	var quote: RoadRules.Quote = RoadRules.quote(painter.cells, state)
	var info: VBoxContainer = _info(I18n.t("ui.road.lift") if removing else "%s · %s" % [I18n.t("ui.road.lay"), RoadRules.name_of(ResearchRules.era(state))])
	var error: String = ""
	if count == 0:
		info.add_child(UiKit.paragraph(I18n.t("ui.road.lift_hint" if removing else "ui.road.hint"), "SoftLabel", 300))
	else:
		var line: HBoxContainer = UiKit.row()
		line.add_child(UiKit.label(I18n.t("ui.road.count", {"n": str(count)}), "NumberLabel"))
		if removing:
			line.add_child(UiKit.label(I18n.t("ui.road.kept"), "SoftLabel"))
		else:
			line.add_child(UiKit.amounts({"gold": quote.gold}, state))
			if quote.from_store > 0:
				line.add_child(UiKit.label(I18n.t("ui.road.reused", {"n": str(quote.from_store)}), "SoftLabel"))
			error = "INSUFFICIENT" if state.balance("gold") < quote.gold else ""
		info.add_child(line)
	if not error.is_empty():
		info.add_child(UiKit.label(I18n.error_text(error), "ErrorLabel"))
	var tools: HBoxContainer = UiKit.row()
	tools.add_child(UiKit.button(I18n.t("ui.road.lay" if removing else "ui.road.lift"), painter.reset.bind(not removing)))
	var undo: Button = UiKit.button(I18n.t("ui.road.undo"), painter.undo)
	var clear: Button = UiKit.button(I18n.t("ui.road.clear"), painter.reset)
	for button: Button in [undo, clear] as Array[Button]:
		button.disabled = count == 0
		tools.add_child(button)
	info.add_child(tools)
	var confirm: Button = UiKit.button(I18n.t("ui.road.lift_now" if removing else "ui.journey.pave"),
		func() -> void: Session.send(RoadRules.LIFT if removing else RoadRules.LAY, "", RoadRules.payload(painter.cells)), "PrimaryButton")
	confirm.disabled = count == 0 or not error.is_empty()
	_actions().add_child(WriteLock.guard(confirm))
	_close_button()


## Màn mở từ công trình: Tổ rồng để ấp và lai, Nhà chính để chế tạo, Học viện để nghiên cứu.
static func _links(type_id: String, state: IslandState) -> Array[Button]:
	var out: Array[Button] = []
	match type_id:
		IslandState.HQ:
			out.append(UiKit.button(I18n.t("ui.craft.title"), Router.open.bind("craft")))
			if state.core.enabled:
				out.append(UiKit.button(I18n.t("ui.core.title"), Router.open.bind("core")))
		IslandState.NEST:
			out.append(UiKit.button(I18n.t("ui.hatch.title"), Router.open.bind("hatch")))
			out.append(UiKit.button(I18n.t("ui.breed.title"), Router.open.bind("breed")))
		ResearchCatalog.ACADEMY when ResearchRules.academy_level(state) > 0 and state.research.enabled:
			out.append(UiKit.button(I18n.t("ui.research.open"), Router.open.bind("research")))
	return out


## Các nút phụ xếp từng đôi trên nút chính, chia bề ngang theo độ dài chữ; nút lẻ hoặc dài trải hết hàng.
static func _pair_up(actions: VBoxContainer, choices: Array[Button]) -> void:
	actions.custom_minimum_size.x = CHOICE_WIDTH * 2 + 84 if choices.size() > 1 else 250.0
	var pair: HBoxContainer = null
	var letters: int = 0
	for choice: Button in choices:
		if pair == null or pair.get_child_count() == 2 or letters + choice.text.length() > PAIR_LETTERS:
			pair = UiKit.row(10)
			actions.add_child(pair)
			letters = 0
		letters += choice.text.length()
		pair.add_child(UiKit.flexible(choice, CHOICE_WIDTH))
		choice.size_flags_stretch_ratio = maxf(8.0, choice.text.length())


static func dragon_line(dragon: DragonState) -> String:
	return "%s · %s · %s · %s" % [I18n.t("ui.hud.level", {"n": str(dragon.level)}), I18n.t(dragon.age_key()),
		I18n.t("element." + dragon.element), I18n.t("rarity." + dragon.rarity)]


static func satiety_bar(dragon: DragonState) -> HBoxContainer:
	return UiKit.stat_bar("satiety", dragon.satiety / 100.0, "%d%%" % dragon.satiety)


func _draw_obstacle(id: String) -> void:
	var state: IslandState = Session.state
	var obstacle: ObstacleState = state.wild.get(id)
	if obstacle == null:
		close()
		return
	var def: Catalog.ObstacleKind = Catalog.p1().obstacle(obstacle.type_id)
	_content.add_child(UiKit.image(Art.resource_icon(def.resource), 100))
	var info: VBoxContainer = _info(ObstacleRules.name_of(def.id))
	var gains: HBoxContainer = UiKit.row()
	gains.add_child(UiKit.label(I18n.t("ui.obs.gives"), "SoftLabel"))
	gains.add_child(UiKit.amounts({def.resource: ObstacleRules.reward(obstacle, state)} as Dictionary[String, int]))
	info.add_child(gains)
	if obstacle.clear_at > 0:
		var left: int = maxi(0, obstacle.clear_at - Session.server_now())
		info.add_child(UiKit.bar(1.0 - float(left) / def.seconds, I18n.t("ui.godot.time_left", {"t": I18n.countdown(left)})))
		_tick.start(1.0)
	else:
		var price: Dictionary[String, int] = {"gold": ObstacleRules.gold(def, state)}
		var costs: HBoxContainer = UiKit.amounts(price, state)
		costs.add_child(UiKit.label(I18n.t("ui.bld.time", {"t": I18n.duration(def.seconds)}), "SoftLabel"))
		info.add_child(costs)
		var clear: Button = UiKit.button(I18n.t("ui.journey.clear"), Session.send.bind(ObstacleRules.CLEAR, id, ""), "PrimaryButton")
		clear.disabled = state.balance("gold") < price["gold"]
		_actions().add_child(clear)
	_close_button()


func _info(title: String) -> VBoxContainer:
	var info: VBoxContainer = UiKit.column(8)
	info.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	info.alignment = BoxContainer.ALIGNMENT_CENTER
	info.add_child(UiKit.label(title, "HeadingLabel"))
	_content.add_child(info)
	return info


func _actions() -> VBoxContainer:
	var actions: VBoxContainer = UiKit.column(10)
	actions.alignment = BoxContainer.ALIGNMENT_CENTER
	actions.custom_minimum_size.x = 230
	_content.add_child(actions)
	return actions


func _close_button() -> void:
	_close.show()
