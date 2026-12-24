class_name Lineage
extends RefCounted
## Tra bố mẹ của một rồng: rồng đang có trước, rồi tới hồ sơ phả hệ của rồng đã thả.


static func parents_of(state: IslandState, id: String) -> PackedStringArray:
	var owned: DragonState = state.any_dragon(id)
	if owned != null and not owned.parent_ids.is_empty():
		return owned.parent_ids
	return state.lineage[id].parent_ids if state.lineage.has(id) else PackedStringArray()



## Như [method parents_of], bỏ bố hoặc mẹ không rõ.
static func known_parents(state: IslandState, id: String) -> PackedStringArray:
	var out: PackedStringArray = []
	for parent: String in parents_of(state, id):
		if not parent.is_empty():
			out.append(parent)
	return out


## Tên hiển thị: tên riêng hoặc tên loài; loài chưa gặp thì giữ "???".
static func name_of(state: IslandState, id: String) -> String:
	var owned: DragonState = state.any_dragon(id)
	if owned != null:
		return owned.display_name(I18n.locale)
	var node: LineageNode = state.lineage.get(id)
	if node == null or CodexRules.status(node.species_id, state) == CodexRules.Status.UNKNOWN:
		return I18n.t("ui.codex.unknown")
	var species: Catalog.Species = Catalog.p1().species(node.species_id)
	return node.name if not node.name.is_empty() or species == null else I18n.name_of(species.name)


static func children_of(state: IslandState, id: String) -> Array[DragonState]:
	var out: Array[DragonState] = []
	for list: Array[DragonState] in [state.dragons, state.preserved]:
		for dragon: DragonState in list:
			if dragon.id != id and dragon.parent_ids.has(id):
				out.append(dragon)
	return out
