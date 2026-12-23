class_name ReceiptText
extends RefCounted
## Một dòng báo kết quả cho biên nhận. Rỗng nếu màn hình đã tự nói lên kết quả.


static func of(receipt: CommandReceipt, state: IslandState) -> String:
	if not receipt.gear_enhanced.is_empty():
		return I18n.t("ui.toast.gear_enh_ok", {"n": str(receipt.gear_level)}) if receipt.gear_enhance_ok else I18n.t("ui.toast.gear_enh_fail")
	if not receipt.skill_learned.is_empty():
		return I18n.t("ui.toast.skill_learned", {"skill": _skill(receipt.skill_learned)})
	if not receipt.skill_upgraded.is_empty():
		return I18n.t("ui.toast.skill_up", {"skill": _skill(receipt.skill_upgraded), "n": str(receipt.skill_level)})
	if not receipt.craft_recipe.is_empty():
		var recipe: Catalog.Recipe = Catalog.p1().recipe(receipt.craft_recipe)
		return I18n.t("ui.toast.crafted", {"item": CraftRules.output_name(recipe), "n": str(recipe.qty * receipt.craft_qty)})
	if not receipt.roster_dragon.is_empty():
		return I18n.t("ui.toast.roster_active" if receipt.roster_destination == "active" else "ui.toast.roster_preserved", {"name": Lineage.name_of(state, receipt.roster_dragon)})
	if receipt.started_job != null and not state.account.tutorial_done:
		return ""
	if receipt.started_job != null and receipt.started_job.kind == JobState.Kind.BREED:
		return I18n.t("ui.toast.breed_started")
	var gains: PackedStringArray = []
	for id: String in receipt.balance_delta:
		if receipt.balance_delta[id] > 0:
			gains.append("+%s %s" % [I18n.number(receipt.balance_delta[id]), I18n.t("res." + id)])
	for id: String in receipt.item_delta:
		if receipt.item_delta[id] > 0:
			gains.append("+%s %s" % [I18n.number(receipt.item_delta[id]), I18n.name_of(Catalog.p1().item_name(id))])
	for egg: EggState in receipt.new_eggs:
		gains.append("+1 " + HatchScreen.egg_name(egg.species_id))
	if gains.size() > 4:
		return "%s  +%d" % ["  ".join(gains.slice(0, 3)), gains.size() - 3]
	return "  ".join(gains)


static func _skill(id: String) -> String:
	return I18n.name_of(Catalog.p1().skill(id).name)
