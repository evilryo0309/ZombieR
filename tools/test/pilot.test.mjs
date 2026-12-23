import assert from 'node:assert/strict';
import { test } from 'node:test';
import { decide } from '../pilot.mjs';

const near = (actual, expected, within = 0.02) => assert.ok(Math.abs(actual - expected) < within, `${actual} is not ${expected}`);
const quiet = { x: 0, y: 0, yaw: 0, pitch: 0, lamp: null, zombies: [] };
const walker = (x, y, risen = 1) => [x, y, risen, 1.5, 1.78];
const runner = (x, y, risen = 1) => [x, y, risen, 4, 1.74];

test('it turns the short way round to the zombie', () => {
  near(decide({ ...quiet, zombies: [walker(10, 0)] }).turn, Math.PI / 2);
  near(decide({ ...quiet, yaw: 3, zombies: [walker(-1.4, -10)] }).turn, 0.28);
});

test('it aims at the head', () => {
  // The head is 0.28 m above the eye.
  near(decide({ ...quiet, zombies: [walker(0, 10)] }).tilt, 0.028, 0.002);
});

test('a runner is more dangerous than a walker that is nearer', () => {
  near(decide({ ...quiet, zombies: [walker(5, 0), runner(-8, 0)] }).turn, -Math.PI / 2);
});

test('it leaves a zombie alone that is still deep in its grave', () => {
  assert.equal(decide({ ...quiet, zombies: [walker(5, 0, 0.1)] }).turn, 0);
});

test('it fires when the gun points at the zombie, and not before the zombie is as near as it likes', () => {
  assert.equal(decide({ ...quiet, zombies: [walker(0, 10)] }).fire, true);
  assert.equal(decide({ ...quiet, zombies: [walker(10, 0)] }).fire, false, 'the gun points north');
  assert.equal(decide(quiet).fire, false);
  assert.equal(decide({ ...quiet, zombies: [walker(0, 10)] }, 4).fire, false);
  assert.equal(decide({ ...quiet, zombies: [walker(0, 3)] }, 4).fire, true);
});

test('it backs away from a zombie in front of it, and forward from one behind it', () => {
  assert.ok(decide({ ...quiet, zombies: [walker(0, 2)] }).forward < -0.5);
  assert.ok(decide({ ...quiet, zombies: [walker(0, -2)] }).forward > 0.5);
  assert.ok(decide({ ...quiet, yaw: Math.PI / 2, zombies: [walker(0, 2)] }).strafe > 0.5, 'north is on the left when it looks east');
});

test('it walks to the lamp when the yard is empty', () => {
  const { forward, strafe } = decide({ ...quiet, lamp: [5, 0] });
  near(forward, 0, 0.1);
  assert.ok(strafe > 0.5);
});
