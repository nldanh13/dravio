import assert from 'node:assert/strict';
import test from 'node:test';
import { clientFrames } from '../rough-network.mjs';

const upgrade = Buffer.from('GET /island HTTP/1.1\r\nUpgrade: websocket\r\n\r\n');
const join = Buffer.from([0x82, 0x81, 0, 0, 0, 0, 10]);
const sync = Buffer.concat([Buffer.from([0x82, 0x80 | 34]), Buffer.alloc(4 + 34)]);
const pong = Buffer.from([0x8a, 0x80, 0, 0, 0, 0]);
const write = Buffer.concat([Buffer.from([0x82, 0xfe, 0, 158]), Buffer.alloc(4 + 158, 0x82)]);

test('lệnh đổi tên tách đầu 8 byte và thân 158 byte vẫn là một khung', () => {
  const read = clientFrames();
  read(upgrade);
  assert.deepEqual(read(write.subarray(0, 8)), []);
  assert.deepEqual(read(write.subarray(8)), [write]);
});

test('các khung đến cùng lúc hay từng byte đều giữ nguyên thứ tự', () => {
  const frames = [upgrade, join, sync, pong, write, write];
  const all = Buffer.concat(frames);
  assert.deepEqual(clientFrames()(all), frames);
  const read = clientFrames();
  assert.deepEqual([...all].flatMap(byte => read(Buffer.from([byte]))), frames);
});

test('kết nối xin chỗ HTTP chuyển thẳng và không ảnh hưởng kết nối WebSocket', () => {
  const http = clientFrames();
  const ws = clientFrames();
  const request = Buffer.from('POST /matchmake HTTP/1.1\r\n\r\n');
  assert.deepEqual(http(request), [request]);
  ws(upgrade);
  assert.deepEqual(ws(join), [join]);
  const body = Buffer.from('{}');
  assert.deepEqual(http(body), [body]);
});

test('dữ liệu ngoài định dạng của Godot được chuyển nguyên vẹn', () => {
  const read = clientFrames();
  read(upgrade);
  const other = Buffer.from([0x82, 0x02, 0, 1, 0, 0]);
  assert.deepEqual(read(Buffer.concat([join, other])), [join, other]);
  assert.deepEqual(read(pong), [pong]);
});
