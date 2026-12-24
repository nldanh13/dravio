class_name GeneRules
extends RefCounted
## Gen của rồng (D07-Detail §2, §7): tám tiềm năng 0–10 và mười gen ngoại hình.
## Máy chủ chỉ gửi gen người chơi đã biết; phần còn lại phải phân tích, không đoán hộ.

const STUDY: String = "dragon.analyze_gene"
const LEVEL: String = "gene_analysis_level"
## Nghiên cứu cho rồng trưởng thành lộ hết tám tiềm năng.
const ALL: String = "potential_analysis"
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


static func _rules() -> Dictionary:
	return Catalog.p1().rules["genes"]
