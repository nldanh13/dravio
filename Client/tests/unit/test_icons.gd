extends TestCase


func test_everything_the_player_owns_has_a_picture() -> void:
	var catalog: Catalog = Catalog.p1()
	for species: Catalog.Species in catalog.species_list:
		check(Art.egg(species.id) != null, "egg " + species.id)
	for item: Catalog.Item in catalog.items:
		check(Art.item(item) != null, "item " + item.id)
	for recipe: Catalog.Recipe in catalog.recipes:
		check(recipe.gear.is_empty() or Art.gear(recipe.gear) != null, "gear " + recipe.gear)
	for kind: String in ["lock", "plus", "clock", "book", "star", "gem", "egg", "sword", "shield", "charm"]:
		check(Art.clay(kind) != null, "clay " + kind)
	check(Art.texture("fx.hatch.rays") != null, "hatch rays")
	equal(Art.egg("DRG_999") == null, true, "unknown egg")
	var orphans: int = Node.get_orphan_node_ids().size()
	var fallback: Control = UiKit.egg("DRG_999", 60)
	check(fallback is Glyph, "is drawn instead")
	if fallback != null:
		fallback.free()
	equal(Node.get_orphan_node_ids().size(), orphans, "egg fallback leaves no orphan nodes")
