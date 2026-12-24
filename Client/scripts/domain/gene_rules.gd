class_name GeneRules
extends RefCounted
## Gen của rồng (D07-Detail §2, §7): tám tiềm năng 0–10 và mười gen ngoại hình.
## Máy chủ chỉ gửi gen người chơi đã biết; phần còn lại phải phân tích, không đoán hộ.

const STUDY: String = "dragon.analyze_gene"
const LEVEL: String = "gene_analysis_level"
## Nghiên cứu cho rồng trưởng thành lộ hết tám tiềm năng.
const ALL: String = "potential_analysis"
## Dự báo con lúc lai: khoảng tiềm năng và tỉ lệ ngoại hình.
const FORECAST: String = "advanced_gene_prediction"
## Rồng trưởng thành lộ cả bộ gen.
const FULL: String = "complete_genome_analysis"
const UNLOCKS: Array[String] = [LEVEL, ALL, FORECAST, FULL]
## Số lần gieo thử của một dự báo, và phần bỏ ở mỗi đầu để còn 8 trên 10 con.
const SAMPLES: int = 600
const TAIL: float = 0.1
## Đứng sau mã gen ngoại hình: gen lặn mà nó che.
const HIDDEN: String = ":2"
## Đứng sau mã tiềm năng: khoảng ước lượng thấy từ lúc nở.
const RANGE: String = "~"
## Bốn tiềm năng đầu dùng khi chiến đấu, bốn cái sau khi làm việc.
const COMBAT: int = 4
const FOOD: int = 200
const SECONDS: int = 600

## Nút nghiên cứu mở từng cấp phân tích.
const TECHS: Array[String] = ["TEC_006", "TEC_017"]


class Study extends RefCounted:
	var gene: String = ""
	var end_at: int = 0


static func potentials() -> PackedStringArray:
	var names: Array = _rules()["potentials"]
	return PackedStringArray(names)


static func looks() -> PackedStringArray:
	var names: Dictionary = _rules()["looks"]
	return PackedStringArray(names.keys())


## Giá trị đã biết của một tiềm năng, -1 nếu chưa.
static func value(dragon: DragonState, gene: String) -> int:
	var known: String = dragon.known_genes.get(gene, "")
	return known.to_int() if known.is_valid_int() else -1


## Khoảng chứa giá trị khi mới chỉ biết ước lượng; rỗng nếu không biết gì.
static func hint(dragon: DragonState, gene: String) -> PackedInt32Array:
	var parts: PackedStringArray = (dragon.known_genes.get(gene + RANGE, "") as String).split("-")
	return PackedInt32Array([parts[0].to_int(), parts[1].to_int()]) if parts.size() == 2 else PackedInt32Array()


## Số đã biết, khoảng ước lượng, hoặc dấu hỏi.
static func value_text(dragon: DragonState, gene: String) -> String:
	var known: int = value(dragon, gene)
	if known >= 0:
		return str(known)
	var ends: PackedInt32Array = hint(dragon, gene)
	return "?" if ends.is_empty() else "%d–%d" % [ends[0], ends[1]]


static func stars(points: int) -> int:
	var steps: Array = _rules()["stars"]
	var out: int = 1
	while points > int(steps[out - 1]):
		out += 1
	return out


## Sao làm việc của rồng; chưa biết gen thì lấy sao của loài.
static func work_stars(dragon: DragonState, gene: String) -> int:
	var known: int = value(dragon, gene)
	if known >= 0:
		return stars(known)
	var species: Catalog.Species = Catalog.p1().species(dragon.species_id)
	return species.build if gene == "build" else species.work


## Rồng lai có tiềm năng riêng, nên số tính theo loài mới chỉ là ước chừng.
static func is_guess(dragon: DragonState, gene: String, state: IslandState) -> bool:
	return state.genome_enabled and not dragon.parent_ids.is_empty() and value(dragon, gene) < 0


static func is_hidden(gene: String) -> bool:
	return gene.ends_with(HIDDEN)


## Cấp phân tích mà gen này cần.
static func level_of(gene: String) -> int:
	return 2 if is_hidden(gene) else 1


## Những gen của rồng còn phân tích được, gen cấp 1 trước.
static func unknown(dragon: DragonState) -> PackedStringArray:
	var out: PackedStringArray = []
	var hidden: PackedStringArray = []
	for gene: String in potentials():
		if not dragon.known_genes.has(gene):
			out.append(gene)
	var looks: Dictionary = _rules()["looks"]
	for gene: String in looks:
		var dominant: String = looks[gene]
		if not dragon.known_genes.has(gene):
			out.append(gene)
		elif not dominant.is_empty() and dragon.known_genes[gene] == dominant and not dragon.known_genes.has(gene + HIDDEN):
			hidden.append(gene + HIDDEN)
	out.append_array(hidden)
	return out


## Gen ngoại hình đã biết, theo thứ tự trong GameData.
static func known_looks(dragon: DragonState) -> PackedStringArray:
	var out: PackedStringArray = []
	for gene: String in _rules()["looks"]:
		if dragon.known_genes.has(gene):
			out.append(gene)
	return out


static func look_text(dragon: DragonState, gene: String) -> String:
	var shown: String = I18n.t("ui.allele." + dragon.known_genes[gene])
	if not dragon.known_genes.has(gene + HIDDEN):
		return shown
	return I18n.t("ui.gene.carries", {"look": shown, "hidden": I18n.t("ui.allele." + dragon.known_genes[gene + HIDDEN])})


static func name_of(gene: String) -> String:
	var base: String = I18n.t("ui.gene." + gene.trim_suffix(HIDDEN))
	return I18n.t("ui.gene.hidden_of", {"name": base}) if is_hidden(gene) else base


static func cost(gene: String, state: IslandState) -> Dictionary[String, int]:
	var breed: Dictionary = Catalog.p1().rules["breed"]
	var eras: Array = breed["cost_era"]
	var factor: float = eras[ResearchRules.era(state) - 1]
	return {"food": roundi(FOOD * level_of(gene) * factor)}


static func seconds(gene: String) -> int:
	return SECONDS * level_of(gene)


## Mã lỗi khi chưa phân tích được gen này, rỗng nếu được.
static func error(dragon: DragonState, gene: String, state: IslandState) -> String:
	if not state.genome_enabled or ResearchRules.total(LEVEL, state) < level_of(gene):
		return "FEATURE_LOCKED"
	if state.gene_studies.has(dragon.id):
		return "BUSY"
	return "INSUFFICIENT" if state.balance("food") < cost(gene, state)["food"] else ""


## Khoảng tiềm năng mà khoảng 8 trên 10 con rơi vào. Gieo thử đúng cách máy chủ gieo (D07-Detail §3.2), chỉ từ số
## người chơi đã biết: tiềm năng còn là khoảng thì lấy đều trong khoảng. Hạt giống cố định nên xem lại vẫn vậy.
static func child_ranges(a: DragonState, b: DragonState) -> Dictionary[String, PackedInt32Array]:
	var genes: PackedStringArray = potentials()
	var ends: Array[PackedInt32Array] = []
	for gene: String in genes:
		for dragon: DragonState in [a, b] as Array[DragonState]:
			var known: int = value(dragon, gene)
			var span: PackedInt32Array = PackedInt32Array([known, known]) if known >= 0 else hint(dragon, gene)
			if span.is_empty():
				return {}
			ends.append(span)
	var budgets: Array = _rules()["budgets"]
	var sigma: float = _rules()["sigma"]
	var limits: PackedInt32Array = []
	var odds: Dictionary[String, int] = BreedRules.rarity_odds(a, b)
	var rng: RandomNumberGenerator = RandomNumberGenerator.new()
	rng.seed = 1
	for id: String in odds:
		for i: int in roundi(SAMPLES * odds[id] / 10000.0):
			limits.append(int(budgets[Rarity.index(id)]))
	var drawn: Array[PackedInt32Array] = []
	for gene: String in genes:
		drawn.append(PackedInt32Array())
	for limit: int in limits:
		var child: PackedInt32Array = []
		var sum: int = 0
		for i: int in genes.size():
			var first: PackedInt32Array = ends[i * 2]
			var second: PackedInt32Array = ends[i * 2 + 1]
			var middle: float = (rng.randi_range(first[0], first[1]) + rng.randi_range(second[0], second[1])) / 2.0
			child.append(clampi(floori(rng.randfn(middle, sigma) + 0.5), 0, 10))
			sum += child[i]
		while sum > limit:
			var top: int = 0
			for i: int in range(1, child.size()):
				if child[i] > child[top]:
					top = i
			child[top] -= 1
			sum -= 1
		for i: int in genes.size():
			drawn[i].append(child[i])
	var out: Dictionary[String, PackedInt32Array] = {}
	for i: int in genes.size():
		var sorted: PackedInt32Array = drawn[i]
		sorted.sort()
		var skip: int = floori(sorted.size() * TAIL)
		out[genes[i]] = PackedInt32Array([sorted[skip], sorted[-1 - skip]])
	return out


## Kiểu ngoại hình của con → phần vạn; rỗng khi còn chưa biết đủ hai alen của bố hoặc mẹ.
static func look_odds(a: DragonState, b: DragonState, gene: String) -> Dictionary[String, int]:
	var from_a: PackedStringArray = _alleles(a, gene)
	var from_b: PackedStringArray = _alleles(b, gene)
	var dominant: String = _rules()["looks"][gene]
	var out: Dictionary[String, int] = {}
	for left: String in from_a:
		for right: String in from_b:
			var shown: String = left
			if left != right:
				shown = dominant if not dominant.is_empty() else ("%s+%s" % [left, right] if left < right else "%s+%s" % [right, left])
			out[shown] = out.get(shown, 0) + 2500
	return out


static func _alleles(dragon: DragonState, gene: String) -> PackedStringArray:
	var known: String = dragon.known_genes.get(gene, "")
	if known.is_empty():
		return []
	if known.contains("+"):
		return known.split("+")
	if known != _rules()["looks"][gene]:
		return [known, known]
	var hidden: String = dragon.known_genes.get(gene + HIDDEN, "")
	return [] if hidden.is_empty() else PackedStringArray([known, hidden])


static func _rules() -> Dictionary:
	return Catalog.p1().rules["genes"]
