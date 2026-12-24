class_name BattleReplay
extends RefCounted
## Đọc nhật ký trận theo nhịp 10 bước mỗi giây: máu, ai đã gục, đóng góp. Không tính lại trận.

const TICKS_PER_SECOND: int = 10
const DODGE: String = "SKL_036"
const REFLECT: String = "SKL_005"

class Contribution extends RefCounted:
	var dealt: int = 0
	var taken: int = 0
	var healed: int = 0

## Đơn vị trong trận: đội mình trước theo thứ tự `battle.team`, rồi kẻ địch.
var battle: BattleState
var stage: PveCatalog.Stage
var team_size: int = 0
var hp: PackedInt32Array = []
var hp_max: PackedInt32Array = []
var _next: int = 0


func _init(p_battle: BattleState) -> void:
	battle = p_battle
	stage = PveCatalog.p1().stage(battle.stage_id)
	team_size = battle.team.size()
	restart()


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


## Chỗ đứng trên sân 12 × 8, gốc ở giữa sân. Đội mình bên trái.
func place(unit: int) -> Vector2:
	var enemy: bool = unit >= team_size
	var count: int = foe_count() if enemy else team_size
	var slot: int = slot_of(unit)
	var x: float = 3.85 if slot < 3 else 1.75
	var y: float = 5.3 - (slot - 3) * 2.6
	if count == 1:
		y = 4.0
	elif count == 2 and slot < 2:
		y = 5.45 - slot * 2.9
	elif slot < 3:
		y = 6.6 - slot * 2.6
		# Hàng trước xếp hình mũi nhọn để ba đơn vị không che nhau.
		x += 0.7 if slot == 1 else 0.0
	return Vector2((12.0 - x if enemy else x) - 6.0, y - 4.0)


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


## Chữ nổi của một sự kiện: tên kỹ năng, số và nhãn chí mạng hoặc khắc chế.
static func caption(event: BattleState.Event) -> String:
	if StatusRules.is_mark(event):
		return StatusRules.caption(event)
	var skill: Text2 = PveCatalog.p1().skill_name(event.skill_id)
	var parts: PackedStringArray = []
	if skill != null and event.skill_id != DODGE:
		parts.append(I18n.name_of(skill))
	if event.cast:
		return parts[0] if not parts.is_empty() else I18n.t("ui.replay.phase")
	if event.skill_id == DODGE and not event.heal:
		parts.append(I18n.t("ui.replay.dodged"))
	elif event.amount == 0 and not event.heal:
		parts.append(I18n.t("ui.replay.blocked"))
	else:
		parts.append(("+" if event.heal else "-") + I18n.number(event.amount))
	if event.crit:
		parts.append(I18n.t("ui.replay.crit"))
	elif event.counter:
		parts.append(I18n.t("ui.replay.counter"))
	return " ".join(parts)


func _unit(id: String, enemy_index: int) -> int:
	if id != "enemy":
		return battle.team.find(id)
	return team_size + enemy_index if enemy_index >= 0 and enemy_index < foe_count() else -1
