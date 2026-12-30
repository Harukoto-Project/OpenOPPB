using System;

namespace Harukoto.OpenOPPB
{
    public static class GenericDefaults
    {
        public static OppbSettings Compute(BreastMetrics metrics)
        {
            if (metrics == null)
            {
                metrics = BreastMetrics.FromMeasurements(
                    new Vec3(-0.08f, 0.04f, 0.10f),
                    new Vec3(0.08f, 0.04f, 0.10f),
                    Vec3.Zero,
                    0.08f,
                    0.08f
                );
            }

            var settings = new OppbSettings();
            settings.LeftBoneLength = metrics.LeftBoneLength;
            settings.RightBoneLength = metrics.RightBoneLength;
            settings.BreastSize = metrics.BreastSize;
            settings.LeftLocalPosition = metrics.LeftLocalPosition;
            settings.RightLocalPosition = metrics.RightLocalPosition;
            settings.LeftEndpoint = EndpointFromLength(metrics.LeftBoneLength, true);
            settings.RightEndpoint = EndpointFromLength(metrics.RightBoneLength, false);
            settings.ColliderRadius = Mathx.Clamp(
                metrics.AverageBoneLength * 0.58f * (0.80f + 0.20f * metrics.BreastSize),
                0.018f,
                0.12f
            );
            settings.JiggleStrength = Mathx.Clamp(0.55f + 0.25f * metrics.BreastSize, 0.45f, 1f);
            settings.Weak = SpringDamperMapping.MapWeak(
                metrics.BreastSize,
                metrics.AverageBoneLength,
                false
            );
            settings.Strong = SpringDamperMapping.MapStrong(
                metrics.BreastSize,
                metrics.AverageBoneLength,
                false
            );
            settings.WeakGravity = SpringDamperMapping.MapWeak(
                metrics.BreastSize,
                metrics.AverageBoneLength,
                true
            );
            settings.StrongGravity = SpringDamperMapping.MapStrong(
                metrics.BreastSize,
                metrics.AverageBoneLength,
                true
            );
            settings.Weak.Radius = settings.ColliderRadius;
            settings.Strong.Radius = settings.ColliderRadius;
            settings.WeakGravity.Radius = settings.ColliderRadius;
            settings.StrongGravity.Radius = settings.ColliderRadius;
            settings.SquishAmount = Mathx.Clamp(0.16f + 0.08f * metrics.BreastSize, 0.12f, 0.32f);
            settings.StretchAmount = Mathx.Clamp(0.10f + 0.06f * metrics.BreastSize, 0.08f, 0.24f);
            settings.SideFlowAmount = Mathx.Clamp(0.08f + 0.05f * metrics.BreastSize, 0.06f, 0.20f);
            settings.WaterBalloon = WaterBalloonSettings.CreateDefault(
                settings.Weak,
                metrics.BreastSize,
                false
            );
            return settings;
        }

        public static Vec3 EndpointFromLength(float boneLength, bool left)
        {
            var length = Math.Max(0.02f, boneLength);
            var outward = left ? -0.18f : 0.18f;
            return new Vec3(outward * length, -0.12f * length, length);
        }

        public static BreastMetrics FallbackMetrics()
        {
            return BreastMetrics.FromMeasurements(
                new Vec3(-0.08f, 0.05f, 0.11f),
                new Vec3(0.08f, 0.05f, 0.11f),
                Vec3.Zero,
                0.08f,
                0.08f
            );
        }
    }
}
