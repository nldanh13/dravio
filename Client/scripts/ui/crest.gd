class_name Crest
extends Control
## Huy hiệu tròn ở đầu thanh tiêu đề: hình của màn trên nền kem, hai chiếc lá ôm sau vòng gỗ.

const SIDE: float = 64.0
## Hình của từng màn theo khóa tiêu đề. Màn không có tên ở đây thì không có huy hiệu.
const HUD: Dictionary[String, String] = {
	"ui.bag.title": "bag", "ui.catalog.title": "build", "ui.queue.title": "build", "ui.layout.title": "build", "ui.spec.title": "build",
	"ui.craft.title": "build", "ui.work.title": "build", "ui.work.sites": "build",
	"ui.codex.title": "codex", "ui.hud.main.dragons": "dragons", "ui.dpanel.profile": "dragons", "ui.show.title": "dragons",
	"ui.leader.title": "leader", "ui.mail.title": "mail", "ui.pve.title": "pve", "ui.pve.history": "pve", "ui.quest.title": "quest",
	"ui.set.title": "settings", "ui.set.faq": "settings", "ui.set.licenses": "settings", "ui.world.title": "world", "ui.land.title": "world",
	"ui.progress.title": "todo", "ui.story.title": "codex",
}
const GLYPHS: Dictionary[String, String] = {
	"ui.hatch.title": "egg", "ui.breed.title": "heart", "ui.core.title": "gem", "ui.research.title": "book", "ui.scroll.title": "book", "ui.reward.title": "star",
}
const TINTS: Dictionary[String, Color] = {"egg": Palette.HUNGER, "heart": Palette.HEALTH, "gem": Palette.ENERGY, "book": Palette.XP, "star": Palette.HONEY}


## Huy hiệu của màn, null nếu màn đó không có hình riêng.
static func of(title_key: String) -> Crest:
	if HUD.has(title_key):
		return Crest.new(UiKit.image(Art.hud(HUD[title_key]), SIDE * 0.62))
	if GLYPHS.has(title_key):
		return Crest.new(Glyph.new(GLYPHS[title_key], TINTS[GLYPHS[title_key]], SIDE * 0.6))
	return null


func _init(picture: Control) -> void:
	custom_minimum_size = Vector2(SIDE + 8, SIDE)
	mouse_filter = Control.MOUSE_FILTER_IGNORE
	add_child(picture)
	picture.set_anchors_and_offsets_preset(Control.PRESET_CENTER)


func _draw() -> void:
	var middle: Vector2 = size / 2
	var reach: float = SIDE / 2
	for turn: float in [-0.62, 0.62]:
		var way: Vector2 = Vector2.UP.rotated(turn)
		Leaves.leaf(self, middle + way * reach * 0.7, way.rotated(turn * 0.3) * reach * 0.78, 7.5, Palette.MOSS.darkened(0.25))
		Leaves.leaf(self, middle + way * reach * 0.7, way.rotated(turn * 0.3) * reach * 0.7, 5.5, Palette.MOSS.lightened(0.22), Palette.MOSS.darkened(0.1))
	draw_circle(middle + Vector2(0, 3), reach, Color(Palette.WOOD_DARK, 0.6), true, -1.0, true)
	draw_circle(middle, reach, Palette.WOOD_DARK, true, -1.0, true)
	draw_circle(middle, reach - 2, Palette.HONEY, true, -1.0, true)
	draw_circle(middle, reach - 5, Palette.HONEY_EDGE, true, -1.0, true)
	draw_circle(middle, reach - 6.5, Palette.CARD, true, -1.0, true)
