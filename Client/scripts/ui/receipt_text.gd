class_name ReceiptText
extends RefCounted
## Một dòng báo kết quả cho biên nhận. Rỗng nếu màn hình đã tự nói lên kết quả, hoặc quà sẽ bật thành thẻ ([GainCards]).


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
	return ""


## Mọi thứ biên nhận vừa cho, để bật thành thẻ có hình.
static func gains(receipt: CommandReceipt) -> Array[Reward]:
	var out: Array[Reward] = []
	for id: String in receipt.balance_delta:
		_add(out, Reward.Kind.RESOURCE, id, receipt.balance_delta[id])
	for id: String in receipt.item_delta:
		_add(out, Reward.Kind.ITEM, id, receipt.item_delta[id])
	for egg: EggState in receipt.new_eggs:
		_add(out, Reward.Kind.EGG, egg.species_id, 1)
	return out


static func _add(out: Array[Reward], kind: Reward.Kind, id: String, qty: int) -> void:
	if qty <= 0:
		return
	var reward: Reward = Reward.new()
	reward.kind = kind
	reward.id = id
	reward.qty = qty
	out.append(reward)


## Quả trứng hiếm nhất nếu đáng mở bảng mừng, null nếu không.
static func rare_egg(receipt: CommandReceipt) -> EggState:
	var best: EggState = null
	for egg: EggState in receipt.new_eggs:
		if Rarity.index(egg.rarity) >= Rarity.index("Epic") and (best == null or Rarity.index(egg.rarity) > Rarity.index(best.rarity)):
			best = egg
	return best


static func _skill(id: String) -> String:
	return I18n.name_of(Catalog.p1().skill(id).name)
