extends TestCase
## Bản tiếng Anh: số ít và số nhiều, chính tả Mỹ (en-US), không sót chữ tiếng Việt.

## Câu có số rồi tới chữ tận cùng "s" nhưng không phải số lượng đếm được theo số đó.
const NOT_COUNTED: Array[String] = [
	"ui.arena.requires", "ui.codex.forms.unmet", "ui.fest.progress", "ui.forge.gift.weekly_progress", "ui.forge.merge.note",
	"ui.gear.weaker", "ui.godot.ach.goal.owned_species_discovered", "ui.godot.loss.left", "ui.land.done", "ui.scroll.locked",
	"ui.scroll.weekly_progress", "ui.scroll.weekly_ready", "ui.short.collect", "ui.work.block.Hungry", "ui.world.needs_scan", "ui.world.ruin_note",
]


func test_one_dragon_and_two_dragons() -> void:
	var before: String = I18n.locale
	I18n.locale = "en"
	equal(I18n.t("ui.wb.hungry", {"n": "1"}), "1 dragon hungry")
	equal(I18n.t("ui.wb.hungry", {"n": "2"}), "2 dragons hungry")
	equal(I18n.t("ui.wb.hungry", {"n": "0"}), "0 dragons hungry")
	equal(I18n.t("ui.wb.hungry", {"n": "11"}), "11 dragons hungry")
	equal(I18n.t("ui.quest.trig.build_steps_or_pve_win", {"n": "1"}), "Finish 1 build step or PvE win")
	equal(I18n.t("ui.result.tip_element", {"a": "1", "b": "3"}), "1 enemy is strong against 3 dragons")
	equal(I18n.t("ui.mail.claim_all_done", {"n": "3", "m": "1"}), "Claimed 3 letters · 1 needs opening")
	I18n.locale = "vi"
	equal(I18n.t("ui.wb.hungry", {"n": "1"}).contains("|"), false)
	I18n.locale = before


## Câu mới có số đếm phải viết cả hai dạng, và mỗi dạng phải đi kèm đúng tham số của nó.
func test_every_counted_word_has_both_forms() -> void:
	var counted: RegEx = RegEx.create_from_string("\\{[nmk]\\} (?:[a-z]+ ){0,2}[a-z]+s\\b")
	var forms: RegEx = RegEx.create_from_string("\\{(\\w+)\\|([^{}|]+)\\|([^{}|]+)\\}")
	var rows: Dictionary = (load(I18n.STRINGS) as JSON).data
	for key: String in rows:
		var vi: String = rows[key][0]
		var en: String = rows[key][1]
		check(not vi.contains("{") or not vi.contains("|"), key)
		check(counted.search(en) == null or NOT_COUNTED.has(key), "%s needs a singular: %s" % [key, en])
		for form: RegExMatch in forms.search_all(en):
			check(en.contains("{" + form.get_string(1) + "}"), key)
		check(not forms.sub(en, "", true).contains("|"), "%s has a broken form: %s" % [key, en])


func test_english_is_american_and_fully_translated() -> void:
	var vietnamese: RegEx = RegEx.create_from_string("[À-ÖØ-öø-ỹ]")
	var british: RegEx = RegEx.create_from_string("(?i)\\b(?:un)?(?:armour|colour|favour|harbour|honour|neighbour|practis|recognis|prioritis|specialis|centre\\b|grey\\b)")
	var seen: int = 0
	for file: String in ["strings", "catalog", "pve", "research", "story", "world"]:
		for pair: Array in _pairs((load("res://data/%s.json" % file) as JSON).data):
			seen += 1
			# Tên ngôn ngữ luôn viết bằng chính ngôn ngữ đó.
			check(vietnamese.search(pair[1]) == null or pair[1] == "Tiếng Việt", "Still Vietnamese in English: " + pair[1])
			check(british.search(pair[1]) == null, "British spelling: " + pair[1])
			check(not pair[1].contains("’"), "Curly apostrophe: " + pair[1])
	check(seen > 2500, "The texts were not read")


## Mọi cặp [tiếng Việt, tiếng Anh] trong một tệp dữ liệu.
func _pairs(node: Variant) -> Array[Array]:
	var out: Array[Array] = []
	if node is Array and node.size() == 2 and node[0] is String and node[1] is String:
		out.append(node)
	elif node is Array or node is Dictionary:
		for child: Variant in (node if node is Array else node.values()):
			out.append_array(_pairs(child))
	return out
