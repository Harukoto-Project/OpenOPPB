export type Vec3 = {
  x: number;
  y: number;
  z: number;
};

export type PhysBoneForces = {
  pull: number;
  spring: number;
  momentum: number;
  stiffness: number;
  immobile: number;
  gravity: number;
  gravityFalloff: number;
  radius: number;
  maxAngle: number;
  stretchMotion: number;
  maxStretch: number;
  maxSquish: number;
  integrationType: number;
  omega0Hz: number;
  zeta: number;
};

export type OppbSettings = {
  leftLocalPosition: Vec3;
  rightLocalPosition: Vec3;
  leftEndpoint: Vec3;
  rightEndpoint: Vec3;
  leftBoneLength: number;
  rightBoneLength: number;
  breastSize: number;
  colliderRadius: number;
  jiggleStrength: number;
  squishAmount: number;
  stretchAmount: number;
  sideFlowAmount: number;
  weak: PhysBoneForces;
  strong: PhysBoneForces;
  weakGravity: PhysBoneForces;
  strongGravity: PhysBoneForces;
};

export type ReportBone = {
  name: string;
  path: string;
  side: string;
  localPosition: Vec3;
  length: number;
};

export type ReportPayload = {
  avatarId: string;
  avatarName: string;
  identityHash: string;
  prefabGuid: string;
  fbxGuid: string;
  bones: ReportBone[];
  settings: OppbSettings;
};

export type PresetBone = {
  name: string;
  localPosition: Vec3;
  endpoint: Vec3;
  length: number;
  radius: number;
};

export type AvatarPreset = {
  avatarId: string;
  avatarName: string;
  reportCount: number;
  left: PresetBone;
  right: PresetBone;
  settings: OppbSettings;
};

export type PresetSummary = {
  avatarId: string;
  avatarName: string;
  reportCount: number;
  updatedAt: number;
};

export type RateLimitConfig = {
  max: number;
  windowSec: number;
};

export type RateLimitResult = {
  allowed: boolean;
  remaining: number;
  retryAfterSec: number;
};
