using System;

namespace Harukoto.OpenOPPB
{
    public sealed class BreastMetrics
    {
        public float LeftBoneLength;
        public float RightBoneLength;
        public float AverageBoneLength;
        public float Spacing;
        public float BreastSize;
        public Vec3 LeftLocalPosition;
        public Vec3 RightLocalPosition;

        public static BreastMetrics FromMeasurements(
            Vec3 leftWorld,
            Vec3 rightWorld,
            Vec3 chestWorld,
            float leftBoneLength,
            float rightBoneLength
        )
        {
            var metrics = new BreastMetrics();
            metrics.LeftBoneLength = Math.Max(0.02f, leftBoneLength);
            metrics.RightBoneLength = Math.Max(0.02f, rightBoneLength);
            metrics.AverageBoneLength = (metrics.LeftBoneLength + metrics.RightBoneLength) * 0.5f;
            metrics.Spacing = Math.Max(0.04f, Mathx.Distance(leftWorld, rightWorld));
            var lengthSize = Mathx.SafeDiv(metrics.AverageBoneLength, 0.08f, 1f);
            var spacingSize = Mathx.SafeDiv(metrics.Spacing, 0.16f, 1f);
            metrics.BreastSize = Mathx.Clamp(
                lengthSize * 0.55f + spacingSize * 0.45f,
                0.55f,
                1.85f
            );
            metrics.LeftLocalPosition = leftWorld - chestWorld;
            metrics.RightLocalPosition = rightWorld - chestWorld;
            return metrics;
        }
    }
}
