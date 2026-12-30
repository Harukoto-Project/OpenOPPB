using System;

namespace Harukoto.OpenOPPB
{
    [Serializable]
    public sealed class WaterBalloonSettings
    {
        public float SecondaryBlendWeight;
        public float SecondaryOmegaRatio;
        public float SecondaryZetaRatio;
        public float VolumePreserveStrength;
        public PhysBoneForces SecondaryForces;

        public WaterBalloonSettings()
        {
            SecondaryForces = new PhysBoneForces();
        }

        public static WaterBalloonSettings CreateDefault(PhysBoneForces primary, float breastSize)
        {
            var result = new WaterBalloonSettings();
            result.SecondaryBlendWeight = 0.22f;
            result.SecondaryOmegaRatio = 0.72f;
            result.SecondaryZetaRatio = 0.82f;
            result.VolumePreserveStrength = 0.72f;
            var source = primary ?? SpringDamperMapping.MapWeak(breastSize, 0.08f, false);
            result.SecondaryForces = PresetApply.CloneForcesPublic(source);
            result.SecondaryForces.Omega0Hz = Mathx.Clamp(
                source.Omega0Hz * result.SecondaryOmegaRatio,
                0.2f,
                8f
            );
            result.SecondaryForces.Zeta = Mathx.Clamp(
                source.Zeta * result.SecondaryZetaRatio,
                0.02f,
                0.95f
            );
            result.SecondaryForces.Pull = Mathx.Clamp(
                1f
                    - (float)
                        Math.Exp(
                            -2f
                                * Math.PI
                                * result.SecondaryForces.Omega0Hz
                                * result.SecondaryForces.Zeta
                                / 20f
                        ),
                0f,
                1f
            );
            result.SecondaryForces.Spring = Mathx.Clamp(
                result.SecondaryForces.Omega0Hz / 8f,
                0f,
                1f
            );
            result.SecondaryForces.Momentum = Mathx.Clamp(1f - result.SecondaryForces.Zeta, 0f, 1f);
            result.SecondaryForces.Stiffness = Mathx.Clamp(
                source.Stiffness * result.SecondaryZetaRatio,
                0f,
                1f
            );
            return result;
        }

        public WaterBalloonSettings Clone()
        {
            var result = new WaterBalloonSettings();
            result.SecondaryBlendWeight = SecondaryBlendWeight;
            result.SecondaryOmegaRatio = SecondaryOmegaRatio;
            result.SecondaryZetaRatio = SecondaryZetaRatio;
            result.VolumePreserveStrength = VolumePreserveStrength;
            result.SecondaryForces = PresetApply.CloneForcesPublic(SecondaryForces);
            return result;
        }
    }
}
