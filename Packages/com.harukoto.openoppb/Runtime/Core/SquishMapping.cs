using System;

namespace Harukoto.OpenOPPB
{
    public static class SquishMapping
    {
        public static Vec3 ScaleFromPhysBone(
            float squish,
            float stretch,
            bool grabbed,
            float angle,
            float squishAmount,
            float stretchAmount,
            float sideFlowAmount
        )
        {
            return ScaleFromPhysBone(
                squish,
                stretch,
                grabbed,
                angle,
                squishAmount,
                stretchAmount,
                sideFlowAmount,
                0f
            );
        }

        public static Vec3 ScaleFromPhysBone(
            float squish,
            float stretch,
            bool grabbed,
            float angle,
            float squishAmount,
            float stretchAmount,
            float sideFlowAmount,
            float volumePreserveStrength
        )
        {
            var squishClamped = Mathx.Clamp01(squish);
            var stretchClamped = Mathx.Clamp01(stretch);
            var angleClamped = Mathx.Clamp01(angle);
            var grabBoost = grabbed ? 0.18f : 0f;
            var compress = Mathx.Clamp01(squishClamped + grabBoost);
            var lengthScale =
                1f
                - compress * squishAmount
                + stretchClamped * stretchAmount
                - angleClamped * 0.04f;
            var radialScale =
                1f
                + compress * squishAmount * 0.85f
                - stretchClamped * stretchAmount * 0.45f
                + angleClamped * sideFlowAmount;
            lengthScale = Mathx.Clamp(lengthScale, 0.62f, 1.35f);
            radialScale = Mathx.Clamp(radialScale, 0.75f, 1.45f);
            var conserved = 1f / (float)Math.Sqrt(lengthScale);
            radialScale =
                radialScale * (1f - Mathx.Clamp01(volumePreserveStrength))
                + conserved * Mathx.Clamp01(volumePreserveStrength);
            radialScale +=
                angleClamped
                * Mathx.Clamp(sideFlowAmount, 0f, 0.6f)
                * 0.1f
                * Mathx.Clamp01(volumePreserveStrength);
            radialScale = Mathx.Clamp(radialScale, 0.75f, 1.45f);
            return new Vec3(radialScale, radialScale, lengthScale);
        }
    }
}
