import type { OppbSettings, PhysBoneForces, ReportPayload } from '../src/types';

export function forces(
  overrides: Partial<PhysBoneForces> = {},
): PhysBoneForces {
  return {
    pull: 0.2,
    spring: 0.8,
    momentum: 0.7,
    stiffness: 0.1,
    immobile: 0.25,
    gravity: 0.3,
    gravityFalloff: 0.45,
    radius: 0.04,
    maxAngle: 45,
    stretchMotion: 0.35,
    maxStretch: 0.2,
    maxSquish: 0.25,
    integrationType: 0,
    omega0Hz: 2,
    zeta: 0.1,
    ...overrides,
  };
}

export function settings(overrides: Partial<OppbSettings> = {}): OppbSettings {
  return {
    leftLocalPosition: { x: -0.08, y: 0.04, z: 0.1 },
    rightLocalPosition: { x: 0.08, y: 0.04, z: 0.1 },
    leftEndpoint: { x: -0.01, y: -0.01, z: 0.08 },
    rightEndpoint: { x: 0.01, y: -0.01, z: 0.08 },
    leftBoneLength: 0.08,
    rightBoneLength: 0.08,
    breastSize: 1,
    colliderRadius: 0.04,
    jiggleStrength: 0.75,
    squishAmount: 0.2,
    stretchAmount: 0.12,
    sideFlowAmount: 0.1,
    weak: forces(),
    strong: forces({ spring: 0.4, zeta: 0.4, immobile: 0.45 }),
    weakGravity: forces({ gravity: 0.4 }),
    strongGravity: forces({ spring: 0.4, gravity: 0.4, zeta: 0.4 }),
    ...overrides,
  };
}

export function report(overrides: Partial<ReportPayload> = {}): ReportPayload {
  return {
    avatarId: 'avatarhash01',
    avatarName: 'SampleAvatar',
    identityHash: 'avatarhash01',
    prefabGuid: 'prefab-guid',
    fbxGuid: 'fbx-guid',
    bones: [
      {
        name: 'Breast_L',
        path: 'Armature/Chest/Breast_L',
        side: 'left',
        localPosition: { x: -0.08, y: 0.04, z: 0.1 },
        length: 0.08,
      },
      {
        name: 'Breast_R',
        path: 'Armature/Chest/Breast_R',
        side: 'right',
        localPosition: { x: 0.08, y: 0.04, z: 0.1 },
        length: 0.08,
      },
    ],
    settings: settings(),
    ...overrides,
  };
}
