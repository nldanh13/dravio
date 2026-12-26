// Godot có thể ghi lỗi sau khi cảnh đã in xác nhận rồi vẫn thoát với mã 0.
export function verifyLiveLog(output, expected, pass) {
  const error = output.match(/^(?:SCRIPT )?ERROR:.*$/m);
  if (error) throw Error('Godot gặp lỗi ở lượt ' + pass + ' — ' + error[0]);
  if (!output.split(/\r?\n/).includes(expected))
    throw Error('Godot chưa kiểm xong lượt ' + pass);
}
