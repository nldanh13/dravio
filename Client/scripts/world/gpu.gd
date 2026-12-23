class_name Gpu
extends RefCounted
## Giới hạn của bộ dựng hình đang chạy.


## SwiftShader dựng hình bằng CPU, thường gặp trên máy ảo Android. Trên đó shader bóng nắng của Godot
## vượt giới hạn 261 vector uniform, và cảnh 3D có khử răng cưa MSAA không chép được ra màn hình.
static func is_software() -> bool:
	return RenderingServer.get_video_adapter_name().contains("SwiftShader")
