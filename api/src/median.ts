import { modeString, sanitizePublicText } from './sanitize';
import type {
  AvatarPreset,
  OppbSettings,
  PhysBoneForces,
  PresetBone,
  ReportPayload,
  Vec3,
} from './types';

export function median(values: number[]): number {
  if (values.length === 0) {
    return 0;
  }
  const sorted = [...values].sort((a, b) => a - b);
  const mid = Math.floor(sorted.length / 2);
  if (sorted.length % 2 === 1) {
    return sorted[mid] ?? 0;
  }
  const left = sorted[mid - 1] ?? 0;
  const right = sorted[mid] ?? 0;
  return (left + right) / 2;
}

export function medianVec3(values: Vec3[]): Vec3 {
  return {
    x: median(values.map((item) => item.x)),
    y: median(values.map((item) => item.y)),
    z: median(values.map((item) => item.z)),
  };
}

export function medianForces(values: PhysBoneForces[]): PhysBoneForces {
  return {
    pull: median(values.map((item) => item.pull)),
    spring: median(values.map((item) => item.spring)),
    momentum: median(values.map((item) => item.momentum)),
    stiffness: median(values.map((item) => item.stiffness)),
    immobile: median(values.map((item) => item.immobile)),
    gravity: median(values.map((item) => item.gravity)),
    gravityFalloff: median(values.map((item) => item.gravityFalloff)),
    radius: median(values.map((item) => item.radius)),
    maxAngle: median(values.map((item) => item.maxAngle)),
    stretchMotion: median(values.map((item) => item.stretchMotion)),
    maxStretch: median(values.map((item) => item.maxStretch)),
    maxSquish: median(values.map((item) => item.maxSquish)),
    integrationType: Math.round(
      median(values.map((item) => item.integrationType)),
    ),
    omega0Hz: median(values.map((item) => item.omega0Hz)),
    zeta: median(values.map((item) => item.zeta)),
  };
}

export function medianSettings(values: OppbSettings[]): OppbSettings {
  return {
    leftLocalPosition: medianVec3(values.map((item) => item.leftLocalPosition)),
    rightLocalPosition: medianVec3(
      values.map((item) => item.rightLocalPosition),
    ),
    leftEndpoint: medianVec3(values.map((item) => item.leftEndpoint)),
    rightEndpoint: medianVec3(values.map((item) => item.rightEndpoint)),
    leftBoneLength: median(values.map((item) => item.leftBoneLength)),
    rightBoneLength: median(values.map((item) => item.rightBoneLength)),
    breastSize: median(values.map((item) => item.breastSize)),
    colliderRadius: median(values.map((item) => item.colliderRadius)),
    jiggleStrength: median(values.map((item) => item.jiggleStrength)),
    squishAmount: median(values.map((item) => item.squishAmount)),
    stretchAmount: median(values.map((item) => item.stretchAmount)),
    sideFlowAmount: median(values.map((item) => item.sideFlowAmount)),
    weak: medianForces(values.map((item) => item.weak)),
    strong: medianForces(values.map((item) => item.strong)),
    weakGravity: medianForces(values.map((item) => item.weakGravity)),
    strongGravity: medianForces(values.map((item) => item.strongGravity)),
  };
}

function pickBone(reports: ReportPayload[], side: string): PresetBone {
  const matched = reports
    .map((report) =>
      report.bones.find((bone) => bone.side.toLowerCase() === side),
    )
    .filter((bone): bone is NonNullable<typeof bone> => bone !== undefined);
  const fallback = reports.flatMap((report) => report.bones);
  const bones = matched.length > 0 ? matched : fallback;
  const settingsList = reports.map((report) => report.settings);
  const endpoint =
    side === 'left'
      ? medianVec3(settingsList.map((item) => item.leftEndpoint))
      : medianVec3(settingsList.map((item) => item.rightEndpoint));
  return {
    name: modeString(
      bones.map((bone) => sanitizePublicText(bone.name, 128) || side),
    ),
    localPosition: medianVec3(bones.map((bone) => bone.localPosition)),
    endpoint,
    length: median(bones.map((bone) => bone.length)),
    radius: median(settingsList.map((item) => item.colliderRadius)),
  };
}

export function aggregatePreset(
  avatarId: string,
  reports: ReportPayload[],
): AvatarPreset | null {
  if (reports.length === 0) {
    return null;
  }
  const settings = medianSettings(reports.map((report) => report.settings));
  const names = reports
    .map((report) => sanitizePublicText(report.avatarName, 128))
    .filter((name) => name.length > 0);
  return {
    avatarId,
    avatarName: modeString(names.length > 0 ? names : [avatarId]),
    reportCount: reports.length,
    left: pickBone(reports, 'left'),
    right: pickBone(reports, 'right'),
    settings,
  };
}
