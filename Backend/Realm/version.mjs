// Wire compatibility for closed development realms, not an App Store release gate.
// Missing version means the published legacy client (1); never accepts unknown future wire shapes.
export const CURRENT = 2;
export function minimumVersion(value = process.env.DRAVIO_REALM_MIN_CLIENT ?? '1') {
  if (value !== '1' && value !== '2') throw Error('Invalid minimum realm client version');
  return Number(value);
}
export function compatible(value, minimum = 1) {
  const version = value === undefined ? 1 : value;
  return Number.isInteger(version) && version >= minimum && version <= CURRENT;
}
