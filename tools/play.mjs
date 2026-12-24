// Plays the web build in headless Chrome: with two thumbs on a 390 px phone, or as a computer player with the keys or
// the mouse. It checks that the title explains those controls, keeps watch for a while, then stands still until the
// night is over, and starts another. On a computer it then presses Esc, which has to stop the night until the player
// chooses to go on, and give the mouse back. tools/pause.mjs tries the rest of the pause. It fails on any console error.
//
//   node tools/play.mjs <buildDir> [--with touch|keys|mouse] [--watch 30] [--lang en] [--size 390x844] [--scale 1]
//                       [--near <metres>] [--calm] [--pictures <dir>] [--record <dir>]
//
// --near holds the fire of the keys and the mouse until a zombie is that close.
// --record saves every frame with its time. ffmpeg turns that into a film:
//   ffmpeg -f concat -i <dir>/frames.txt -vf fps=20 play.gif
import { mkdirSync, writeFileSync } from 'node:fs';
import { join } from 'node:path';
import { parseArgs } from 'node:util';
import { filmList } from './film.mjs';
import { decide } from './pilot.mjs';
import { openPage, sleep } from './web-smoke.mjs';

const LOOK_EVERY_MS = 50;
/** How long a paused night is watched to see that its clock stands still. */
const PAUSE_WATCHED_MS = 2000;
/** Chrome refuses to hold the mouse for about a second after Esc gave it back. */
const CHROME_REFUSES_MS = 2000;
/** The fastest the pilot looks round, in radians a second. */
const TURN_SPEED = 4.5;

const { positionals: [buildDir], values: options } = parseArgs({
  allowPositionals: true,
  options: {
    with: { type: 'string', default: 'touch' },
    watch: { type: 'string', default: '30' },
    lang: { type: 'string', default: 'zh' },
    size: { type: 'string' },
    scale: { type: 'string', default: '1' },
    near: { type: 'string', default: 'Infinity' },
    calm: { type: 'boolean', default: false },
    pictures: { type: 'string' },
    record: { type: 'string' },
  },
});
if (!buildDir || !['touch', 'keys', 'mouse'].includes(options.with)) {
  console.error('usage: node tools/play.mjs <buildDir> [--with touch|keys|mouse] [--watch 30] [--pictures <dir>] [--record <dir>]');
  process.exit(2);
}

const byTouch = options.with === 'touch';
const [width, height] = (options.size ?? (byTouch ? '390x844' : '1440x900')).split('x').map(Number);
const screen = { width, height, deviceScaleFactor: Number(options.scale), mobile: byTouch };
const page = await openPage(buildDir, { readyText: '[unity-web] ready', query: `?probe&lang=${options.lang}`, screen });

const state = async () => JSON.parse((await page.evaluate('window.gameState')) ?? 'null');
const holdsMouse = () => page.evaluate('document.pointerLockElement !== null');
const say = (text) => console.log(text);
const clamp = (value, most) => Math.max(-most, Math.min(most, value));

async function until(what, test, timeoutMs) {
  const deadline = Date.now() + timeoutMs;
  for (;;) {
    const now = await state();
    if (now && test(now)) return now;
    if (Date.now() > deadline) throw new Error(`Waited ${timeoutMs / 1000} s for ${what}. The game says ${JSON.stringify(now)}`);
    await sleep(LOOK_EVERY_MS);
  }
}

/** Two thumbs. The left one pushes a stick from where it landed, and the right one swipes and lands again. */
function twoThumbs() {
  const short = Math.min(width, height);
  const pixelsPerRadian = short / 3.2;
  const push = short * 0.15;
  const stick = { x: width * 0.24, y: height * 0.76, id: 0 };
  const rest = { x: width * 0.76, y: height * 0.62, id: 1 };
  const touch = (type, touchPoints) => page.send('Input.dispatchTouchEvent', { type, touchPoints });
  let look = null;
  let down = false;
  return {
    explained: /Left thumb walks, right thumb looks|左手拖曳走路，右手拖曳轉頭/,
    async act({ turn, tilt, forward, strafe }) {
      const thumb = { ...stick, x: stick.x + strafe * push, y: stick.y - forward * push };
      if (!down) await touch('touchStart', [stick]);
      down = true;
      const next = look && { ...look, x: look.x + turn * pixelsPerRadian, y: look.y - tilt * pixelsPerRadian };
      const fits = next && next.x > width * 0.52 && next.x < width - 6 && next.y > 60 && next.y < height - 60;
      // Chrome lifts the fingers that touchEnd names.
      if (look && !fits) await touch('touchEnd', [look]);
      if (fits) await touch('touchMove', [thumb, next]);
      else await touch('touchStart', [thumb, { ...rest }]);
      look = fits ? next : { ...rest };
    },
    async tap() {
      await touch('touchStart', [{ x: width / 2, y: height * 0.7, id: 3 }]);
      await sleep(80);
      await touch('touchEnd', []);
    },
    async letGo() {
      await touch('touchEnd', []);
      look = null;
      down = false;
    },
  };
}

const KEYS = {
  Space: [' ', 32], ArrowLeft: ['ArrowLeft', 37], ArrowUp: ['ArrowUp', 38], ArrowRight: ['ArrowRight', 39], ArrowDown: ['ArrowDown', 40],
  KeyA: ['a', 65], KeyD: ['d', 68], KeyS: ['s', 83], KeyW: ['w', 87],
};
const held = new Set();
async function hold(code, wanted) {
  if (held.has(code) === wanted) return;
  if (wanted) held.add(code);
  else held.delete(code);
  await page.send('Input.dispatchKeyEvent', { type: wanted ? 'keyDown' : 'keyUp', code, key: KEYS[code][0], windowsVirtualKeyCode: KEYS[code][1] });
}
const letKeysGo = async () => {
  for (const code of [...held]) await hold(code, false);
};
/** Chrome takes this as the Esc of a real keyboard, and gives the mouse back. */
async function pressEscape() {
  const key = { code: 'Escape', key: 'Escape', windowsVirtualKeyCode: 27, nativeVirtualKeyCode: 27 };
  for (const type of ['rawKeyDown', 'keyUp']) await page.send('Input.dispatchKeyEvent', { type, ...key });
}

/** Only the arrows and the space bar: the smallest set of keys that can play a night. */
function onlyKeys() {
  return {
    explained: /to look, ↑ ↓ to walk, space to fire|轉頭，↑ ↓ 走路，空白鍵開槍/,
    async act({ turn, fire, forward }) {
      await hold('ArrowLeft', turn < -0.06);
      await hold('ArrowRight', turn > 0.06);
      await hold('ArrowUp', forward > 0.35);
      await hold('ArrowDown', forward < -0.35);
      await hold('Space', fire);
    },
    async tap() {
      await hold('Space', true);
      await sleep(80);
      await hold('Space', false);
    },
    letGo: letKeysGo,
  };
}

function mouseAndKeys() {
  // The game turns 0.005 radians for one pixel of the mouse.
  const pixelsPerRadian = 200;
  const at = { x: width / 2, y: height / 2 };
  let fires = false;
  const mouse = (type, more = {}) => page.send('Input.dispatchMouseEvent', { type, ...at, button: 'left', ...more });
  async function trigger(wanted) {
    if (fires === wanted) return;
    fires = wanted;
    await mouse(wanted ? 'mousePressed' : 'mouseReleased', { clickCount: 1 });
  }
  return {
    explained: /WASD to walk, mouse to aim and fire|WASD 走路，滑鼠瞄準，左鍵開槍/,
    async act({ turn, tilt, fire, forward, strafe }) {
      at.x += turn * pixelsPerRadian;
      at.y -= tilt * pixelsPerRadian;
      await mouse('mouseMoved', { button: fires ? 'left' : 'none', buttons: fires ? 1 : 0 });
      await hold('KeyW', forward > 0.35);
      await hold('KeyS', forward < -0.35);
      await hold('KeyD', strafe > 0.35);
      await hold('KeyA', strafe < -0.35);
      await trigger(fire);
    },
    async tap() {
      await trigger(true);
      await sleep(80);
      await trigger(false);
    },
    async letGo() {
      if (!(await holdsMouse())) throw new Error('The page did not hold the mouse');
      await trigger(false);
      await letKeysGo();
      Object.assign(at, { x: width / 2, y: height / 2 });
    },
  };
}

const hands = { touch: twoThumbs, keys: onlyKeys, mouse: mouseAndKeys }[options.with]();

/** A finger that lands and lifts before the next frame. Unity then runs a frame inside its touch handler. */
const quickTap = () => page.evaluate(`(() => {
  const canvas = document.querySelector('canvas')
  const finger = new Touch({ identifier: 9, target: canvas, clientX: ${width * 0.8}, clientY: ${height * 0.7} })
  const send = (type, touches) => canvas.dispatchEvent(new TouchEvent(type, { touches, targetTouches: touches, changedTouches: [finger], bubbles: true, cancelable: true }))
  send('touchstart', [finger])
  send('touchend', [])
})()`);

async function picture(name) {
  if (options.pictures) await page.screenshot(join(options.pictures, `${name}.png`));
}

/** Keeps watch for some seconds of the night, or until the player goes down. */
async function keepWatch(seconds) {
  let now = await state();
  let [last, snapped, faces, reloads] = [Date.now(), 0, 0, 0];
  let lampLit = null;
  while (now.step === 'Playing' && now.survived < seconds) {
    const most = (TURN_SPEED * (Date.now() - last)) / 1000;
    last = Date.now();
    const wanted = decide(now, Number(options.near));
    await hands.act({ ...wanted, turn: clamp(wanted.turn, most), tilt: clamp(wanted.tilt, most) });
    // A picture every 5 s, and one when a zombie stands right in front.
    const close = now.zombies.some(([x, y, risen]) => risen === 1 && Math.hypot(x - now.x, y - now.y) < 3.2);
    if (close && Math.abs(wanted.turn) < 0.2 && faces < 6) await picture(`close-${++faces}`);
    // The two lines of words that stand over the yard.
    if (now.lamp && lampLit === null) lampLit = now.survived;
    if (lampLit !== null && now.survived - lampLit > 1.2) {
      await picture('lamp');
      lampLit = Infinity;
    }
    if (now.rounds === 0 && reloads < 2) await picture(`reload-${++reloads}`);
    if (now.survived >= 5 * (snapped + 1)) await picture(`watch-${String(++snapped * 5).padStart(3, '0')}`);
    await sleep(LOOK_EVERY_MS);
    now = await state();
  }
  await hands.letGo();
  return now;
}

/** The first health light is on the glass, so it stays where it is whichever way the player looks. */
async function checkTheGlass() {
  // The sound button is 30 units from the top.
  const unit = (await state()).buttons.Sound[1] / 30;
  const color = await page.colorAt(27 * unit, 30 * unit);
  const [red, green, blue] = color;
  if (red < 230 || green < 220 || blue < 200) throw new Error(`The health light is not in its corner. That spot is ${color}`);
}

async function untilMouseIsHeld(otherwise) {
  for (const deadline = Date.now() + 3000; !(await holdsMouse()); await sleep(LOOK_EVERY_MS))
    if (Date.now() > deadline) throw new Error(otherwise);
}

/** The mouse goes to a button, clicks it, and comes back, as a hand would move it. */
async function click(name) {
  const [x, y] = (await state()).buttons[name];
  const button = { x, y };
  const mouse = (type, at, more = {}) => page.send('Input.dispatchMouseEvent', { type, ...at, ...more });
  await mouse('mouseMoved', button);
  await mouse('mousePressed', button, { button: 'left', clickCount: 1 });
  await sleep(80);
  await mouse('mouseReleased', button, { button: 'left', clickCount: 1 });
  await mouse('mouseMoved', { x: width / 2, y: height / 2 });
}

/**
 * Esc stops the night and gives the mouse back. The sound button can be clicked then. Go on takes the mouse again, and
 * when it comes too soon for Chrome the night goes on without it.
 */
async function checkThePause() {
  const byMouse = options.with === 'mouse';
  if (byMouse) await untilMouseIsHeld('The new night did not take the mouse');
  await pressEscape();
  await sleep(500);
  const { survived } = await state();
  const stillWaits = async (otherwise) => {
    await sleep(PAUSE_WATCHED_MS);
    const now = await state();
    if (now.survived !== survived) throw new Error(`${otherwise}. Its clock went on from ${survived} s to ${now.survived} s`);
    if (!now.paused) throw new Error(`The clock stands still, but the game does not say it is paused: ${JSON.stringify(now)}`);
  };
  await stillWaits('Esc did not pause the night');
  await picture('paused');
  if (byMouse) {
    if (await holdsMouse()) throw new Error('Esc did not give the mouse back');
    await click('Sound');
    await stillWaits('A click on the sound button went on with the night');
    if (await holdsMouse()) throw new Error('A click on the sound button took the mouse');
  }

  const goOn = byMouse ? () => click('GoOn') : hands.tap;
  await goOn();
  const onwards = (now) => !now.paused && now.survived > survived;
  await until('the player to go on with the night', onwards, 3000);
  say(`Esc paused the night at ${survived} s, and the player went on`);
  if (!byMouse) return;
  await untilMouseIsHeld('The player went on with the night, but the page did not take the mouse again');

  await pressEscape();
  await until('Esc to pause the night again', (now) => now.paused, 3000);
  await picture('paused-again');
  await goOn();
  await until('a press right after Esc to go on with the night', onwards, 3000);
  await sleep(CHROME_REFUSES_MS);
  if (page.errors.length) throw new Error('A press right after Esc put an error on the page');
  await hands.tap();
  await untilMouseIsHeld('A press right after Esc went on without the mouse, and a later press did not take it');
  say('a press right after Esc went on, and a later one took the mouse again');
}

async function record(dir) {
  mkdirSync(dir, { recursive: true });
  const frames = [];
  page.listen((method, { data, metadata, sessionId }) => {
    if (method !== 'Page.screencastFrame') return;
    const file = `${String(frames.length).padStart(5, '0')}.png`;
    writeFileSync(join(dir, file), Buffer.from(data, 'base64'));
    frames.push({ file, at: metadata.timestamp });
    // The last frames can arrive after the page has closed.
    page.send('Page.screencastFrameAck', { sessionId }).catch(() => {});
  });
  await page.send('Page.startScreencast', { format: 'png' });
  return async () => {
    await page.send('Page.stopScreencast');
    writeFileSync(join(dir, 'frames.txt'), filmList(frames));
    say(`${frames.length} frames in ${dir}`);
  };
}

try {
  if (options.pictures) mkdirSync(options.pictures, { recursive: true });
  if (options.calm) await page.send('Emulation.setEmulatedMedia', { features: [{ name: 'prefers-reduced-motion', value: 'reduce' }] });
  if (!(await page.waitUntilReady(60_000))) throw new Error('The page never became ready');
  const { howTo } = await until('the title', (now) => now.step === 'Title', 5000);
  await sleep(3000);
  await picture('title');
  if (!hands.explained.test(howTo)) throw new Error(`The title does not explain how to play with ${options.with}. It says "${howTo}"`);
  const stopRecording = options.record && (await record(options.record));

  await hands.tap();
  await until(`${options.with} to start the night`, (now) => now.step === 'Playing', 3000);
  say(`started by ${options.with}, after reading ${JSON.stringify(howTo)}`);
  if (byTouch) {
    await quickTap();
    await sleep(300);
    if (page.errors.length) throw new Error('A quick tap stopped the game');
  }

  const watched = await keepWatch(Number(options.watch));
  if (!(watched.score > 0)) throw new Error('The score did not move');
  say(`kept watch for ${watched.survived} s: ${watched.kills} down, ${watched.score} points, ${watched.health} health left`);
  if (stopRecording) await stopRecording();
  if (watched.step === 'Playing') await checkTheGlass();

  const over = await until('a player who stands still to go down', (now) => now.step === 'Lost', 120_000);
  await picture('down');
  await sleep(2500);
  await picture('over');
  say(`stood still: the night was over at ${over.survived} s with ${over.score} points`);

  await hands.tap();
  const again = await until('another night', (now) => now.step === 'Playing', 3000);
  if (again.score !== 0 || again.rounds !== 8 || again.survived > 1) throw new Error(`The new night did not start clean: ${JSON.stringify(again)}`);
  say('a press started another night');
  if (!byTouch) await checkThePause();
  if (page.errors.length) throw new Error(`${page.errors.length} console errors`);
  say('zero console errors');
} catch (error) {
  console.error(error.message);
  for (const line of page.errors) console.error(`console error: ${line}`);
  process.exitCode = 1;
} finally {
  await page.close();
}
