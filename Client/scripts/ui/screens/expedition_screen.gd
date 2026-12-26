class_name ExpeditionScreen
extends GameWindow
## Chuẩn bị đoàn (S72): chọn rồng bên trái, bên phải là đường bay, giờ về và hàng dự kiến do máy chủ tính.
## Đổi rồng là hỏi máy chủ tính lại; chỉ gửi được khi con số đang hiện đúng là của đoàn đang chọn. Tham số bắt buộc: `poi`; tùy chọn: `tier` cấp di tích.

## Đợi tay dừng rồi mới hỏi, để chọn ba rồng liền không thành ba lần hỏi.
const ASK_DELAY: float = 0.35

var _poi: WorldCatalog.Poi
var _job: String = ""
var _tier: int = 1
var _team: PackedStringArray = []
var _note: String = ""
var _ask_timer: Timer
## Đoàn đã hỏi giá; máy chủ trả lời xong thì [member _quoted] bằng nó.
var _asked: PackedStringArray = []
var _quoted: PackedStringArray = []
var _sending: bool = false


func _init() -> void:
	super("ui.world.title")


func _ready() -> void:
	var state: IslandState = Session.state
	_poi = WorldCatalog.p2().poi(args["poi"] as String)
	_job = ExpeditionRules.job_at(_poi, state)
	_tier = args.get("tier", 1) as int if _job == ExpeditionRules.COMBAT else 1
	_team = ExpeditionRules.suggested(_job, state, Session.server_now())
	_ask_timer = Timer.new()
	_ask_timer.one_shot = true
	_ask_timer.timeout.connect(_ask)
	add_child(_ask_timer)
	Session.receipt_received.connect(_on_receipt)
	Session.command_rejected.connect(_on_rejected)
	Session.busy_changed.connect(_on_busy)
	super()
	_ask()


func _title_text() -> String:
	var place: String = ExpeditionRules.name_of(_poi, Session.state)
	return place if _tier == 1 else I18n.t("ui.world.ruin", {"place": place, "tier": ExpeditionRules.roman(_tier)})


func _chip_text() -> String:
	return I18n.t("ui.world.team", {"n": str(_team.size()), "m": str(ExpeditionRules.team_limit(_job, Session.state))})


func _render(state: IslandState) -> void:
	UiKit.clear(body)
	var columns: HBoxContainer = UiKit.row(16)
	columns.size_flags_vertical = Control.SIZE_EXPAND_FILL
	body.add_child(columns)
	var list: VBoxContainer = UiKit.column(8)
	var dragons: Array[DragonState] = state.dragons.duplicate()
	var now: int = Session.server_now()
	dragons.sort_custom(func(a: DragonState, b: DragonState) -> bool:
		var a_free: bool = ExpeditionRules.dragon_block(a, now).is_empty()
		if a_free != ExpeditionRules.dragon_block(b, now).is_empty():
			return a_free
		return a.level > b.level if a.level != b.level else a.id < b.id)
	for dragon: DragonState in dragons:
		list.add_child(_row(dragon, now))
	columns.add_child(UiKit.share(keep_scroll("dragons", list), 54))
	var side: VBoxContainer = UiKit.column(8)
	columns.add_child(UiKit.share(UiKit.panel("CardPanel", side), 46))
	_plan(side, state)


func _row(dragon: DragonState, now: int) -> Control:
	var reason: String = ExpeditionRules.dragon_block(dragon, now)
	var line: HBoxContainer = UiKit.row(12)
	line.add_child(UiKit.sticker(Portraits.image(dragon, 68)))
	var note: Label = UiKit.label("%s · %s %d%%" % [I18n.t("ui.hud.level", {"n": str(dragon.level)}), I18n.t("ui.bio.energy"), dragon.energy] if reason.is_empty() else reason, "SoftLabel" if reason.is_empty() else "ErrorLabel")
	line.add_child(UiKit.caption(dragon.display_name(I18n.locale), UiKit.trimmed(note)))
	if _team.has(dragon.id):
		line.add_child(Glyph.new("check", Palette.MOSS, 34))
	var node: Button = UiKit.cell(line, _toggle.bind(dragon.id), _team.has(dragon.id), 10)
	node.disabled = not reason.is_empty() and not _team.has(dragon.id)
	node.accessibility_name = dragon.display_name(I18n.locale)
	node.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	return node


func _plan(side: VBoxContainer, state: IslandState) -> void:
	var quote: WorldState.Flight = _quote(state)
	var info: VBoxContainer = UiKit.column(10)
	if quote != null:
		if quote.cargo > 0:
			var haul: HBoxContainer = UiKit.row()
			haul.add_child(UiKit.paragraph(I18n.t("ui.world.expect"), "SoftLabel"))
			haul.add_child(UiKit.amounts({quote.resource: quote.cargo}))
			info.add_child(haul)
		info.add_child(UiKit.fact(I18n.t("ui.world.arrive"), _when(quote.arrive_at - quote.start_at)))
		if quote.return_at > quote.arrive_at:
			info.add_child(UiKit.fact(I18n.t("ui.world.work"), I18n.duration(quote.return_at - quote.arrive_at)))
		info.add_child(UiKit.fact(I18n.t("ui.world.back"), _when(quote.home_at - quote.start_at)))
		info.add_child(UiKit.fact(I18n.t("ui.world.energy"), "−%d" % quote.energy_cost))
		for line: String in ScrollRules.team_lines(_team, quote.resource, state):
			info.add_child(UiKit.paragraph(line, "NumberLabel"))
		_route(info, quote, state)
		info.add_child(UiKit.paragraph(_note_text(state), "SoftLabel"))
	else:
		info.add_child(UiKit.paragraph(I18n.t("ui.world.pick_one" if _team.is_empty() else "ui.world.quoting"), "SoftLabel"))
	side.add_child(keep_scroll("plan", info))
	if not _note.is_empty():
		side.add_child(UiKit.centred(_note, "ErrorLabel"))
	var send: Button = WriteLock.guard(UiKit.button(I18n.t("ui.world.send"), _send, "PrimaryButton"))
	send.disabled = quote == null or Session.is_busy()
	side.add_child(send)


## Còn bao lâu, kèm giờ trên đồng hồ của người chơi nếu gửi ngay.
static func _when(seconds: int) -> String:
	return "%s · %s" % [I18n.duration(seconds), I18n.clock(Session.server_now() + seconds)]


## Bảng chặng: số trùng với số trên bản đồ.
static func _route(info: VBoxContainer, quote: WorldState.Flight, state: IslandState) -> void:
	var tiles: String = I18n.decimal(snappedf(WorldCatalog.p2().length(quote.path), 0.1))
	info.add_child(UiKit.fact(I18n.t("ui.world.route"), I18n.t("ui.world.tiles", {"n": tiles})))
	var number: int = 0
	for leg: ExpeditionRules.Leg in ExpeditionRules.legs(quote.path, quote.arrive_at - quote.start_at):
		number += 1
		var line: HBoxContainer = UiKit.row(10)
		line.add_child(UiKit.label(str(number), "NumberLabel"))
		var way: String = I18n.t("ui.world.leg.sea" if leg.sea else "ui.world.leg.land", {"n": I18n.decimal(snappedf(leg.tiles, 0.1)), "t": I18n.duration(leg.seconds)})
		line.add_child(UiKit.caption(ExpeditionRules.name_of(WorldCatalog.p2().poi(leg.to), state), UiKit.trimmed(UiKit.label(way, "SoftLabel"))))
		info.add_child(line)


func _note_text(state: IslandState) -> String:
	if _job != ExpeditionRules.COMBAT:
		return I18n.t("ui.world.fixed")
	var ruin: WorldCatalog.Ruin = ExpeditionRules.ruin_at(_poi, _tier)
	if ruin == null:
		return I18n.t("ui.world.practice")
	return I18n.t("ui.world.ruin_done") if state.world.cleared.has(ruin.stage_id) else I18n.t("ui.world.ruin_note", {"n": I18n.number(ruin.gold)})


## Lời báo của máy chủ cho đúng đoàn đang chọn; null nếu chưa có.
func _quote(state: IslandState) -> WorldState.Flight:
	var quote: WorldState.Flight = state.world.preview
	return quote if quote != null and _quoted == _team and not _team.is_empty() and quote.poi_id == _poi.id and (_job != ExpeditionRules.COMBAT or quote.stage_id == ExpeditionRules.stage_at(_poi, _tier)) and quote.dragon_ids == _team else null


func _toggle(id: String) -> void:
	_note = ""
	var limit: int = ExpeditionRules.team_limit(_job, Session.state)
	if _team.has(id):
		_team.remove_at(_team.find(id))
	elif limit == 1:
		_team = [id]
	elif _team.size() >= limit:
		_note = I18n.t("ui.world.team_full", {"n": str(limit)})
	else:
		_team.append(id)
	_quoted = []
	_ask_timer.start(ASK_DELAY)
	render()


func _ask() -> void:
	if _team.is_empty():
		return
	# Đang có lệnh khác chạy hoặc chờ mạng thì thử lại sau.
	if Session.is_busy() or Session.link != Session.Link.ONLINE:
		_ask_timer.start(ASK_DELAY)
		return
	_asked = _team.duplicate()
	_sending = false
	Session.send(ExpeditionRules.PREVIEW, "", ExpeditionRules.preview_payload(_poi, _team, _job, _tier))


func _send() -> void:
	var quote: WorldState.Flight = _quote(Session.state)
	if quote == null:
		return
	_note = ""
	_sending = true
	Session.send(ExpeditionRules.START, "", "preview_id=" + quote.id)


func _on_receipt(_receipt: CommandReceipt) -> void:
	if _sending:
		Router.back()
		return
	if not _asked.is_empty():
		_quoted = _asked
		_asked = []
		render()


func _on_rejected(code: String) -> void:
	_asked = []
	_quoted = []
	_note = I18n.error_text(code)
	if _sending and code == "PREVIEW_EXPIRED":
		_note = I18n.t("ui.world.changed")
		_ask_timer.start(ASK_DELAY)
	_sending = false
	render()


func _on_busy(_busy: bool) -> void:
	render()
