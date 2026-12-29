import { describe, expect, it } from 'vitest';
import { aggregatePreset, median, medianSettings } from '../src/median';
import { report, settings } from './fixtures';

describe('median', () => {
  it('returns the middle value for odd counts', () => {
    expect(median([3, 1, 2])).toBe(2);
  });

  it('averages the two middle values for even counts', () => {
    expect(median([1, 2, 3, 4])).toBe(2.5);
  });

  it('aggregates settings by component median', () => {
    const aggregated = medianSettings([
      settings({ colliderRadius: 0.03, breastSize: 0.8 }),
      settings({ colliderRadius: 0.05, breastSize: 1.2 }),
      settings({ colliderRadius: 0.04, breastSize: 1 }),
    ]);
    expect(aggregated.colliderRadius).toBe(0.04);
    expect(aggregated.breastSize).toBe(1);
  });

  it('builds a preset from multiple reports', () => {
    const preset = aggregatePreset('avatarhash01', [
      report({ settings: settings({ colliderRadius: 0.03 }) }),
      report({ settings: settings({ colliderRadius: 0.07 }) }),
      report({ settings: settings({ colliderRadius: 0.05 }) }),
    ]);
    expect(preset?.reportCount).toBe(3);
    expect(preset?.settings.colliderRadius).toBe(0.05);
    expect(preset?.left.name).toBe('Breast_L');
  });

  it('uses the mode of sanitized avatar and bone names', () => {
    const preset = aggregatePreset('avatarhash01', [
      report({
        avatarName: 'Alpha\u0001',
        bones: [
          {
            name: 'Breast_L',
            path: 'Chest/Breast_L',
            side: 'left',
            localPosition: { x: -0.08, y: 0.04, z: 0.1 },
            length: 0.08,
          },
          {
            name: 'Breast_R',
            path: 'Chest/Breast_R',
            side: 'right',
            localPosition: { x: 0.08, y: 0.04, z: 0.1 },
            length: 0.08,
          },
        ],
      }),
      report({ avatarName: 'Beta' }),
      report({ avatarName: 'Alpha' }),
    ]);
    expect(preset?.avatarName).toBe('Alpha');
    expect(preset?.left.name).toBe('Breast_L');
  });
});
