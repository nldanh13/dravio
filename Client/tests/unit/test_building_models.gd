extends TestCase
## Model công trình nhập từ .glb: mang ảnh màu riêng, nền không thủng dưới đất, trứng nằm gọn trong ổ.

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
	var egg: AABB = (load(BuildingView.FOLDER + "DragonEgg.res") as Mesh).get_aabb()
	var placed: AABB = AABB(egg.position * BuildingView.EGG_SIZE + BuildingView.NEST, egg.size * BuildingView.EGG_SIZE)
	check(placed.position.y > 0.0 and placed.position.y < nest.end.y, "The egg floats")
	check(placed.size.x < nest.size.x * 0.4 and absf(placed.get_center().x) < 0.2 and absf(placed.get_center().z) < 0.2, "The egg is off the nest")
