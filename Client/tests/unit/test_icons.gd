extends TestCase


func test_everything_the_player_owns_has_a_picture() -> void:
	var catalog: Catalog = Catalog.p1()
	for species: Catalog.Species in catalog.species_list:
		check(Art.egg(species.id) != null, "egg " + species.id)
	for item: Catalog.Item in catalog.items:
		check(Art.item(item) != null, "item " + item.id)
	for recipe: Catalog.Recipe in catalog.recipes:
		check(recipe.gear.is_empty() or Art.gear(recipe.gear) != null, "gear " + recipe.gear)
	equal(Art.egg("DRG_999") == null, true, "unknown egg")
	check(UiKit.egg("DRG_999", 60) is Glyph, "is drawn instead")
