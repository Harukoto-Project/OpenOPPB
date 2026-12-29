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
            return new Vec3(radialScale, radialScale, lengthScale);
        }
    }
}
