class_name Text2
extends RefCounted
## Tên hai ngôn ngữ do máy chủ hoặc catalog cấp.

var vi: String = ""
var en: String = ""


func _init(p_vi: String = "", p_en: String = "") -> void:
	vi = p_vi
	en = p_en if not p_en.is_empty() else p_vi


func for_locale(locale: String) -> String:
	return vi if locale == "vi" else en
