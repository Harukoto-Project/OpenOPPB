using System;

namespace Harukoto.OpenOPPB
{
    public static class SpringDamperMapping
    {
        public const float DefaultOmega0Hz = 2f;
        public const float WeakZeta = 0.10f;
        public const float StrongZeta = 0.40f;

        public static float OmegaRad(float omega0Hz)
        {
            return (float)(2.0 * Math.PI * omega0Hz);
        }

        public static float SizeAdjustedOmega0Hz(float omega0Hz, float breastSize)
        {
            var size = Math.Max(0.35f, breastSize);
            return omega0Hz / (float)Math.Sqrt(size);
        }

        public static PhysBoneForces Map(
            float omega0Hz,
            float zeta,
            float breastSize,
            float boneLength,
            bool extraGravity
        )
        {
            var size = Mathx.Clamp(breastSize, 0.55f, 1.85f);
            var length = Mathx.Clamp(boneLength, 0.02f, 0.25f);
            var omegaEff = SizeAdjustedOmega0Hz(omega0Hz, size);
            var zetaClamped = Mathx.Clamp(zeta, 0.02f, 0.95f);
            var omegaNorm = Mathx.Clamp(omegaEff / 4f, 0.15f, 1f);
            var decay = (float)Math.Exp(-zetaClamped * Math.PI);
            var forces = new PhysBoneForces();
            forces.Omega0Hz = omegaEff;
            forces.Zeta = zetaClamped;
            forces.IntegrationType = 0;
            forces.Pull = Mathx.Clamp(
                0.10f + 0.22f * omegaNorm + 0.10f * zetaClamped,
                0.06f,
                0.55f
            );
            forces.Spring = Mathx.Clamp(0.18f + 0.74f * decay, 0.18f, 0.95f);
            forces.Momentum = Mathx.Clamp(forces.Spring * 0.92f, 0.12f, 0.92f);
            forces.Stiffness = Mathx.Clamp(0.06f + 0.50f * zetaClamped, 0.04f, 0.48f);
            forces.Immobile = Mathx.Clamp(0.18f + 0.62f * zetaClamped, 0.12f, 0.62f);
            var gravityBase = Mathx.Clamp(0.16f + 0.20f * size, 0.12f, 0.58f);
            forces.Gravity = extraGravity
                ? Mathx.Clamp(gravityBase * 1.35f, 0.16f, 0.75f)
                : gravityBase;
            forces.GravityFalloff = extraGravity ? 0.28f : 0.48f;
            forces.Radius = Mathx.Clamp(length * 0.55f * (0.85f + 0.15f * size), 0.018f, 0.12f);
            forces.MaxAngle = Mathx.Clamp(38f + 10f * size, 30f, 60f);
            forces.StretchMotion = 0.35f;
            forces.MaxStretch = Mathx.Clamp(0.18f + 0.10f * size, 0.12f, 0.40f);
            forces.MaxSquish = Mathx.Clamp(0.22f + 0.12f * size, 0.16f, 0.48f);
            return forces;
        }

        public static PhysBoneForces MapWeak(float breastSize, float boneLength, bool extraGravity)
        {
            return Map(DefaultOmega0Hz, WeakZeta, breastSize, boneLength, extraGravity);
        }

        public static PhysBoneForces MapStrong(
            float breastSize,
            float boneLength,
            bool extraGravity
        )
        {
            return Map(DefaultOmega0Hz, StrongZeta, breastSize, boneLength, extraGravity);
        }
    }
}
