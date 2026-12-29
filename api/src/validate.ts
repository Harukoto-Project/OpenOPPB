import { asArray, asNumber, asRecord, asString, readKey } from './normalize';
import type {
  OppbSettings,
  PhysBoneForces,
  ReportBone,
  ReportPayload,
  Vec3,
} from './types';

export type ValidationError = {
  ok: false;
  error: string;
};

export type ValidationOk<T> = {
  ok: true;
  value: T;
};

export type ValidationResult<T> = ValidationOk<T> | ValidationError;

const avatarIdPattern = /^[A-Za-z0-9._:-]{8,128}$/;
const MAX_BONES = 32;

export function validateAvatarId(value: string): boolean {
  return avatarIdPattern.test(value);
}

export function parseReport(input: unknown): ValidationResult<ReportPayload> {
  const root = asRecord(input);
  if (!root) {
    return { ok: false, error: 'JSON object required' };
  }

  const avatarId = asString(readKey(root, 'avatarId'));
  const avatarName = asString(readKey(root, 'avatarName'));
  const identityRaw = readKey(root, 'identityHash');
  const prefabRaw = readKey(root, 'prefabGuid');
  const fbxRaw = readKey(root, 'fbxGuid');
  if (!avatarId || !validateAvatarId(avatarId)) {
    return { ok: false, error: 'avatarId is invalid' };
  }
  if (!avatarName || avatarName.trim().length === 0) {
    return { ok: false, error: 'avatarName is required' };
  }
  if (avatarName.length > 128) {
    return { ok: false, error: 'avatarName is too long' };
  }
  const identityHash =
    identityRaw === undefined ? avatarId : asString(identityRaw);
  if (!identityHash || identityHash.length < 8 || identityHash.length > 128) {
    return { ok: false, error: 'identityHash is invalid' };
  }
  const prefabGuid = optionalString(prefabRaw, 64, 'prefabGuid');
  if (!prefabGuid.ok) {
    return prefabGuid;
  }
  const fbxGuid = optionalString(fbxRaw, 64, 'fbxGuid');
  if (!fbxGuid.ok) {
    return fbxGuid;
  }

  const bonesRaw = asArray(readKey(root, 'bones'));
  if (!bonesRaw || bonesRaw.length === 0) {
    return { ok: false, error: 'bones is required' };
  }
  if (bonesRaw.length > MAX_BONES) {
    return { ok: false, error: 'bones exceeds limit' };
  }
  const bones: ReportBone[] = [];
  for (const item of bonesRaw) {
    const bone = parseBone(item);
    if (!bone.ok) {
      return bone;
    }
    bones.push(bone.value);
  }

  const settings = parseSettings(readKey(root, 'settings'));
  if (!settings.ok) {
    return settings;
  }

  return {
    ok: true,
    value: {
      avatarId,
      avatarName: avatarName.trim(),
      identityHash,
      prefabGuid: prefabGuid.value,
      fbxGuid: fbxGuid.value,
      bones,
      settings: settings.value,
    },
  };
}

function optionalString(
  value: unknown,
  max: number,
  field: string,
): ValidationResult<string> {
  if (value === undefined) {
    return { ok: true, value: '' };
  }
  const text = asString(value);
  if (text === null) {
    return { ok: false, error: `${field} is invalid` };
  }
  if (text.length > max) {
    return { ok: false, error: `${field} is too long` };
  }
  return { ok: true, value: text };
}

function parseBone(input: unknown): ValidationResult<ReportBone> {
  const root = asRecord(input);
  if (!root) {
    return { ok: false, error: 'bone must be an object' };
  }
  const name = asString(readKey(root, 'name'));
  const pathRaw = readKey(root, 'path');
  const sideRaw = readKey(root, 'side');
  const length = asNumber(readKey(root, 'length'));
  const localPosition = parseVec3(readKey(root, 'localPosition'));
  if (!name || name.trim().length === 0) {
    return { ok: false, error: 'bone name is required' };
  }
  if (name.length > 128) {
    return { ok: false, error: 'bone name is too long' };
  }
  const path = optionalString(pathRaw, 512, 'bone path');
  if (!path.ok) {
    return path;
  }
  const side = optionalString(sideRaw, 16, 'bone side');
  if (!side.ok) {
    return side;
  }
  if (length === null) {
    return { ok: false, error: 'bone length is required' };
  }
  if (!localPosition.ok) {
    return localPosition;
  }
  return {
    ok: true,
    value: {
      name: name.trim(),
      path: path.value,
      side: side.value,
      localPosition: localPosition.value,
      length,
    },
  };
}

function parseSettings(input: unknown): ValidationResult<OppbSettings> {
  const root = asRecord(input);
  if (!root) {
    return { ok: false, error: 'settings is required' };
  }
  const leftLocalPosition = parseVec3(readKey(root, 'leftLocalPosition'));
  const rightLocalPosition = parseVec3(readKey(root, 'rightLocalPosition'));
  const leftEndpoint = parseVec3(readKey(root, 'leftEndpoint'));
  const rightEndpoint = parseVec3(readKey(root, 'rightEndpoint'));
  if (!leftLocalPosition.ok) {
    return leftLocalPosition;
  }
  if (!rightLocalPosition.ok) {
    return rightLocalPosition;
  }
  if (!leftEndpoint.ok) {
    return leftEndpoint;
  }
  if (!rightEndpoint.ok) {
    return rightEndpoint;
  }
  const leftBoneLength = asNumber(readKey(root, 'leftBoneLength'));
  const rightBoneLength = asNumber(readKey(root, 'rightBoneLength'));
  const breastSize = asNumber(readKey(root, 'breastSize'));
  const colliderRadius = asNumber(readKey(root, 'colliderRadius'));
  const jiggleStrength = asNumber(readKey(root, 'jiggleStrength'));
  const squishAmount = asNumber(readKey(root, 'squishAmount'));
  const stretchAmount = asNumber(readKey(root, 'stretchAmount'));
  const sideFlowAmount = asNumber(readKey(root, 'sideFlowAmount'));
  if (
    leftBoneLength === null ||
    rightBoneLength === null ||
    breastSize === null ||
    colliderRadius === null ||
    jiggleStrength === null ||
    squishAmount === null ||
    stretchAmount === null ||
    sideFlowAmount === null
  ) {
    return { ok: false, error: 'settings numeric fields are required' };
  }
  const weak = parseForces(readKey(root, 'weak'));
  const strong = parseForces(readKey(root, 'strong'));
  const weakGravity = parseForces(readKey(root, 'weakGravity'));
  const strongGravity = parseForces(readKey(root, 'strongGravity'));
  if (!weak.ok) {
    return weak;
  }
  if (!strong.ok) {
    return strong;
  }
  if (!weakGravity.ok) {
    return weakGravity;
  }
  if (!strongGravity.ok) {
    return strongGravity;
  }
  return {
    ok: true,
    value: {
      leftLocalPosition: leftLocalPosition.value,
      rightLocalPosition: rightLocalPosition.value,
      leftEndpoint: leftEndpoint.value,
      rightEndpoint: rightEndpoint.value,
      leftBoneLength,
      rightBoneLength,
      breastSize,
      colliderRadius,
      jiggleStrength,
      squishAmount,
      stretchAmount,
      sideFlowAmount,
      weak: weak.value,
      strong: strong.value,
      weakGravity: weakGravity.value,
      strongGravity: strongGravity.value,
    },
  };
}

function parseForces(input: unknown): ValidationResult<PhysBoneForces> {
  const root = asRecord(input);
  if (!root) {
    return { ok: false, error: 'physbone forces are required' };
  }
  const pull = asNumber(readKey(root, 'pull'));
  const spring = asNumber(readKey(root, 'spring'));
  const momentum = asNumber(readKey(root, 'momentum'));
  const stiffness = asNumber(readKey(root, 'stiffness'));
  const immobile = asNumber(readKey(root, 'immobile'));
  const gravity = asNumber(readKey(root, 'gravity'));
  const gravityFalloff = asNumber(readKey(root, 'gravityFalloff'));
  const radius = asNumber(readKey(root, 'radius'));
  const maxAngle = optionalNumber(root, 'maxAngle', 45);
  const stretchMotion = optionalNumber(root, 'stretchMotion', 0.35);
  const maxStretch = optionalNumber(root, 'maxStretch', 0.2);
  const maxSquish = optionalNumber(root, 'maxSquish', 0.25);
  const integrationType = optionalNumber(root, 'integrationType', 0);
  const omega0Hz = optionalNumber(root, 'omega0Hz', 2);
  const zeta = optionalNumber(root, 'zeta', 0.1);
  if (
    pull === null ||
    spring === null ||
    momentum === null ||
    stiffness === null ||
    immobile === null ||
    gravity === null ||
    gravityFalloff === null ||
    radius === null
  ) {
    return { ok: false, error: 'physbone force fields are required' };
  }
  if (!maxAngle.ok) {
    return maxAngle;
  }
  if (!stretchMotion.ok) {
    return stretchMotion;
  }
  if (!maxStretch.ok) {
    return maxStretch;
  }
  if (!maxSquish.ok) {
    return maxSquish;
  }
  if (!integrationType.ok) {
    return integrationType;
  }
  if (!omega0Hz.ok) {
    return omega0Hz;
  }
  if (!zeta.ok) {
    return zeta;
  }
  return {
    ok: true,
    value: {
      pull,
      spring,
      momentum,
      stiffness,
      immobile,
      gravity,
      gravityFalloff,
      radius,
      maxAngle: maxAngle.value,
      stretchMotion: stretchMotion.value,
      maxStretch: maxStretch.value,
      maxSquish: maxSquish.value,
      integrationType: integrationType.value,
      omega0Hz: omega0Hz.value,
      zeta: zeta.value,
    },
  };
}

function optionalNumber(
  root: Record<string, unknown>,
  key: string,
  fallback: number,
): ValidationResult<number> {
  const raw = readKey(root, key);
  if (raw === undefined) {
    return { ok: true, value: fallback };
  }
  const value = asNumber(raw);
  if (value === null) {
    return { ok: false, error: `${key} is invalid` };
  }
  return { ok: true, value };
}

function parseVec3(input: unknown): ValidationResult<Vec3> {
  const root = asRecord(input);
  if (!root) {
    return { ok: false, error: 'vector is required' };
  }
  const x = asNumber(readKey(root, 'x') ?? readKey(root, 'X'));
  const y = asNumber(readKey(root, 'y') ?? readKey(root, 'Y'));
  const z = asNumber(readKey(root, 'z') ?? readKey(root, 'Z'));
  if (x === null || y === null || z === null) {
    return { ok: false, error: 'vector components are required' };
  }
  return { ok: true, value: { x, y, z } };
}
