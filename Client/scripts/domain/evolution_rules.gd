class_name EvolutionRules
extends RefCounted
## Ba bậc tiến hóa đầu (D08-Detail, S38): mỗi lần một rồng, không tăng tốc, hủy nhận lại một nửa tài nguyên và đủ vật phẩm.
## Cấp, EXP, kỹ năng và kích thước giữ nguyên; hình mới cộng chỉ số và nâng trần cấp.
## Đổi sang nhánh kia cùng bậc tốn nửa giá bậc đó. Cả đời mỗi rồng có số lượt giới hạn, mở thêm bằng Tinh hoa (D08-Detail §5, §6).

const START: String = "UI_evolve_confirm"
const CANCEL: String = "UI_evolve_cancel"
const CLAIM: String = "UI_evolve_claim"
const QUEUE: String = "evolve.queue"
const UNQUEUE: String = "evolve.unqueue"
const SWITCH: String = "UI_evolve_change_branch"
const EXTEND: String = "UI_evolve_add_attempt"
const SWITCH_SECONDS: int = 12 * 3600
const SWITCH_REST_DAYS: int = 7
const QUEUE_SLOTS: String = "evolution_queue_slots"
const QUEUE_BASE: int = 1
const QUEUE_MAX: int = 3

enum Met { NO, YES, UNKNOWN }

class Running extends RefCounted:
	var dragon: String = ""
	var node: String = ""
	var end_at: int = 0

class Need extends RefCounted:
	var id: String = ""
	var text: String = ""
	var met: Met = Met.NO

	func _init(p_id: String, p_text: String, p_met: Met) -> void:
		id = p_id
		text = p_text
		met = p_met


## Có tab Tiến hóa hay không: máy chủ mở tính năng, hoặc rồng đã có hình mới hay đang đổi hình từ trước.
static func is_shown(dragon: DragonState, state: IslandState) -> bool:
	return state.dragon(dragon.id) != null and (state.evolution_enabled or not dragon.form.is_empty() or dragon.evolving)


## Hai nhánh đầu của một loài.
static func branches(species_id: String) -> Array[Catalog.Evolution]:
	return Catalog.p1().evolutions.filter(func(node: Catalog.Evolution) -> bool: return node.species_id == species_id and node.tier == 1)


## Hình tiếp theo của một hình, null nếu đây là bậc cao nhất.
static func following(form: String) -> Catalog.Evolution:
	for node: Catalog.Evolution in Catalog.p1().evolutions:
		if not form.is_empty() and node.from == form:
			return node
	return null


## Những hình rồng có thể chọn ngay sau hình đang có; từ bậc hai chỉ có một vì nhánh đã chọn từ bậc đầu.
static func choices(dragon: DragonState) -> Array[Catalog.Evolution]:
	if dragon.form.is_empty():
		return branches(dragon.species_id)
	var out: Array[Catalog.Evolution] = []
	var next: Catalog.Evolution = following(dragon.form)
	if next != null:
		out.append(next)
	return out


## Máy chủ có nhận lệnh tiến hóa thành hình này không.
static func is_open(node: Catalog.Evolution, state: IslandState) -> bool:
	match node.tier:
		1: return state.evolution_enabled
		2: return state.second_forms_enabled
	return state.third_forms_enabled


## Số bậc còn lên được sau hình này trên máy chủ này.
static func tiers_ahead(node: Catalog.Evolution, state: IslandState) -> int:
	var next: Catalog.Evolution = following(node.id)
	return 0 if next == null or not is_open(next, state) else 1 + tiers_ahead(next, state)


## Số lần rồng đã tiến hóa.
static func steps(dragon: DragonState) -> int:
	return 0 if dragon.form.is_empty() else Catalog.p1().evolution(dragon.form).tier


## Phần trăm một hình cộng vào chỉ số, gồm cả các hình trước nó.
static func gained(form: String, stat: String) -> int:
	var out: int = 0
	var node: Catalog.Evolution = Catalog.p1().evolution(form)
	while node != null:
		out += node.gains.get(stat, 0)
		node = Catalog.p1().evolution(node.from)
	return out


## Tên của thứ tiến hóa thành [param node]: loài, hoặc hình bậc trước.
static func before(node: Catalog.Evolution) -> String:
	return I18n.name_of(Catalog.p1().species(node.species_id).name) if node.from.is_empty() else name_of(node.from)


static func name_of(node_id: String) -> String:
	return I18n.name_of(Catalog.p1().evolution(node_id).name)


## Hình cùng bậc ở nhánh kia; null khi rồng chưa tiến hóa.
static func other_branch(dragon: DragonState) -> Catalog.Evolution:
	for node: Catalog.Evolution in Catalog.p1().evolutions:
		if node.species_id == dragon.species_id and is_switch(dragon, node):
			return node
	return null


## Từ hình đang có sang [param node] là đổi nhánh chứ không phải lên bậc.
static func is_switch(dragon: DragonState, node: Catalog.Evolution) -> bool:
	return not dragon.form.is_empty() and node.id != dragon.form and node.tier == steps(dragon)


## [param change]: giá đổi nhánh, bằng nửa giá của bậc.
static func cost(node: Catalog.Evolution, change: bool = false) -> Dictionary[String, int]:
	var out: Dictionary[String, int] = {}
	var row: Dictionary = _tier(node.tier)["cost"]
	for id: String in row:
		out[id] = int(row[id]) / (2 if change else 1)
	return out


## Vật phẩm phải bỏ ra cùng với tài nguyên; hủy thì nhận lại đủ.
## Một món không chia đôi được nên đổi nhánh không lấy vật phẩm.
static func items(node: Catalog.Evolution, change: bool = false) -> Dictionary[String, int]:
	var out: Dictionary[String, int] = {}
	if change:
		return out
	var row: Dictionary = _tier(node.tier).get("items", {})
	for id: String in row:
		out[id] = int(row[id])
	return out


static func refund(node: Catalog.Evolution, change: bool = false) -> Dictionary[String, int]:
	var out: Dictionary[String, int] = cost(node, change)
	for id: String in out:
		out[id] /= 2
	return out


## Quà cho lần đầu đảo có hình này (D08-Detail §8): EXP cho chính con rồng đó, mảnh Tinh hoa, thêm một Tinh hoa nếu cũng là
## hình đầu tiên của cả bậc. Rỗng khi máy chủ không mở quà hoặc hình đã từng có.
static func gifts(node: Catalog.Evolution, state: IslandState) -> Array[Reward]:
	var out: Array[Reward] = []
	if not state.form_gifts_enabled or CodexRules.is_reached(node.id, state):
		return out
	var row: Dictionary = _rules()["gifts"]
	out.append(_gift(Reward.Kind.RESOURCE, "dragon_xp", int(row["xp"][node.tier - 1])))
	out.append(_gift(Reward.Kind.ITEM, row["form"][0] as String, int(row["form"][1])))
	if not Catalog.p1().evolutions.any(func(other: Catalog.Evolution) -> bool: return other.tier == node.tier and CodexRules.is_reached(other.id, state)):
		out.append(_gift(Reward.Kind.ITEM, row["tier"][0] as String, int(row["tier"][1])))
	return out


static func _gift(kind: Reward.Kind, id: String, qty: int) -> Reward:
	var out: Reward = Reward.new()
	out.kind = kind
	out.id = id
	out.qty = qty
	return out


static func seconds(node: Catalog.Evolution, change: bool = false) -> int:
	return SWITCH_SECONDS if change else int(_tier(node.tier)["seconds"])


static func cap_bonus() -> int:
	return int(_rules()["cap"])


## Tổng số lượt cả đời của con rồng này, gồm cả lượt đã mở thêm.
static func attempts(dragon: DragonState) -> int:
	return int(_rules()["attempts"]) + dragon.extra_tries


static func attempts_left(dragon: DragonState) -> int:
	return attempts(dragon) - steps(dragon) - dragon.switches


## Số lượt mở thêm nhiều nhất cho mỗi rồng.
static func extra_max() -> int:
	return int(_rules()["extra"])


static func essence() -> String:
	return _rules()["essence"]


static func can_extend(dragon: DragonState, state: IslandState) -> bool:
	return state.branches_enabled and dragon.extra_tries < extra_max()


static func level_cap(dragon: DragonState) -> int:
	var caps: Array = _rules()["caps"]
	return int(caps[Rarity.index(dragon.rarity)]) + cap_bonus() * steps(dragon)


static func min_hq(tier: int) -> int:
	return int(_tier(tier)["hq"])


static func needs(dragon: DragonState, node: Catalog.Evolution, state: IslandState) -> Array[Need]:
	var hq: int = min_hq(node.tier)
	var level: int = int(_tier(node.tier)["level"])
	var age: DragonState.Age = int(_tier(node.tier)["age"]) as DragonState.Age
	var out: Array[Need] = [
		Need.new("hq", I18n.t("ui.evo.need.hq", {"n": str(hq)}), _met(state.account.hq_level >= hq)),
		Need.new("level", I18n.t("ui.evo.need.level", {"n": str(level)}), _met(dragon.level >= level)),
		Need.new("age", I18n.t("ui.evo.need.adult" if age == DragonState.Age.ADULT else "ui.evo.need.age"), _met(dragon.age >= age)),
	]
	# Bậc hai không đòi gen riêng, nhưng muốn sang nhánh này thì phải đủ gen đã mở ra nó từ bậc đầu.
	var gene: Catalog.Evolution = node
	while is_switch(dragon, node) and gene.gene.is_empty() and not gene.from.is_empty():
		gene = Catalog.p1().evolution(gene.from)
	if not gene.gene.is_empty():
		var fit: Met = _fits(dragon, gene)
		out.append(Need.new("gene", I18n.t("ui.evo.need.gene_unknown" if fit == Met.UNKNOWN else "ui.evo.need.gene",
				{"name": GeneRules.name_of(gene.gene), "n": str(gene.least)}), fit))
	var skill: int = int(_tier(node.tier)["skill"])
	if skill > 0:
		out.append(Need.new("skill", I18n.t("ui.evo.need.skill", {"n": str(skill)}), _met(dragon.skills.any(func(known: DragonState.Skill) -> bool: return known.level >= skill))))
	if _tier(node.tier).has("lineage"):
		out.append(Need.new("lineage", I18n.t("ui.evo.need.lineage"), _met(state.heirs.has(dragon.id))))
	return out


## Con của cặp này có huyết thống cho bậc ba không, nếu bắt đầu lai ngay lúc này. Bố mẹ có huyết thống mà không còn thấy tổ tiên
## thì chưa chắc: chỉ máy chủ biết tổ tiên cách mấy đời.
static func child_descends(a: DragonState, b: DragonState, state: IslandState) -> Met:
	var line: PackedStringArray = a.parent_ids + b.parent_ids
	line.append_array([a.id, b.id])
	for id: String in line:
		var elder: DragonState = state.any_dragon(id)
		if elder != null and steps(elder) >= 2:
			return Met.YES
	return Met.UNKNOWN if state.heirs.has(a.id) or state.heirs.has(b.id) else Met.NO


## Tiềm năng nhánh này cần; -1 khi rồng lai chưa lộ gen đó.
static func potential(dragon: DragonState, node: Catalog.Evolution) -> int:
	var known: int = GeneRules.value(dragon, node.gene)
	return known if known >= 0 or not dragon.parent_ids.is_empty() else node.base


## Khoảng ước lượng nằm hẳn một bên mức cần thì cũng đủ để trả lời.
static func _fits(dragon: DragonState, node: Catalog.Evolution) -> Met:
	var points: int = potential(dragon, node)
	if points >= 0:
		return _met(points >= node.least)
	var ends: PackedInt32Array = GeneRules.hint(dragon, node.gene)
	if ends.is_empty() or ends[0] < node.least and ends[1] >= node.least:
		return Met.UNKNOWN
	return _met(ends[0] >= node.least)


## Rồng đang đổi hình hoặc đã xong mà chưa nhận; null nếu không.
static func running_of(dragon: DragonState, state: IslandState) -> Running:
	if state.evolution != null and state.evolution.dragon == dragon.id:
		return state.evolution
	for item: Running in state.evolution_ready:
		if item.dragon == dragon.id:
			return item
	return null


## Chỗ trong hàng chờ tiến hóa, từ 0; -1 nếu không xếp hàng.
static func place_of(dragon: DragonState, state: IslandState) -> int:
	return state.evolution_queue.find_custom(func(item: Running) -> bool: return item.dragon == dragon.id)


static func queue_capacity(state: IslandState) -> int:
	return mini(QUEUE_MAX, QUEUE_BASE + ResearchRules.total(QUEUE_SLOTS, state))


## Đang có rồng khác tiến hóa hoặc chờ trước, nên phải xếp hàng.
static func must_wait(state: IslandState) -> bool:
	return state.evolution != null or not state.evolution_queue.is_empty()


## Mọi rồng đã tới giờ nhận hình mới.
static func finished(state: IslandState, now: int) -> Array[Running]:
	var out: Array[Running] = state.evolution_ready.duplicate()
	if state.evolution != null and state.evolution.end_at <= now:
		out.append(state.evolution)
	return out


## Lý do chưa bắt đầu được, rỗng nếu được. Yêu cầu chưa đạt đã nằm trong danh sách nên chỉ khóa nút, không nhắc lại.
static func reason(dragon: DragonState, node: Catalog.Evolution, state: IslandState) -> String:
	var change: bool = is_switch(dragon, node)
	if attempts_left(dragon) < 1:
		return I18n.error_text("NO_EVOLUTION_ATTEMPT")
	if change and must_wait(state):
		return I18n.t("ui.evo.switch.busy")
	if must_wait(state):
		if state.evolution_queue.size() >= queue_capacity(state):
			return I18n.t("ui.evo.queue_full", {"n": str(queue_capacity(state))})
	elif dragon.task != null:
		return I18n.error_text("DRAGON_BUSY")
	return shortage(node, state, change)


## Còn thiếu gì để trả giá, rỗng nếu đủ; thiếu tài nguyên thì nói trước, đủ rồi mới tới vật phẩm.
static func shortage(node: Catalog.Evolution, state: IslandState, change: bool = false) -> String:
	var short: String = BuildRules.missing_text(cost(node, change), state)
	var price: Dictionary[String, int] = items(node, change)
	for id: String in price:
		if short.is_empty() and state.item_count(id) < price[id]:
			short = I18n.t("ui.bld.short", {"what": "%d %s" % [price[id] - state.item_count(id), I18n.name_of(Catalog.p1().item(id).name)]})
	return short


## Còn bao nhiêu giây nữa mới được đổi nhánh lại, 0 nếu được ngay.
static func switch_wait(dragon: DragonState, now: int) -> int:
	return maxi(0, dragon.next_switch_at - now)


static func can_start(dragon: DragonState, node: Catalog.Evolution, state: IslandState, now: int = 0) -> bool:
	var way: bool = dragon.form == node.from
	if is_switch(dragon, node):
		way = state.branches_enabled and switch_wait(dragon, now) == 0
	return is_open(node, state) and way and reason(dragon, node, state).is_empty() and \
			needs(dragon, node, state).all(func(need: Need) -> bool: return need.met != Met.NO)


static func _met(value: bool) -> Met:
	return Met.YES if value else Met.NO


static func _tier(tier: int) -> Dictionary:
	return _rules()["tiers"][tier - 1]


static func _rules() -> Dictionary:
	return Catalog.p1().rules["evolution"]
