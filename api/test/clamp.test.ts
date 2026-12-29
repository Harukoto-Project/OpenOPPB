import { describe, expect, it } from 'vitest';
import { clamp, clampReport, clampSettings } from '../src/clamp';
import { report, settings } from './fixtures';

describe('clamp', () => {
  it('clamps scalar ranges', () => {
    expect(clamp(2, 0, 1)).toBe(1);
    expect(clamp(-1, 0, 1)).toBe(0);
    expect(clamp(Number.NaN, 0, 1)).toBe(0);
  });

  it('clamps settings into safe ranges', () => {
    const clamped = clampSettings(
      settings({
        colliderRadius: 9,
        breastSize: 99,
        jiggleStrength: 4,
        weak: {
          ...settings().weak,
          pull: 4,
          gravity: 8,
        },
      }),
    );
    expect(clamped.colliderRadius).toBe(0.25);
    expect(clamped.breastSize).toBe(2.5);
    expect(clamped.jiggleStrength).toBe(1);
    expect(clamped.weak.pull).toBe(1);
    expect(clamped.weak.gravity).toBe(1);
  });

  it('clamps report strings and bones', () => {
    const clamped = clampReport(
      report({
        avatarName: 'A'.repeat(200),
        bones: [
          {
            name: 'B'.repeat(200),
            path: 'p',
            side: 'left',
            localPosition: { x: 8, y: 0, z: 0 },
            length: 9,
          },
        ],
      }),
    );
    expect(clamped.avatarName.length).toBe(128);
    expect(clamped.bones[0]?.name.length).toBe(128);
    expect(clamped.bones[0]?.localPosition.x).toBe(1);
    expect(clamped.bones[0]?.length).toBe(0.4);
  });
});
