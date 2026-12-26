class_name WorldScreen
extends GameWindow
## Quần đảo (S72): bản đồ bên trái, nơi đang chọn hoặc các đoàn bên phải. Tham số tùy chọn: `poi` chọn sẵn một nơi.

const PLACE: String = "place"
const TEAMS: String = "teams"

var _picked: String = ""
var _tab: String = PLACE
var _map: WorldMap
var _side: VBoxContainer
var _out: int = 0
## Cấp di tích đang chọn; 0 là chưa chọn, để màn tự gợi ý.
var _tier: int = 0


func _init() -> void:
	super("ui.world.title")


func _ready() -> void:
	_picked = args.get("poi", "") as String
	if _picked.is_empty():
		_picked = ExpeditionRules.suggested_place(Session.state, Session.server_now())
	if _picked.is_empty():
		_picked = WorldCatalog.HOME
	_out = Session.state.world.missions.size()
	if _out > 0 and not args.has("poi"):
		_tab = TEAMS
		_picked = Session.state.world.missions[0].poi_id
	super()


func _chip_text() -> String:
	return I18n.t("ui.world.charted", {"n": str(Session.state.world.discovered.size()), "m": str(WorldCatalog.p2().pois.size())})


func _render(state: IslandState) -> void:
	if _map == null:
		var columns: HBoxContainer = UiKit.row(16)
		columns.size_flags_vertical = Control.SIZE_EXPAND_FILL
		body.add_child(columns)
		_map = WorldMap.new()
		_map.picked.connect(_pick)
		columns.add_child(UiKit.share(_map, 60))
		_side = UiKit.column(10)
		columns.add_child(UiKit.share(_side, 40))
		_map.centre_on(_picked)
	# Vừa gửi thêm một đoàn thì cho xem đoàn đó.
	if state.world.missions.size() > _out:
		_tab = TEAMS
	_out = state.world.missions.size()
	_map.refresh(state, _picked, Session.server_now())
	UiKit.clear(_side)
	var captions: PackedStringArray = [I18n.t("ui.world.tab.place"), I18n.t("ui.world.tab.teams", {"n": str(_out)})]
	var line: HBoxContainer = UiKit.tabs([PLACE, TEAMS] as Array[String], captions, _tab, _set_tab)
	for button: Button in line.get_children():
		UiKit.flexible(button, 90)
	_side.add_child(line)
	var content: VBoxContainer = UiKit.column(8)
	var panel: PanelContainer = UiKit.panel("CardPanel", content)
	panel.size_flags_vertical = Control.SIZE_EXPAND_FILL
	_side.add_child(panel)
	if _tab == TEAMS:
		_teams(content, state)
	else:
		_place(content, state, WorldCatalog.p2().poi(_picked))


# ── Nơi đang chọn ───────────────────────────────────────────────────────────

func _place(side: VBoxContainer, state: IslandState, poi: WorldCatalog.Poi) -> void:
	var now: int = Session.server_now()
	var known: bool = ExpeditionRules.is_known(poi, state)
	var job: String = ExpeditionRules.job_at(poi, state)
	var tier: int = _tier if _tier > 0 else ExpeditionRules.next_tier(poi, state)
	var info: VBoxContainer = UiKit.column(8)
	info.add_child(UiKit.paragraph(ExpeditionRules.name_of(poi, state), "HeadingLabel"))
	if known:
		info.add_child(UiKit.paragraph(kind_text(poi), "SoftLabel"))
	if poi.id == WorldCatalog.HOME:
		info.add_child(UiKit.paragraph(I18n.t("ui.world.home_note"), "SoftLabel"))
		side.add_child(keep_scroll(poi.id, info))
		return
	info.add_child(UiKit.fact(I18n.t("ui.world.flight_time"), I18n.duration(ExpeditionRules.travel_seconds(poi, state))))
	if known and ExpeditionRules.gathers(poi):
		info.add_child(UiKit.fact(I18n.t("ui.world.stock"), "%s / %s" % [I18n.number(state.world.stock(poi, now)), I18n.number(poi.stock)]))
		var refill: int = state.world.refill_at(poi.id, now)
		if refill > 0:
			var line: HBoxContainer = UiKit.fact(I18n.t("ui.world.refill"), "")
			var clock: Label = line.get_child(-1)
			info.add_child(line)
			count_down(refill, func(left: int) -> void: clock.text = I18n.countdown(left))
	if job == ExpeditionRules.SCOUT:
		info.add_child(UiKit.paragraph(I18n.t("ui.world.unknown_note"), "SoftLabel"))
		if ResearchRules.total(ExpeditionRules.SCAN, state) > 0:
			info.add_child(UiKit.paragraph(I18n.t("ui.world.scan_note", {"n": str(1 + ResearchRules.total(ExpeditionRules.SCAN, state))}), "SoftLabel"))
	elif job == ExpeditionRules.COMBAT:
		_fight(info, poi, tier, state)
	side.add_child(keep_scroll(poi.id, info))
	var block: String = ExpeditionRules.block(poi, state, now)
	var ruin: WorldCatalog.Ruin = ExpeditionRules.ruin_at(poi, tier)
	if job == ExpeditionRules.COMBAT and ruin != null and not ExpeditionRules.is_ruin_open(ruin, state):
		block = I18n.t("ui.world.ruin_needs", {"name": ResearchRules.name_of(ruin.tech_id)})
	if block.is_empty() and ExpeditionRules.ready_dragons(state, now).is_empty():
		block = I18n.t("ui.world.no_dragon")
	if not block.is_empty():
		side.add_child(UiKit.centred(block, "SoftLabel" if job.is_empty() else "ErrorLabel"))
	if job.is_empty():
		return
	var other: WorldCatalog.Poi = ExpeditionRules.site_for(poi.resource, state, now, poi.id) if job == ExpeditionRules.GATHER and not block.is_empty() else null
	if other != null:
		# Mỏ này cạn hoặc đã có đoàn: chỉ mỏ cùng loại gần nhất, không tự gửi (S72 §4).
		side.add_child(UiKit.button(I18n.t("ui.world.instead", {"place": ExpeditionRules.name_of(other, state)}), _show_place.bind(other.id)))
		return
	var act: Button = UiKit.button(I18n.t("ui.world.choose.ruin" if ruin != null else "ui.world.choose." + job), Router.open.bind("expedition", {"poi": poi.id, "tier": tier}), "PrimaryButton")
	act.disabled = not block.is_empty()
	side.add_child(act)


## Đội địch canh nơi này. Di tích có hàng chọn cấp; cấp chưa thắng cho biết thưởng.
func _fight(info: VBoxContainer, poi: WorldCatalog.Poi, tier: int, state: IslandState) -> void:
	if not ExpeditionRules.ruins_at(poi).is_empty():
		var ids: Array[String] = ["1"]
		var captions: PackedStringArray = ["I"]
		for each: WorldCatalog.Ruin in ExpeditionRules.ruins_at(poi):
			ids.append(str(each.tier))
			captions.append(ExpeditionRules.roman(each.tier))
		info.add_child(UiKit.tabs(ids, captions, str(tier), _set_tier, 64))
	var stage: PveCatalog.Stage = PveCatalog.p1().stage(ExpeditionRules.stage_at(poi, tier))
	info.add_child(UiKit.paragraph(stage.title(), "NumberLabel"))
	info.add_child(UiKit.paragraph(I18n.t("ui.pve.suggest", {"lv": str(stage.level), "n": str(stage.team)}), "SoftLabel"))
	var ruin: WorldCatalog.Ruin = ExpeditionRules.ruin_at(poi, tier)
	if ruin == null or state.world.cleared.has(ruin.stage_id):
		info.add_child(UiKit.paragraph(I18n.t("ui.world.practice" if ruin == null else "ui.world.ruin_done"), "SoftLabel"))
		return
	var prize: HBoxContainer = UiKit.row()
	prize.add_child(UiKit.paragraph(I18n.t("ui.world.ruin_prize"), "SoftLabel"))
	prize.add_child(UiKit.amounts({"gold": ruin.gold}))
	info.add_child(prize)


func _set_tier(id: String) -> void:
	_tier = id.to_int()
	render()


static func kind_text(poi: WorldCatalog.Poi) -> String:
	return I18n.t("ui.world.kind." + poi.type, {"res": I18n.t("res." + poi.resource) if not poi.resource.is_empty() else "", "tier": str(poi.tier)})


# ── Các đoàn ────────────────────────────────────────────────────────────────

func _teams(side: VBoxContainer, state: IslandState) -> void:
	var trip: WorldState.Flight = state.world.last_return
	if state.world.missions.is_empty() and trip == null:
		side.add_child(UiKit.empty(UiKit.image(Art.hud("world"), 110), I18n.t("ui.world.no_teams")))
		return
	var list: VBoxContainer = UiKit.column(10)
	if state.world.missions.is_empty():
		list.add_child(UiKit.centred(I18n.t("ui.world.no_teams"), "SoftLabel"))
	for flight: WorldState.Flight in state.world.missions:
		list.add_child(_flight_card(flight, state))
	if trip != null:
		list.add_child(UiKit.section(I18n.t("ui.world.last")))
		list.add_child(UiKit.paragraph(ExpeditionRules.result_text(trip, state), "NumberLabel"))
		if trip.battle != null and not trip.battle.events.is_empty():
			list.add_child(UiKit.button(I18n.t("ui.replay.again"), BattleScreen.play.bind(trip.battle, true)))
	side.add_child(keep_scroll(TEAMS, list))


func _flight_card(flight: WorldState.Flight, state: IslandState) -> Control:
	var now: int = Session.server_now()
	var phase: String = flight.phase(now)
	var column: VBoxContainer = UiKit.column(6)
	var head: HBoxContainer = UiKit.row(8)
	for id: String in flight.dragon_ids.slice(0, 3):
		var dragon: DragonState = state.any_dragon(id)
		if dragon != null:
			head.add_child(UiKit.sticker(Portraits.image(dragon, 52)))
	head.add_child(UiKit.caption(ExpeditionRules.name_of(WorldCatalog.p2().poi(flight.poi_id), state), UiKit.trimmed(UiKit.label(I18n.t("ui.world.phase." + phase), "SoftLabel"))))
	column.add_child(head)
	var from: int = flight.start_at
	var to: int = flight.arrive_at
	if phase == "working":
		from = flight.arrive_at
		to = flight.return_at
	elif phase != "outbound":
		from = flight.return_at
		to = flight.home_at
	var bar: ProgressBar = UiKit.bar(0.0, " ")
	var caption: Label = bar.get_child(0)
	count_down(to, func(left: int) -> void:
		bar.value = 1.0 - float(left) / maxi(1, to - from)
		caption.text = I18n.t("ui.godot.time_left", {"t": I18n.countdown(left)}))
	column.add_child(bar)
	if now < flight.return_at:
		column.add_child(UiKit.button(I18n.t("ui.world.recall"), _ask_recall.bind(flight.id)))
	elif flight.cargo > 0:
		column.add_child(UiKit.amounts({flight.resource: flight.cargo}))
	if flight.gift > 0:
		var gift: HBoxContainer = UiKit.row(10)
		gift.add_child(UiKit.label(I18n.t("ui.world.gift"), "SoftLabel"))
		gift.add_child(UiKit.amounts({flight.gift_id: flight.gift}))
		column.add_child(gift)
	return UiKit.cell(column, _show.bind(flight.poi_id), false, 10)


func _ask_recall(id: String) -> void:
	open_dialog(func(column: VBoxContainer) -> void:
		var state: IslandState = Session.state
		var flight: WorldState.Flight = state.world.mission(id)
		var now: int = Session.server_now()
		if flight == null or now >= flight.return_at:
			close_dialog.call_deferred()
			return
		var poi: WorldCatalog.Poi = WorldCatalog.p2().poi(flight.poi_id)
		column.add_child(UiKit.centred(I18n.t("ui.world.recall_title", {"place": ExpeditionRules.name_of(poi, state)}) if ExpeditionRules.is_known(poi, state) else I18n.t("ui.world.recall_unknown"), "TitleLabel"))
		if flight.gathered(now) > 0:
			column.add_child(UiKit.centred(I18n.t("ui.world.recall_keep"), "NumberLabel"))
			var cargo: HBoxContainer = UiKit.amounts({flight.resource: flight.gathered(now)})
			cargo.alignment = BoxContainer.ALIGNMENT_CENTER
			column.add_child(cargo)
		else:
			column.add_child(UiKit.centred(I18n.t("ui.world.recall_none"), "NumberLabel"))
		var line: HBoxContainer = UiKit.row(20)
		line.alignment = BoxContainer.ALIGNMENT_CENTER
		line.add_child(WriteLock.guard(UiKit.button(I18n.t("ui.world.recall"), func() -> void:
			if Session.send(ExpeditionRules.RECALL, "", "mission_id=" + id):
				close_dialog())))
		line.add_child(UiKit.button(I18n.t("ui.world.keep_going"), close_dialog, "PrimaryButton"))
		column.add_child(line))


func _set_tab(tab: String) -> void:
	_tab = tab
	render()


func _pick(id: String) -> void:
	_picked = id
	_tier = 0
	_tab = PLACE
	render()


func _show_place(id: String) -> void:
	_pick(id)
	_map.centre_on.call_deferred(id)


## Chạm thẻ đoàn thì đưa nơi đoàn tới vào giữa bản đồ, vẫn ở tab Đoàn.
func _show(id: String) -> void:
	_picked = id
	_tier = 0
	_map.set_overview(false)
	_map.centre_on.call_deferred(id)
	render()
