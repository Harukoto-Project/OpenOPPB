using System;

namespace Harukoto.OpenOPPB
{
    [Serializable]
    public sealed class WaterBalloonSettings
    {
        public bool Enabled;
        public float SecondaryBlendWeight;
        public float SecondaryOmegaRatio;
        public float SecondaryZetaRatio;
        public float VolumePreserveStrength;
        public float AfterglowBoost;
        public PhysBoneForces SecondaryForces;

        public WaterBalloonSettings()
        {
            SecondaryForces = new PhysBoneForces();
        }

        public static WaterBalloonSettings CreateDefault(
            PhysBoneForces primary,
            float breastSize,
            bool enabled
        )
        {
            var result = new WaterBalloonSettings();
            result.Enabled = enabled;
            result.SecondaryBlendWeight = 0.22f;
            result.SecondaryOmegaRatio = 0.72f;
            result.SecondaryZetaRatio = 0.82f;
            result.VolumePreserveStrength = 0.72f;
            result.AfterglowBoost = 0.18f;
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
            return result;
        }

        public WaterBalloonSettings Clone()
        {
            var result = new WaterBalloonSettings();
            result.Enabled = Enabled;
            result.SecondaryBlendWeight = SecondaryBlendWeight;
            result.SecondaryOmegaRatio = SecondaryOmegaRatio;
            result.SecondaryZetaRatio = SecondaryZetaRatio;
            result.VolumePreserveStrength = VolumePreserveStrength;
            result.AfterglowBoost = AfterglowBoost;
            result.SecondaryForces = PresetApply.CloneForcesPublic(SecondaryForces);
            return result;
        }
    }
}
