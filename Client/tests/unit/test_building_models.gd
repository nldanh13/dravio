extends TestCase
## Model công trình nhập từ .glb: mang ảnh màu riêng, nền không thủng dưới đất, trứng nằm gọn trong ổ, mỗi hệ một vỏ trứng, giàn giáo vừa ô đất.

const SOURCES: String = "res://art/buildings"


func test_imported_buildings_carry_their_own_picture() -> void:
	for def: Catalog.Building in Catalog.p1().buildings:
		if not FileAccess.file_exists("%s/%s.glb" % [SOURCES, def.id]):
			continue
		var model: MeshInstance3D = BuildingView.model(def.id)
		check(model.mesh.get_surface_count() <= 2, def.id + " takes too many draws")
		for part: int in model.mesh.get_surface_count():
			var skin: StandardMaterial3D = model.mesh.surface_get_material(part) as StandardMaterial3D
			check(skin != null and skin.albedo_texture != null, def.id + " has no picture")
		check(model.material_override == null, def.id + " hides its picture")
		check(model.mesh.get_aabb().position.y > -0.05, def.id + " sinks into the ground")
		model.free()


func test_the_egg_sits_inside_the_nest() -> void:
	var nest: AABB = (load(BuildingView.FOLDER + "BLD_003.res") as Mesh).get_aabb()
	var kinds: Array = Palette.ELEMENTS.keys() + [BuildingView.EGG_UNKNOWN]
	for kind: String in kinds:
		var egg: AABB = BuildingView.egg_mesh(kind).get_aabb()
		var placed: AABB = AABB(egg.position * BuildingView.EGG_SIZE + BuildingView.NEST, egg.size * BuildingView.EGG_SIZE)
		check(placed.position.y > 0.0 and placed.position.y < nest.end.y, kind + " egg floats")
		check(placed.size.x < nest.size.x * 0.4 and absf(placed.get_center().x) < 0.2 and absf(placed.get_center().z) < 0.2, kind + " egg is off the nest")


func test_every_footprint_has_a_scaffold_that_stays_on_its_plot() -> void:
	for def: Catalog.Building in Catalog.p1().buildings:
		var frame: Mesh = load("%sScaffold_%d.res" % [BuildingView.PROPS, def.footprint])
		check(frame != null, def.id + " has no scaffold")
		var box: AABB = frame.get_aabb()
		check(maxf(box.size.x, box.size.z) <= def.footprint and absf(box.position.y) < 0.05, def.id + " scaffold leaves its plot")


func test_wild_growth_fits_its_cells() -> void:
	for kind: Catalog.ObstacleKind in Catalog.p1().obstacles:
		if not ObstacleView.PICTURED.has(kind.id):
			continue
		var share: float = ObstacleView.PICTURED[kind.id][1]
		var mesh: ArrayMesh = ObstacleView.mesh(kind.id)
		check((mesh.surface_get_material(0) as StandardMaterial3D).albedo_texture != null, kind.id + " has no picture")
		check(maxf(mesh.get_aabb().size.x, mesh.get_aabb().size.z) * share <= kind.size, kind.id + " spills over its cells")
