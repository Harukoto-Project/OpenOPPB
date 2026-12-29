import { describe, expect, it } from 'vitest';
import { parseReport, validateAvatarId } from '../src/validate';
import { report } from './fixtures';

describe('validate', () => {
  it('accepts a complete report', () => {
    const parsed = parseReport(report());
    expect(parsed.ok).toBe(true);
  });

  it('accepts Unity PascalCase payloads', () => {
    const parsed = parseReport({
      AvatarId: 'avatarhash01',
      AvatarName: 'SampleAvatar',
      IdentityHash: 'avatarhash01',
      PrefabGuid: 'prefab',
      FbxGuid: 'fbx',
      Bones: [
        {
          Name: 'Breast_L',
          Path: 'Chest/Breast_L',
          Side: 'left',
          LocalPosition: { X: -0.08, Y: 0.04, Z: 0.1 },
          Length: 0.08,
        },
      ],
      Settings: {
        LeftLocalPosition: { X: -0.08, Y: 0.04, Z: 0.1 },
        RightLocalPosition: { X: 0.08, Y: 0.04, Z: 0.1 },
        LeftEndpoint: { X: -0.01, Y: -0.01, Z: 0.08 },
        RightEndpoint: { X: 0.01, Y: -0.01, Z: 0.08 },
        LeftBoneLength: 0.08,
        RightBoneLength: 0.08,
        BreastSize: 1,
        ColliderRadius: 0.04,
        JiggleStrength: 0.75,
        SquishAmount: 0.2,
        StretchAmount: 0.12,
        SideFlowAmount: 0.1,
        Weak: {
          Pull: 0.2,
          Spring: 0.8,
          Momentum: 0.7,
          Stiffness: 0.1,
          Immobile: 0.25,
          Gravity: 0.3,
          GravityFalloff: 0.45,
          Radius: 0.04,
        },
        Strong: {
          Pull: 0.3,
          Spring: 0.4,
          Momentum: 0.35,
          Stiffness: 0.25,
          Immobile: 0.45,
          Gravity: 0.3,
          GravityFalloff: 0.45,
          Radius: 0.04,
        },
        WeakGravity: {
          Pull: 0.2,
          Spring: 0.8,
          Momentum: 0.7,
          Stiffness: 0.1,
          Immobile: 0.25,
          Gravity: 0.4,
          GravityFalloff: 0.28,
          Radius: 0.04,
        },
        StrongGravity: {
          Pull: 0.3,
          Spring: 0.4,
          Momentum: 0.35,
          Stiffness: 0.25,
          Immobile: 0.45,
          Gravity: 0.4,
          GravityFalloff: 0.28,
          Radius: 0.04,
        },
      },
    });
    expect(parsed.ok).toBe(true);
  });

  it('rejects missing avatarId', () => {
    const parsed = parseReport({ ...report(), avatarId: 'bad' });
    expect(parsed.ok).toBe(false);
  });

  it('rejects empty bones', () => {
    const parsed = parseReport({ ...report(), bones: [] });
    expect(parsed.ok).toBe(false);
  });

  it('validates avatar ids', () => {
    expect(validateAvatarId('avatarhash01')).toBe(true);
    expect(validateAvatarId('no')).toBe(false);
  });

  it('rejects more than 32 bones', () => {
    const bones = Array.from({ length: 33 }, (_, index) => ({
      name: `Bone_${index}`,
      path: 'Chest',
      side: 'left',
      localPosition: { x: 0, y: 0, z: 0 },
      length: 0.08,
    }));
    const parsed = parseReport({ ...report(), bones });
    expect(parsed.ok).toBe(false);
  });

  it('rejects invalid optional numeric fields', () => {
    const payload = report();
    payload.settings.weak.maxAngle = Number.NaN;
    const parsed = parseReport(payload);
    expect(parsed.ok).toBe(false);
  });

  it('rejects overlong avatar names', () => {
    const parsed = parseReport({ ...report(), avatarName: 'A'.repeat(129) });
    expect(parsed.ok).toBe(false);
  });
});
