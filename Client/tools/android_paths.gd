extends SceneTree
## Ghi đường dẫn Android SDK và JDK vào cài đặt của Editor trên máy này. Được gọi từ build-android.mjs.


func _initialize() -> void:
	var settings: EditorSettings = EditorInterface.get_editor_settings()
	settings.set_setting("export/android/android_sdk_path", OS.get_environment("ANDROID_HOME"))
	settings.set_setting("export/android/java_sdk_path", OS.get_environment("JAVA_HOME"))
	settings.mark_setting_changed("export/android/android_sdk_path")
	quit()
