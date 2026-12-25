extends RefCounted
## Bàn chân Rồng Mộc nằm trên cùng xương với cẳng chân. Nếu giữ góc của
## lưới mẫu thì các ngón dài sẽ cắm xuống đất khi bước. Tính khóa riêng
## cho mẫu vẽ tay, không ghi vào thư viện chung của cả họ.

const FPS: float = 30.0
const CONTACTS: PackedStringArray = [
	"idle", "idle_restless", "idle_lazy", "walk", "walk_young", "walk_tired",
	"eat", "work", "attack", "happy", "defeat", "sleep", "sleep_left", "sleep_right",
	"play_pounce", "play_dodge", "shy_turn",
]
const JUMPS: PackedStringArray = ["happy", "play_pounce", "play_dodge"]
const PELVIS: NodePath = ^"Skeleton:pelvis"


static func fit(skeleton: Skeleton3D, shared: AnimationLibrary) -> AnimationLibrary:
	var fitted := AnimationLibrary.new()
	var hip := skeleton.get_bone_rest(skeleton.find_bone("pelvis")).origin.y
	for name: StringName in shared.get_animation_list():
		var source := shared.get_animation(name)
		var clip: Animation = source.duplicate()
		# Clip do họa sĩ đưa vào GLB đã có tư thế riêng.
		var adjust := CONTACTS.has(name) and not source.has_meta("from_glb")
		var lying := name.begins_with("sleep") or name == &"defeat"
		if adjust and (lying or name == &"idle_lazy"):
			# Bụng cách sàn khoảng 0,16 m. Thu biên độ hạ hông 0,24 m của
			# lưới mẫu, giữ nhịp thở và thời điểm ngã.
			var track := clip.find_track(PELVIS, Animation.TYPE_POSITION_3D)
			for i: int in clip.track_get_key_count(track):
				var at: Vector3 = clip.track_get_key_value(track, i)
				at.y = lerpf(hip, at.y, 0.66)
				clip.track_set_key_value(track, i, at)
		for side: String in ["fl", "fr", "hl", "hr"]:
			_foot(skeleton, source, clip, name, "leg_" + side, adjust, lying)
		fitted.add_animation(name, clip)
	return fitted


static func _foot(skeleton: Skeleton3D, source: Animation, clip: Animation, name: String, leg: String, adjust: bool, lying: bool) -> void:
	var lower := skeleton.find_bone(leg + "_lower")
	var path := NodePath("Skeleton:" + leg + "_lower")
	if clip.find_track(path, Animation.TYPE_POSITION_3D) >= 0:
		return
	var rest := skeleton.get_bone_rest(lower).origin
	var pos := clip.add_track(Animation.TYPE_POSITION_3D)
	clip.track_set_path(pos, path)
	if not adjust:
		# Trả chân về đúng chỗ khi chuyển từ bước đi sang clip khác.
		clip.position_track_insert_key(pos, 0.0, rest)
		return
	var knee := source.find_track(path, Animation.TYPE_ROTATION_3D)
	var rot := clip.find_track(path, Animation.TYPE_ROTATION_3D)
	for i: int in range(clip.track_get_key_count(rot) - 1, -1, -1):
		clip.track_remove_key(rot, i)
	# Từ hông qua ngực (chân trước) tới đùi. Các trục nghỉ đã được chuẩn hóa khi nhập.
	var offsets: Array[Vector3] = []
	var tracks: Array[int] = []
	var bone := skeleton.get_bone_parent(lower)
	while bone > 0:
		offsets.push_front(skeleton.get_bone_rest(bone).origin)
		var joint := NodePath("Skeleton:" + skeleton.get_bone_name(bone))
		tracks.push_front(source.find_track(joint, Animation.TYPE_ROTATION_3D))
		bone = skeleton.get_bone_parent(bone)
	# Khi đứng dậy, góc đùi quá rộng kéo bàn chân xuyên đất giữa hai tư thế.
	if lying or name == "idle_lazy":
		var upper := tracks[-1]
		for key: int in clip.track_get_key_count(upper):
			var angle: Quaternion = clip.track_get_key_value(upper, key)
			clip.track_set_key_value(upper, key, Quaternion.IDENTITY.slerp(angle, 0.35))
	var pelvis := clip.find_track(PELVIS, Animation.TYPE_POSITION_3D)
	var ankle := skeleton.get_bone_global_rest(lower).origin.y
	var frames := maxi(1, roundi(source.length * FPS))
	for frame: int in frames + 1:
		var t := source.length * frame / frames
		var hips := clip.position_track_interpolate(pelvis, t)
		var parent := Transform3D.IDENTITY
		for i: int in tracks.size():
			var turn := Basis(clip.rotation_track_interpolate(tracks[i], t))
			parent *= Transform3D(turn, hips if i == 0 else offsets[i])
		var bend := source.rotation_track_interpolate(knee, t)
		var at := parent * rest
		at.y = ankle
		if name.begins_with("walk"):
			# Chân gập ở nhịp nhấc, duỗi ở nhịp trụ.
			at.y += maxf(0.0, Basis(bend).y.z) * ankle * 0.6
		elif JUMPS.has(name):
			at.y += maxf(0.0, hips.y - offsets[0].y)
		# Đế song song mặt đất, giữ hướng bàn chân rồi đổi về hệ trục của đùi.
		var thigh := parent.basis.get_rotation_quaternion()
		var foot := thigh * bend
		var flat := Quaternion(foot * Vector3.UP, Vector3.UP) * foot
		clip.rotation_track_insert_key(rot, t, thigh.inverse() * flat)
		clip.position_track_insert_key(pos, t, parent.affine_inverse() * at)
