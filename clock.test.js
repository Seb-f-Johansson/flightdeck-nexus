import test from 'node:test';import assert from 'node:assert/strict';import {createClock,setClockSource,advanceClock,clockDate} from './clock.js';
test('simulator clock is authoritative when selected',()=>{const c=createClock();setClockSource(c,'simulator','2026-01-01T10:00:00Z');advanceClock(c,15);assert.equal(clockDate(c).toISOString(),'2026-01-01T10:15:00.000Z')});
