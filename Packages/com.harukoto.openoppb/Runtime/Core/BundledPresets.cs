namespace Harukoto.OpenOPPB
{
    public static class BundledPresets
    {
        public static AvatarPreset ForSize(float breastSize)
        {
            var metrics = GenericDefaults.FallbackMetrics();
            metrics.BreastSize = Mathx.Clamp(breastSize, 0.55f, 1.85f);
            var preset = new AvatarPreset();
            preset.AvatarId = "bundled-default";
            preset.AvatarName = "bundled-default";
            preset.ReportCount = 0;
            preset.HasSettings = true;
            preset.Settings = GenericDefaults.Compute(metrics);
            preset.Left = new PresetBonePose();
            preset.Left.Name = "Breast_L";
            preset.Left.Length = metrics.AverageBoneLength;
            preset.Left.Radius = preset.Settings.ColliderRadius;
            preset.Left.LocalPosition = metrics.LeftLocalPosition;
            preset.Left.Endpoint = preset.Settings.LeftEndpoint;
            preset.Right = new PresetBonePose();
            preset.Right.Name = "Breast_R";
            preset.Right.Length = metrics.AverageBoneLength;
            preset.Right.Radius = preset.Settings.ColliderRadius;
            preset.Right.LocalPosition = metrics.RightLocalPosition;
            preset.Right.Endpoint = preset.Settings.RightEndpoint;
            return preset;
        }

        public static AvatarPreset Small()
        {
            return ForSize(0.7f);
        }

        public static AvatarPreset Medium()
        {
            return ForSize(1f);
        }

        public static AvatarPreset Large()
        {
            return ForSize(1.45f);
        }

        public static AvatarPreset PickBySize(float breastSize)
        {
            if (breastSize < 0.85f)
            {
                return Small();
            }

            if (breastSize > 1.25f)
            {
                return Large();
            }

            return Medium();
        }
    }
}
