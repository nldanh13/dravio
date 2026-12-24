import { join } from 'node:path';
import { parseArgs } from 'node:util';

export function androidTrial(clientRoot, args) {
  const { values } = parseArgs({ args, options: {
    p1: { type: 'boolean' }, new: { type: 'boolean' }, shots: { type: 'string' },
  } });
  return {
    ...values,
    saves: join(clientRoot, '.godot', values.p1 ? 'phone-island-p1' : 'phone-island'),
    serverOptions: values.p1 ? { features: [] } : {},
  };
}

export function stopCount(log) {
  return log.split('OnStop: GodotFragment').length - 1;
}

// Chỉ kết luận ứng dụng đã trở lại khi chính tiến trình đó đã xuống nền.
export function checkResume(before, after, stopped) {
  if (!stopped) throw Error('Chưa xác nhận game xuống nền');
  if (!before || before !== after) throw Error('Game đã khởi động lại khi trở về từ nền');
}
