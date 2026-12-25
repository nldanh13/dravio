// Cầu nối TCP giữa client và máy chủ thật, làm hỏng mạng theo đúng kịch bản để lượt kiểm nào cũng như nhau.
import { connect, createServer } from 'node:net';

// Mỗi lệnh gặp một kiểu trục trặc, hết danh sách thì quay lại từ đầu. '' là mạng thường.
//   before  đứt trước khi lệnh tới máy chủ
//   after   máy chủ đã làm xong nhưng biên nhận chưa kịp về
//   moved   điện thoại đổi Wi-Fi sang 4G: phía client đứt ngay, còn máy chủ chưa biết và vẫn tưởng đường cũ sống
export const TROUBLES = ['', 'before', '', 'after', 'moved', ''];

const DELAY = 120;
// Lệnh từ client là khung nhị phân. Ping/pong và lượt đọc ngắn hơn nhiều so với một lệnh ghi.
const isWrite = frame => (frame[0] & 0x0f) === 2 && frame.length > 90;

// Độ dài cả khung WebSocket đứng đầu bộ đệm, 0 nếu chưa đủ để biết. TCP cắt và gộp khung tùy ý nên không thể coi mỗi lần nhận là một khung.
export function frameLength(bytes) {
  if (bytes.length < 2) return 0;
  const short = bytes[1] & 0x7f, mask = bytes[1] & 0x80 ? 4 : 0;
  if (short < 126) return 2 + mask + short;
  if (short === 126) return bytes.length < 4 ? 0 : 4 + mask + bytes.readUInt16BE(2);
  return bytes.length < 10 ? 0 : 10 + mask + Number(bytes.readBigUInt64BE(2));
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
    let waiting = Buffer.alloc(0), upgraded = false, plain = false;
    client.on('data', chunk => {
      // Lượt xin vé chơi là HTTP thường, chỉ chuyển nguyên.
      if (plain) return forward(server, chunk);
      waiting = Buffer.concat([waiting, chunk]);
      while (!cut) {
        const length = upgraded ? frameLength(waiting) : waiting.indexOf('\r\n\r\n') + 4;
        if (length < (upgraded ? 1 : 4) || waiting.length < length) return;
        const part = waiting.subarray(0, length);
        waiting = waiting.subarray(length);
        if (!upgraded && !/\r\nupgrade: *websocket/i.test(part.toString('latin1'))) {
          plain = true;
          forward(server, Buffer.concat([part, waiting]));
          return;
        }
        if (upgraded && isWrite(part)) {
          cut = troubles[turn++ % troubles.length];
          if (cut) met[cut] = (met[cut] ?? 0) + 1;
          if (cut === 'before') { client.destroy(); server.destroy(); return; }
          if (cut === 'moved') { client.destroy(); return; }
        }
        upgraded = true;
        forward(server, part);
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
