import { inArea } from './area.mjs';

// Cosmetic deterministic NPC patrols. No account, chat impersonation, combat,
// rewards, inventory, shared resource extraction or artificial online count.
// A busy closed realm stops adding these ambient markers.
const routes = [
  [2, 3, 6, 5], [8, 2, 11, 6], [14, 8, 18, 10], [23, 4, 28, 7],
  [4, 16, 7, 20], [13, 17, 17, 21], [21, 14, 26, 19], [28, 10, 30, 13],
];
export function ambientFlights(focus, now, online) {
  if (online >= 8) return [];
  return routes.flatMap(([ax, ay, bx, by], i) => {
    const startAt = Math.floor((now + i * 11) / 45) * 45 - i * 11;
    const reverse = Math.floor((now + i * 11) / 45) % 2 !== 0;
    const [x, y, toX, toY] = reverse ? [bx, by, ax, ay] : [ax, ay, bx, by];
    const endAt = startAt + 45, t = (now - startAt) / 45;
    if (!inArea(focus, x + (toX-x)*t, y + (toY-y)*t)) return [];
    return [{name:'NPC', npc:true, x, y, toX, toY, startAt, endAt}];
  });
}
