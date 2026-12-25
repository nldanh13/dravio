// Cầu nối TCP giữa client và máy chủ thật, làm hỏng mạng theo đúng kịch bản để lượt kiểm nào cũng như nhau.
import { connect, createServer } from 'node:net';

// Mỗi lệnh gặp một kiểu trục trặc, hết danh sách thì quay lại từ đầu. '' là mạng thường.
//   before  đứt trước khi lệnh tới máy chủ
//   after   máy chủ đã làm xong nhưng biên nhận chưa kịp về
//   moved   điện thoại đổi Wi-Fi sang 4G: phía client đứt ngay, còn máy chủ chưa biết và vẫn tưởng đường cũ sống
export const TROUBLES = ['', 'before', '', 'after', 'moved', ''];

const DELAY = 120;
// Lệnh từ client là khung nhị phân có mặt nạ. Ping/pong và lượt đọc ngắn hơn nhiều so với một lệnh ghi.
const isWrite = chunk => chunk[0] === 0x82 && chunk.length > 90;

export async function roughNetwork(target, troubles = TROUBLES) {
  const met = {};
  const open = new Set();
  let turn = 0;
  const proxy = createServer(client => {
    const server = connect(target, '127.0.0.1');
    open.add(client); open.add(server);
    let cut = '';
    const forward = (to, chunk) => setTimeout(() => { if (!to.destroyed && to.writable) to.write(chunk); }, DELAY);
    client.on('data', chunk => {
      if (cut) return;
      if (isWrite(chunk)) {
        cut = troubles[turn++ % troubles.length];
        if (cut) met[cut] = (met[cut] ?? 0) + 1;
        if (cut === 'before') { client.destroy(); server.destroy(); return; }
        if (cut === 'moved') { client.destroy(); return; }
      }
      forward(server, chunk);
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
