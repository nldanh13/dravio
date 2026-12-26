class_name Palette
extends RefCounted
## Bảng màu giấy ấm (ART_BIBLE §5, skin wings_v2). Màn hình lấy màu ở đây, không viết mã màu rời.

const PANEL: Color = Color("fff8e7")
const RAISED: Color = Color("f3e0ba")
## Mặt nút phụ và chân nút. Đậm hơn thẻ để nút không chìm vào nền.
const BUTTON: Color = Color("f7d796")
const BUTTON_EDGE: Color = Color("cd9750")
## Mặt giấy trong khung gỗ, thẻ sáng nổi trên giấy, và ô chạm được trong lưới.
const PAPER: Color = Color("f6e7c6")
const CARD: Color = Color("fffaf0")
const CELL: Color = Color("fdefd0")
const SHUT: Color = Color("e6d9bf")
const SCRIM: Color = Color("2b1d128c")
const TEXT: Color = Color("3d2a1b")
const TEXT_SOFT: Color = Color("6a503a")
const TEXT_FAINT: Color = Color("735b46")
const TEXT_SCENE: Color = Color("ffffff")
const TEXT_WOOD: Color = Color("fff6df")
const BRAND: Color = Color("a35c00")
const HONEY: Color = Color("ffcf55")
const HONEY_EDGE: Color = Color("a5681b")
const SELECTED: Color = Color("ffe3a3")
const MOSS: Color = Color("5e8b4f")
const SUCCESS_TEXT: Color = Color("25703f")
const DANGER: Color = Color("c2412d")
const DANGER_TEXT: Color = Color("b5331f")
const WOOD: Color = Color("b98148")
const WOOD_DARK: Color = Color("7a4e26")
const PLANK: Color = Color("e8c692")
const TOAST: Color = Color("3d2a1bee")
const HUNGER: Color = Color("e39a3b")
const ENERGY: Color = Color("3f97c4")
const HEALTH: Color = Color("d65a4a")
const XP: Color = Color("8a6bd1")
## Biển, cát và cỏ của bản đồ ải.
const SEA: Color = Color("8fd0d3")
## Viền chữ trắng trên biển của màn khởi động.
const SEA_DEEP: Color = Color("1a5478")
const SEA_FOAM: Color = Color("c9ecea")
const SAND: Color = Color("f3dca6")
const GRASS: Color = Color("b5d487")
const GRASS_DARK: Color = Color("8fbb68")
## Cỏ của bốn vùng cảnh trên quần đảo, từ bến ra khơi.
const AREAS: Array[Color] = [Color("b5d487"), Color("cfdfa0"), Color("93c7a8"), Color("9db3b8")]
## Mười ba mùa của lịch sự kiện, theo thứ tự trong năm.
const SEASONS: Array[Color] = [
	Color("8fc06a"), Color("f0a3bd"), Color("5c9fb8"), Color("f0987e"), Color("6fc4b8"), Color("f2a84e"), Color("5f7d5a"),
	Color("dca640"), Color("5a679c"), Color("d9743c"), Color("8c9db5"), Color("4d6fa8"), Color("9cc9de"),
]
const HOLIDAYS: Dictionary[String, Color] = {
	"new_year": Color("4a5a9c"), "tet": Color("cf4636"), "valentine": Color("e87a97"), "mid_autumn": Color("d99a3c"), "halloween": Color("6d5a9e"), "christmas": Color("4f8f62"),
}
const STORM: Color = Color("5f8fc4")
const FOG: Color = Color("eef3f1")
const BOOT: Color = Color("f5e6c8")
const RARITY: Dictionary[String, Color] = {
	"Common": Color("7d7063"),
	"Uncommon": Color("2e8b57"),
	"Rare": Color("2c7fc0"),
	"Epic": Color("7e4fc9"),
	"Legendary": Color("ad6b08"),
	"Mythic": Color("c9417a"),
	"Primordial": Color("a87400"),
}
const SHADOW: Color = Color("4a2c1233")
## Màu nguyên tố của game, dùng cho viền, tia đòn và thân kẻ địch.
const ELEMENTS: Dictionary[String, Color] = {
	"fire": Color("e8572a"), "wood": Color("5ba84a"), "earth": Color("a0703f"), "lightning": Color("8a5cf5"), "water": Color("2e86de"),
	"ice": Color("9ed8f0"), "wind": Color("7fd3a6"), "light": Color("ffe08a"), "dark": Color("3b2f5c"),
}
