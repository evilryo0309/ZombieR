// Decides what a player should do next, from the state the game shares under ?probe. Metres and radians.
const EYE = 1.5;
const RISEN_ENOUGH = 0.6;
const ON_TARGET = 0.1;

/** The same angle between minus half a turn and half a turn. */
const short = (angle) => Math.atan2(Math.sin(angle), Math.cos(angle));

/** Away from everything that is close, towards the middle, and to the lamp when the way is clear. */
function step({ x, y, lamp, zombies }) {
  let [east, north] = [-x * 0.04, -y * 0.04];
  for (const [zombieX, zombieY, risen] of zombies) {
    const far = Math.hypot(x - zombieX, y - zombieY);
    if (risen < 1 || far > 10) continue;
    const push = 4 / Math.max(0.5, far - 1) ** 2 / far;
    east += (x - zombieX) * push;
    north += (y - zombieY) * push;
  }
  if (lamp) {
    const far = Math.max(0.1, Math.hypot(lamp[0] - x, lamp[1] - y));
    east += ((lamp[0] - x) / far) * 0.9;
    north += ((lamp[1] - y) / far) * 0.9;
  }
  const speed = Math.max(1, Math.hypot(east, north));
  return [east / speed, north / speed];
}

/**
 * How far to turn and tilt from here, whether to fire, and which way to walk: `forward` and `strafe` go from -1 to 1.
 * It holds its fire until the zombie is `near` metres away.
 */
export function decide(state, near = Infinity) {
  const { x, y, yaw, pitch, zombies } = state;
  const [east, north] = step(state);
  const forward = east * Math.sin(yaw) + north * Math.cos(yaw);
  const strafe = east * Math.cos(yaw) - north * Math.sin(yaw);
  const [threat] = zombies
    .filter(([, , risen]) => risen > RISEN_ENOUGH)
    .map(([zombieX, zombieY, , speed, head]) => ({ east: zombieX - x, north: zombieY - y, far: Math.hypot(zombieX - x, zombieY - y), speed, head }))
    .sort((a, b) => a.far / a.speed - b.far / b.speed);
  if (!threat) return { turn: 0, tilt: -pitch, fire: false, forward, strafe };
  const turn = short(Math.atan2(threat.east, threat.north) - yaw);
  return {
    turn,
    tilt: Math.atan2(threat.head - EYE, threat.far) - pitch,
    fire: Math.abs(turn) < ON_TARGET && threat.far < near,
    forward,
    strafe,
  };
}
