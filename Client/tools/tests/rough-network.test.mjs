import assert from 'node:assert/strict';
import { connect, createServer } from 'node:net';
import { setTimeout as delay } from 'node:timers/promises';
import { test } from 'node:test';
import { frameLength, roughNetwork } from '../rough-network.mjs';

const frame = size => Buffer.concat([size < 126 ? Buffer.from([0x82, 0x80 | size]) : Buffer.from([0x82, 0xfe, size >> 8, size & 255]), Buffer.alloc(4 + size)]);

test('độ dài khung WebSocket', () => {
  assert.equal(frameLength(frame(20)), 26);
  assert.equal(frameLength(frame(158).subarray(0, 8)), 166);
  assert.equal(frameLength(frame(300)), 308);
  assert.equal(frameLength(frame(300).subarray(0, 3)), 0);
});

const upgrade = Buffer.from('GET /island HTTP/1.1\r\nUpgrade: websocket\r\n\r\n');
const rename = frame(158); // 8 byte đầu và 158 byte thân, như lần đổi tên qua Godot.
const pong = Buffer.from([0x8a, 0x80, 0, 0, 0, 0]);

// Giới hạn thời gian chờ đóng kết nối để lỗi bỏ sót khung không treo cả lượt kiểm.
async function withRelay(troubles, run) {
  const server = createServer(socket => socket.on('error', () => {}).pipe(socket));
  await new Promise((done, fail) => server.once('error', fail).listen(0, '127.0.0.1', done));
  let rough;
  try {
    rough = await roughNetwork(server.address().port, troubles);
    const open = () => connect(rough.port, '127.0.0.1').setNoDelay(true).on('error', () => {});
    await run(open, rough.met);
  } finally {
    await rough?.stop();
    await new Promise(done => server.close(done));
  }
}

test('lệnh bị cắt làm nhiều gói hoặc dính với gói trước vẫn gặp trục trặc', async () => {
  for (const pieces of [
    [frame(200).subarray(0, 8), frame(200).subarray(8)],
    [Buffer.concat([frame(20), frame(200)])],
    [rename.subarray(0, 8), rename.subarray(8)],
    [Buffer.concat([frame(1), frame(34), pong, rename])],
  ]) {
    await withRelay(['before'], async (open, met) => {
      const client = open();
      // Khi cắt kết nối, Windows có thể báo ECONNRESET trước sự kiện close.
      const closed = new Promise(done => client.once('close', done));
      client.setTimeout(3000, () => client.destroy());
      client.write(upgrade);
      for (const piece of pieces) { await delay(30); client.write(piece); }
      await closed;
      assert.deepEqual(met, { before: 1 });
    });
  }
});

test('chuyển nguyên từng byte, giữ thứ tự khung và tách riêng kết nối xin chỗ', async () => {
  await withRelay([''], async (open, met) => {
    const http = open(), ws = open();
    const request = Buffer.from('POST /matchmake HTTP/1.1\r\nContent-Length: 2\r\n\r\n{}');
    const other = Buffer.from([0x82, 0x02, 0, 1]);
    const frames = Buffer.concat([upgrade, frame(1), frame(34), pong, rename, rename, other]);
    async function echoed(socket, expected) {
      const chunks = [];
      socket.setTimeout(3000, () => socket.destroy());
      let total = 0;
      for await (const chunk of socket) {
        chunks.push(chunk);
        total += chunk.length;
        if (total >= expected.length) break;
      }
      assert.deepEqual(Buffer.concat(chunks), expected);
    }
    const replies = Promise.all([echoed(http, request), echoed(ws, frames)]);
    http.write(request.subarray(0, -2));
    for (const byte of frames) ws.write(Buffer.from([byte]));
    http.write(request.subarray(-2));
    await replies;
    assert.deepEqual(met, {});
  });
});
