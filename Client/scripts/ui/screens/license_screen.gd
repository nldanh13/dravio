class_name LicenseScreen
extends GameWindow
## Giấy phép của phần mềm nguồn mở và phông chữ đi cùng game: tên bên trái, nguyên văn bên phải.

const FONTS: Dictionary[String, String] = {
	"Baloo 2": "res://assets/fonts/OFL-Baloo2.txt",
	"Nunito": "res://assets/fonts/OFL-Nunito.txt",
}

var _picked: String = "Godot Engine"
var _texts: Dictionary[String, String] = {}


func _init() -> void:
	super("ui.set.licenses")
	_texts = notices()


## Tên phần mềm hoặc phông chữ sang nguyên văn bản quyền và giấy phép của nó.
static func notices() -> Dictionary[String, String]:
	var out: Dictionary[String, String] = {"Godot Engine": Engine.get_license_text()}
	for font: String in FONTS:
		out[font] = FileAccess.get_file_as_string(FONTS[font])
	var licenses: Dictionary = Engine.get_license_info()
	for component: Dictionary in Engine.get_copyright_info():
		var name: String = component["name"]
		if out.has(name):
			continue
		var pages: PackedStringArray = []
		var used: PackedStringArray = []
		for part: Dictionary in component["parts"]:
			pages.append("© " + "\n© ".join(part["copyright"]) + "\n" + str(part["license"]))
			for id: String in licenses:
				if str(part["license"]).contains(id) and not used.has(id):
					used.append(id)
		for id: String in used:
			pages.append(str(licenses[id]))
		out[name] = "\n\n".join(pages)
	return out


func _render(_state: IslandState) -> void:
	UiKit.clear(body)
	var columns: HBoxContainer = UiKit.row(20)
	columns.size_flags_vertical = Control.SIZE_EXPAND_FILL
	body.add_child(columns)
	var list: VBoxContainer = UiKit.column(8)
	for name: String in _texts:
		var caption: Label = UiKit.paragraph(name, "NumberLabel", 200)
		var cell: Button = UiKit.cell(caption, _pick.bind(name), name == _picked)
		cell.custom_minimum_size.y = 64
		cell.accessibility_name = name
		list.add_child(cell)
	columns.add_child(UiKit.share(keep_scroll("names", list), 34))
	# Giấy phép là văn bản pháp lý tiếng Anh, giữ nguyên văn.
	var text: Label = UiKit.paragraph(_reflow(_texts[_picked]), "SoftLabel")
	columns.add_child(UiKit.share(UiKit.panel("CardPanel", UiKit.scroll(text)), 66))


## Nối các dòng bị ngắt cứng ở khoảng 80 ký tự để chữ chảy theo bề ngang màn; không đổi chữ nào.
static func _reflow(text: String) -> String:
	var out: String = ""
	var last: int = 0
	for line: String in text.replace("\r", "").split("\n"):
		out += (" " if last > 55 and not line.strip_edges().is_empty() and not line.begins_with("©") else "\n") + line
		last = line.length()
	return out.strip_edges()


func _pick(name: String) -> void:
	_picked = name
	render()
