class_name BattleReplay
extends RefCounted
## Đọc nhật ký trận theo nhịp 10 bước mỗi giây: máu, ai đã gục, lượt ra đòn, số nổi, đóng góp. Không tính lại trận.

const TICKS_PER_SECOND: int = 10
## Cỡ một ô sân, mét. Mỗi đơn vị đứng đúng giữa một ô.
const CELL: Vector2 = Vector2(2.2, 2.1)
const DODGE: String = "SKL_036"
const REFLECT: String = "SKL_005"

class Contribution extends RefCounted:
	var dealt: int = 0
	var taken: int = 0
	var healed: int = 0

## Một lượt ra đòn: mọi sự kiện cùng nhịp, cùng nguồn. Kỹ năng trúng nhiều mục tiêu vẫn chỉ là một lượt.
class Move extends RefCounted:
	var tick: int = 0
	var actor: int = -1
	var skill_id: String = ""
	## Hồi máu, khiên hoặc tăng sức; ngược lại là đòn đánh.
	var support: bool = false
	## Mục tiêu đầu tiên là mục tiêu chính.
	var targets: PackedInt32Array = []
	## Pha của trùm, null với đòn thường và kỹ năng.
	var phase: PveCatalog.Phase

enum Tone { HIT, CRIT, COUNTER, HEAL, BLOCKED, DODGED, MARK }

## Một số nổi: các sự kiện cùng loại trên cùng đơn vị trong một nhịp được cộng lại.
class Note extends RefCounted:
	var unit: int = -1
	var tone: Tone = Tone.HIT
	var amount: int = 0
	## Chữ của trạng thái hoặc phản ứng, đã gồm số máu mất khi bỏng.
	var mark: String = ""

	func number() -> String:
		if tone == Tone.BLOCKED or tone == Tone.DODGED or tone == Tone.MARK:
			return ""
		return ("+" if tone == Tone.HEAL else "-") + I18n.number(amount)

	func word() -> String:
		match tone:
			Tone.CRIT:
				return I18n.t("ui.replay.crit")
			Tone.COUNTER:
				return I18n.t("ui.replay.counter")
			Tone.BLOCKED:
				return I18n.t("ui.replay.blocked")
			Tone.DODGED:
				return I18n.t("ui.replay.dodged")
			Tone.MARK:
				return mark
		return ""

## Đơn vị trong trận: đội mình trước theo thứ tự `battle.team`, rồi kẻ địch.
var battle: BattleState
var stage: PveCatalog.Stage
var team_size: int = 0
var hp: PackedInt32Array = []
var hp_max: PackedInt32Array = []
var moves: Array[Move] = []
var _next: int = 0


func _init(p_battle: BattleState) -> void:
	battle = p_battle
	stage = PveCatalog.p1().stage(battle.stage_id)
	team_size = battle.team.size()
	restart()
	_read_moves()


func restart() -> void:
	_next = 0
	hp_max = []
	for id: String in battle.team:
		hp_max.append(battle.hp_max.get(id, 1))
	if battle.enemy_maxima.is_empty():
		hp_max.append(battle.enemy_hp_max)
	else:
		hp_max.append_array(battle.enemy_maxima)
	hp = hp_max.duplicate()


## Thắng hoặc hết giờ thì hết trận; cả đội gục thì dừng một giây sau cú cuối.
func end_tick() -> int:
	var end: int = battle.seconds * TICKS_PER_SECOND
	if not battle.win and not battle.timeout and not battle.events.is_empty():
		end = mini(end, battle.events[-1].tick + TICKS_PER_SECOND)
	return end


## Áp các sự kiện tới hết [param tick] và trả chúng về để vẽ. Đòn trúng đơn vị đã gục bị bỏ qua.
func advance(tick: int) -> Array[BattleState.Event]:
	var out: Array[BattleState.Event] = []
	while _next < battle.events.size() and battle.events[_next].tick <= tick:
		var event: BattleState.Event = battle.events[_next]
		_next += 1
		var unit: int = target_of(event)
		if unit < 0 or unit >= hp.size() or hp[unit] == 0:
			continue
		if event.defeat:
			hp[unit] = 0
		elif not event.cast:
			hp[unit] = clampi(hp[unit] + (event.amount if event.heal else -event.amount), 0, hp_max[unit])
		out.append(event)
	return out


func actor_of(event: BattleState.Event) -> int:
	var enemy: int = event.enemy_actor_index if event.enemy_actor_index >= 0 else event.enemy_index
	return _unit(event.actor, enemy)


func target_of(event: BattleState.Event) -> int:
	return _unit(event.target, event.enemy_index)


func foes_standing() -> int:
	var count: int = 0
	for i: int in range(team_size, hp.size()):
		if hp[i] > 0:
			count += 1
	return count


func foe_count() -> int:
	return hp.size() - team_size


## Ô 0–4 của đơn vị trên sân nhà của nó.
func slot_of(unit: int) -> int:
	if unit >= team_size:
		return unit - team_size
	var portrait: BattleState.Portrait = battle.portraits.get(battle.team[unit])
	return portrait.slot if portrait != null else unit


## Chỗ đứng trên sân, gốc ở giữa sân, trên vạch chia hai đội. Đội mình bên trái.
func place(unit: int) -> Vector2:
	var enemy: bool = unit >= team_size
	var count: int = foe_count() if enemy else team_size
	var slot: int = slot_of(unit)
	# Cột tính từ vạch giữa sân, hàng tính từ hàng giữa.
	var column: int = 1 if slot < 3 else 2
	var row: int = 1 - (slot - 3) * 2
	if count == 1:
		row = 0
	elif count == 2 and slot < 2:
		row = 1 - slot * 2
	elif slot < 3:
		row = 1 - slot
		# Hàng trước xếp hình mũi nhọn để ba đơn vị không che nhau.
		column -= 1 if slot == 1 else 0
	return Vector2((column + 0.5) * (1 if enemy else -1), row) * CELL


## Tổng gây, nhận và hồi của từng rồng, cộng từ nhật ký.
static func contributions(source: BattleState) -> Dictionary[String, Contribution]:
	var out: Dictionary[String, Contribution] = {}
	for id: String in source.team:
		out[id] = Contribution.new()
	for event: BattleState.Event in source.events:
		if event.cast:
			continue
		var actor: Contribution = out.get(event.actor)
		var target: Contribution = out.get(event.target)
		if event.heal:
			if actor != null and target != null:
				actor.healed += event.amount
		elif actor != null and target == null:
			actor.dealt += event.amount
		elif target != null and actor == null:
			target.taken += event.amount
	return out


## Số nổi của các sự kiện vừa trả về từ [method advance]. Đòn bị khiên đỡ hết chỉ có chữ khi nhịp đó không mất máu.
func notes(events: Array[BattleState.Event]) -> Array[Note]:
	var out: Array[Note] = []
	for event: BattleState.Event in events:
		var mark: String = StatusRules.caption(event) if StatusRules.is_mark(event) else ""
		if event.cast and mark.is_empty():
			continue
		var tone: Tone = Tone.HIT
		if not mark.is_empty():
			tone = Tone.MARK
		elif event.heal:
			tone = Tone.HEAL
		elif event.skill_id == DODGE:
			tone = Tone.DODGED
		elif event.amount == 0:
			tone = Tone.BLOCKED
		elif event.crit:
			tone = Tone.CRIT
		elif event.counter:
			tone = Tone.COUNTER
		if tone == Tone.HEAL and event.amount == 0:
			continue
		var unit: int = target_of(event)
		var found: Note = null
		for note: Note in out:
			if note.unit == unit and note.tone == tone and note.mark == mark:
				found = note
		if found == null:
			found = Note.new()
			found.unit = unit
			found.tone = tone
			found.mark = mark
			out.append(found)
		found.amount += event.amount
	var hurt: Dictionary[int, bool] = {}
	for note: Note in out:
		if note.tone <= Tone.COUNTER:
			hurt[note.unit] = true
	return out.filter(func(note: Note) -> bool: return note.tone != Tone.BLOCKED or not hurt.has(note.unit))


func _read_moves() -> void:
	var phases: int = 0
	for event: BattleState.Event in battle.events:
		# Trạng thái và phản ứng đi kèm một cú đánh, không phải lượt ra đòn riêng.
		if StatusRules.is_mark(event):
			continue
		var actor: int = actor_of(event)
		var target: int = target_of(event)
		if actor < 0 or target < 0:
			continue
		var support: bool = event.cast or event.heal
		var move: Move = null
		for i: int in range(moves.size() - 1, -1, -1):
			if moves[i].tick != event.tick:
				break
			if moves[i].actor == actor and moves[i].support == support and (moves[i].skill_id == REFLECT) == (event.skill_id == REFLECT):
				move = moves[i]
				break
		if move == null:
			move = Move.new()
			move.tick = event.tick
			move.actor = actor
			move.support = support
			moves.append(move)
			if support and event.skill_id.is_empty() and stage != null and phases < stage.boss_phases.size():
				move.phase = stage.boss_phases[phases]
				phases += 1
		# Đòn bị né ghi tên kỹ năng né của mục tiêu, không phải kỹ năng của người đánh.
		if event.skill_id != DODGE:
			move.skill_id = event.skill_id
		if not move.targets.has(target):
			move.targets.append(target)


func _unit(id: String, enemy_index: int) -> int:
	if id != "enemy":
		return battle.team.find(id)
	return team_size + enemy_index if enemy_index >= 0 and enemy_index < foe_count() else -1
