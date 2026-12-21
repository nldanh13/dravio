// Four-tile cells. A connection subscribes to the focus cell and its eight
// neighbours. A private formation, resource count or inland route is never
// included in a visible marker.
const cell = v => Math.floor(v / 4);
export function inArea(focus, x, y) {
  return Math.abs(cell(focus.x) - cell(x)) <= 1 && Math.abs(cell(focus.y) - cell(y)) <= 1;
}
export function nearby(profiles, {x, y}, now) {
  const rows = [];
  for (const {name, flights} of profiles.values()) {
    for (const f of flights) {
      const {startAt,endAt,toX,toY} = f;
      if (now < startAt || now > endAt || endAt <= startAt) continue;
      const t = (now - startAt) / (endAt - startAt);
      const fx = f.x + (toX - f.x) * t, fy = f.y + (toY - f.y) * t;
      if (!inArea({x,y}, fx, fy)) continue;
      rows.push({name, x:f.x, y:f.y, toX, toY, startAt, endAt});
      if (rows.length === 128) return rows;
    }
  }
  return rows;
}

export function bucket(limit, refill) {
  let tokens = limit, last = performance.now();
  return () => {
    const now = performance.now();
    tokens = Math.min(limit, tokens + (now - last) * refill / 1000);
    last = now;
    if (tokens < 1) return false;
    tokens--;
    return true;
  };
}
