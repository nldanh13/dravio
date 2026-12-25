// Cầu nối TCP giữa client và máy chủ thật, làm hỏng mạng theo đúng kịch bản để lượt kiểm nào cũng như nhau.
import { connect, createServer } from 'node:net';

// Mỗi lệnh gặp một kiểu trục trặc, hết danh sách thì quay lại từ đầu. '' là mạng thường.
//   before  đứt trước khi lệnh tới máy chủ
//   after   máy chủ đã làm xong nhưng biên nhận chưa kịp về
//   moved   điện thoại đổi Wi-Fi sang 4G: phía client đứt ngay, còn máy chủ chưa biết và vẫn tưởng đường cũ sống
export const TROUBLES = ['', 'before', '', 'after', 'moved', ''];

const DELAY = 120;
// Lệnh từ client là khung nhị phân có mặt nạ. Ping/pong và lượt đọc ngắn hơn nhiều so với một lệnh ghi.
const isWrite = frame => frame[0] === 0x82 && frame.length > 90;

// Một lần đọc TCP có thể chứa nửa khung hoặc nhiều khung liền nhau.
// Mỗi kết nối giữ phần còn thiếu riêng. POST xin chỗ đi thẳng, GET mở WebSocket.
export function clientFrames() {
  let pending = Buffer.alloc(0);
  let phase = 'request';
  return chunk => {
    if (phase === 'http') return [chunk];
    pending = pending.length ? Buffer.concat([pending, chunk]) : chunk;
    const frames = [];
    if (phase === 'request') {
      const end = pending.indexOf('\r\n\r\n');
      if (pending[0] !== 'G'.charCodeAt(0) || (end < 0 && pending.length > 16384)) {
        phase = 'http';
        return [pending];
      }
      if (end < 0) return [];
      frames.push(pending.subarray(0, end + 4));
      pending = pending.subarray(end + 4);
      phase = 'websocket';
    }
    while (pending.length >= 2) {
      const length = pending[1] & 0x7f;
      // IslandSocket chỉ gửi tối đa 24 KiB. Khung từ client có 4 byte mặt nạ.
      if (length === 127 || !(pending[1] & 0x80)) {
        // Để máy chủ tự xử lý dữ liệu ngoài giao thức của client thử.
        phase = 'http';
        frames.push(pending);
        pending = Buffer.alloc(0);
        break;
      }
      const header = length === 126 ? 8 : 6;
      if (pending.length < header) break;
      const size = header + (length === 126 ? pending.readUInt16BE(2) : length);
      if (pending.length < size) break;
      frames.push(pending.subarray(0, size));
      pending = pending.subarray(size);
    }
    return frames;
  };
}

export async function roughNetwork(target, troubles = TROUBLES) {
  const met = {};
  const open = new Set();
  let turn = 0;
  const proxy = createServer(client => {
    const server = connect(target, '127.0.0.1');
    open.add(client); open.add(server);
    let cut = '';
    const forward = (to, chunk) => setTimeout(() => { if (!to.destroyed && to.writable) to.write(chunk); }, DELAY);
    const read = clientFrames();
    client.on('data', chunk => {
      if (cut) return;
      for (const frame of read(chunk)) {
        if (isWrite(frame)) {
          cut = troubles[turn++ % troubles.length];
          if (cut) met[cut] = (met[cut] ?? 0) + 1;
          if (cut === 'before') { client.destroy(); server.destroy(); return; }
          if (cut === 'moved') { client.destroy(); return; }
        }
        forward(server, frame);
        if (cut) return;
      }
    });
    server.on('data', chunk => {
      if (cut === 'after') { client.destroy(); server.destroy(); return; }
      if (!cut) forward(client, chunk);
    });
    client.on('error', () => {});
    server.on('error', () => {});
    client.on('close', () => { open.delete(client); if (cut !== 'moved') server.destroy(); });
    server.on('close', () => { open.delete(server); client.destroy(); });
  });
  await new Promise((done, fail) => proxy.once('error', fail).listen(0, '127.0.0.1', done));
  return {
    port: proxy.address().port,
    met,
    stop: () => new Promise(done => { for (const socket of open) socket.destroy(); proxy.close(done); }),
  };
}
