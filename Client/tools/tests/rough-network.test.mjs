import assert from 'node:assert/strict';
import { connect, createServer } from 'node:net';
import { test } from 'node:test';
import { frameLength, roughNetwork } from '../rough-network.mjs';

const frame = size => Buffer.concat([size < 126 ? Buffer.from([0x82, 0x80 | size]) : Buffer.from([0x82, 0xfe, size >> 8, size & 255]), Buffer.alloc(4 + size)]);

test('độ dài khung WebSocket', () => {
  assert.equal(frameLength(frame(20)), 26);
  assert.equal(frameLength(frame(300)), 308);
  assert.equal(frameLength(frame(300).subarray(0, 3)), 0);
});

test('lệnh bị cắt làm nhiều gói hoặc dính với gói trước vẫn gặp trục trặc', async () => {
  const server = createServer(socket => socket.on('error', () => {}).resume());
  await new Promise(done => server.listen(0, '127.0.0.1', done));
  for (const pieces of [[frame(200).subarray(0, 8), frame(200).subarray(8)], [Buffer.concat([frame(20), frame(200)])]]) {
    const rough = await roughNetwork(server.address().port, ['before']);
    const client = connect(rough.port, '127.0.0.1').on('error', () => {});
    const closed = new Promise(done => client.once('close', done));
    client.setNoDelay(true);
    client.write('GET / HTTP/1.1\r\nUpgrade: websocket\r\n\r\n');
    for (const piece of pieces) { await new Promise(done => setTimeout(done, 30)); client.write(piece); }
    await closed;
    assert.deepEqual(rough.met, { before: 1 });
    await rough.stop();
  }
  await new Promise(done => server.close(done));
});
