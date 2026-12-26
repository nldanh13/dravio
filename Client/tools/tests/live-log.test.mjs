import assert from 'node:assert/strict';
import test from 'node:test';
import { verifyLiveLog } from '../live-log.mjs';

for (const [pass, expected] of [['return', 'live_session: OK'], ['ui', 'ui_walk: OK']]) {
  const check = output => verifyLiveLog(output, expected, pass);

  test(pass + ' cần đúng dòng xác nhận của cảnh', () => {
    check('WARNING: chậm\r\n' + expected + '\r\n');
    check(expected);
    for (const log of ['', 'chờ ' + expected, expected + '?', 'island_preload: OK'])
      assert.throws(() => check(log), /chưa kiểm xong/);
  });

  test(pass + ' phải thất bại cả khi lỗi xuất hiện sau xác nhận', () => {
    for (const error of ['ERROR: lỗi khi thoát', 'SCRIPT ERROR: lỗi gọi hàm']) {
      assert.throws(() => check(error + '\n' + expected), /gặp lỗi/);
      assert.throws(() => check(expected + '\r\n' + error), /gặp lỗi/);
    }
  });
}
