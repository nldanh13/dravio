class_name KinRules
extends RefCounted
## Quan hệ gia đình giữa những con rồng đang sống trên đảo (AN06 §4.2). Tính từ bố mẹ máy chủ gửi, chỉ để rồng quấn quýt nhau.


## Bố mẹ, con, anh chị em chung bố hoặc mẹ, và bạn đời (có con chung) của từng rồng trong [member IslandState.dragons].
static func circles(state: IslandState) -> Dictionary[String, PackedStringArray]:
	var out: Dictionary[String, PackedStringArray] = {}
	for dragon: DragonState in state.dragons:
		out[dragon.id] = PackedStringArray()
	var litters: Dictionary[String, PackedStringArray] = {}
	for herd: Array[DragonState] in [state.dragons, state.preserved]:
		for dragon: DragonState in herd:
			var parents: PackedStringArray = Lineage.known_parents(state, dragon.id)
			for parent: String in parents:
				_join(out, dragon.id, parent)
				for sibling: String in litters.get(parent, PackedStringArray()):
					_join(out, dragon.id, sibling)
				var litter: PackedStringArray = litters.get(parent, PackedStringArray())
				litter.append(dragon.id)
				litters[parent] = litter
			if parents.size() == 2:
				_join(out, parents[0], parents[1])
	return out


static func _join(out: Dictionary[String, PackedStringArray], a: String, b: String) -> void:
	if a == b or not out.has(a) or not out.has(b) or out[a].has(b):
		return
	out[a].append(b)
	out[b].append(a)
