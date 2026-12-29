import { sanitizePublicText } from './sanitize';
import type {
  OppbSettings,
  PhysBoneForces,
  ReportBone,
  ReportPayload,
  Vec3,
} from './types';

export function clamp(value: number, min: number, max: number): number {
  if (!Number.isFinite(value)) {
    return min;
  }
  if (value < min) {
    return min;
  }
  if (value > max) {
    return max;
  }
  return value;
}

export function clampVec3(value: Vec3, min: number, max: number): Vec3 {
  return {
    x: clamp(value.x, min, max),
    y: clamp(value.y, min, max),
    z: clamp(value.z, min, max),
  };
}

export function clampForces(forces: PhysBoneForces): PhysBoneForces {
  return {
    pull: clamp(forces.pull, 0, 1),
    spring: clamp(forces.spring, 0, 1),
    momentum: clamp(forces.momentum, 0, 1),
    stiffness: clamp(forces.stiffness, 0, 1),
    immobile: clamp(forces.immobile, 0, 1),
    gravity: clamp(forces.gravity, -1, 1),
    gravityFalloff: clamp(forces.gravityFalloff, 0, 1),
    radius: clamp(forces.radius, 0.005, 0.25),
    maxAngle: clamp(forces.maxAngle, 1, 180),
    stretchMotion: clamp(forces.stretchMotion, 0, 1),
    maxStretch: clamp(forces.maxStretch, 0, 1),
    maxSquish: clamp(forces.maxSquish, 0, 1),
    integrationType: Math.round(clamp(forces.integrationType, 0, 1)),
    omega0Hz: clamp(forces.omega0Hz, 0.2, 8),
    zeta: clamp(forces.zeta, 0.01, 1),
  };
}

export function clampSettings(settings: OppbSettings): OppbSettings {
  return {
    leftLocalPosition: clampVec3(settings.leftLocalPosition, -1, 1),
    rightLocalPosition: clampVec3(settings.rightLocalPosition, -1, 1),
    leftEndpoint: clampVec3(settings.leftEndpoint, -0.5, 0.5),
    rightEndpoint: clampVec3(settings.rightEndpoint, -0.5, 0.5),
    leftBoneLength: clamp(settings.leftBoneLength, 0.01, 0.4),
    rightBoneLength: clamp(settings.rightBoneLength, 0.01, 0.4),
    breastSize: clamp(settings.breastSize, 0.3, 2.5),
    colliderRadius: clamp(settings.colliderRadius, 0.005, 0.25),
    jiggleStrength: clamp(settings.jiggleStrength, 0, 1),
    squishAmount: clamp(settings.squishAmount, 0, 0.6),
    stretchAmount: clamp(settings.stretchAmount, 0, 0.6),
    sideFlowAmount: clamp(settings.sideFlowAmount, 0, 0.6),
    weak: clampForces(settings.weak),
    strong: clampForces(settings.strong),
    weakGravity: clampForces(settings.weakGravity),
    strongGravity: clampForces(settings.strongGravity),
  };
}

export function clampBone(bone: ReportBone): ReportBone {
  return {
    name: sanitizePublicText(bone.name, 128),
    path: sanitizePublicText(bone.path, 512),
    side: sanitizePublicText(bone.side, 16),
    localPosition: clampVec3(bone.localPosition, -1, 1),
    length: clamp(bone.length, 0.01, 0.4),
  };
}

export function clampReport(report: ReportPayload): ReportPayload {
  return {
    avatarId: report.avatarId.slice(0, 128),
    avatarName: sanitizePublicText(report.avatarName, 128),
    identityHash: report.identityHash.slice(0, 128),
    prefabGuid: report.prefabGuid.slice(0, 64),
    fbxGuid: report.fbxGuid.slice(0, 64),
    bones: report.bones.slice(0, 32).map(clampBone),
    settings: clampSettings(report.settings),
  };
}
