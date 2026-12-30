namespace Harukoto.OpenOPPB
{
    public static class PresetApply
    {
        public static OppbSettings Merge(OppbSettings generic, AvatarPreset preset)
        {
            var result = Clone(
                generic ?? GenericDefaults.Compute(GenericDefaults.FallbackMetrics())
            );
            if (preset == null)
            {
                return result;
            }

            if (preset.Left != null)
            {
                ApplyBone(result, preset.Left, true);
            }

            if (preset.Right != null)
            {
                ApplyBone(result, preset.Right, false);
            }

            if (preset.HasSettings && preset.Settings != null)
            {
                OverlaySettings(result, preset.Settings);
            }

            return result;
        }

        static void ApplyBone(OppbSettings result, PresetBonePose bone, bool left)
        {
            if (Mathx.IsFinite(bone.Length))
            {
                var length = Mathx.Clamp(bone.Length, 0.01f, 0.4f);
                if (left)
                {
                    result.LeftBoneLength = length;
                }
                else
                {
                    result.RightBoneLength = length;
                }
            }

            if (Mathx.IsFinite(bone.Radius))
            {
                result.ColliderRadius = Mathx.Clamp(bone.Radius, 0.005f, 0.25f);
            }

            if (IsFiniteVec(bone.LocalPosition))
            {
                if (left)
                {
                    result.LeftLocalPosition = bone.LocalPosition;
                }
                else
                {
                    result.RightLocalPosition = bone.LocalPosition;
                }
            }

            if (IsFiniteVec(bone.Endpoint))
            {
                if (left)
                {
                    result.LeftEndpoint = bone.Endpoint;
                }
                else
                {
                    result.RightEndpoint = bone.Endpoint;
                }
            }
        }

        static void OverlaySettings(OppbSettings target, OppbSettings source)
        {
            ApplyFinite(ref target.BreastSize, source.BreastSize, 0.3f, 2.5f);
            ApplyFinite(ref target.ColliderRadius, source.ColliderRadius, 0.005f, 0.25f);
            ApplyFinite(ref target.JiggleStrength, source.JiggleStrength, 0f, 1f);
            ApplyFinite(ref target.SquishAmount, source.SquishAmount, 0f, 0.6f);
            ApplyFinite(ref target.StretchAmount, source.StretchAmount, 0f, 0.6f);
            ApplyFinite(ref target.SideFlowAmount, source.SideFlowAmount, 0f, 0.6f);
            ApplyFinite(ref target.LeftBoneLength, source.LeftBoneLength, 0.01f, 0.4f);
            ApplyFinite(ref target.RightBoneLength, source.RightBoneLength, 0.01f, 0.4f);
            if (IsFiniteVec(source.LeftLocalPosition))
            {
                target.LeftLocalPosition = source.LeftLocalPosition;
            }

            if (IsFiniteVec(source.RightLocalPosition))
            {
                target.RightLocalPosition = source.RightLocalPosition;
            }

            if (IsFiniteVec(source.LeftEndpoint))
            {
                target.LeftEndpoint = source.LeftEndpoint;
            }

            if (IsFiniteVec(source.RightEndpoint))
            {
                target.RightEndpoint = source.RightEndpoint;
            }

            OverlayForces(target.Weak, source.Weak);
            OverlayForces(target.Strong, source.Strong);
            OverlayForces(target.WeakGravity, source.WeakGravity);
            OverlayForces(target.StrongGravity, source.StrongGravity);
            if (source.WaterBalloon != null)
            {
                target.WaterBalloon = source.WaterBalloon.Clone();
            }
        }

        static void OverlayForces(PhysBoneForces target, PhysBoneForces source)
        {
            if (target == null || source == null)
            {
                return;
            }

            ApplyFinite(ref target.Pull, source.Pull, 0f, 1f);
            ApplyFinite(ref target.Spring, source.Spring, 0f, 1f);
            ApplyFinite(ref target.Momentum, source.Momentum, 0f, 1f);
            ApplyFinite(ref target.Stiffness, source.Stiffness, 0f, 1f);
            ApplyFinite(ref target.Immobile, source.Immobile, 0f, 1f);
            ApplyFinite(ref target.Gravity, source.Gravity, -1f, 1f);
            ApplyFinite(ref target.GravityFalloff, source.GravityFalloff, 0f, 1f);
            ApplyFinite(ref target.Radius, source.Radius, 0.005f, 0.25f);
            ApplyFinite(ref target.MaxAngle, source.MaxAngle, 1f, 180f);
            ApplyFinite(ref target.StretchMotion, source.StretchMotion, 0f, 1f);
            ApplyFinite(ref target.MaxStretch, source.MaxStretch, 0f, 1f);
            ApplyFinite(ref target.MaxSquish, source.MaxSquish, 0f, 1f);
            ApplyFinite(ref target.Omega0Hz, source.Omega0Hz, 0.2f, 8f);
            ApplyFinite(ref target.Zeta, source.Zeta, 0.01f, 1f);
            if (source.IntegrationType == 0 || source.IntegrationType == 1)
            {
                target.IntegrationType = source.IntegrationType;
            }
        }

        static void ApplyFinite(ref float target, float source, float min, float max)
        {
            if (Mathx.IsFinite(source))
            {
                target = Mathx.Clamp(source, min, max);
            }
        }

        static bool IsFiniteVec(Vec3 value)
        {
            return Mathx.IsFinite(value.X) && Mathx.IsFinite(value.Y) && Mathx.IsFinite(value.Z);
        }

        public static OppbSettings Clone(OppbSettings source)
        {
            var clone = new OppbSettings();
            clone.LeftLocalPosition = source.LeftLocalPosition;
            clone.RightLocalPosition = source.RightLocalPosition;
            clone.LeftEndpoint = source.LeftEndpoint;
            clone.RightEndpoint = source.RightEndpoint;
            clone.LeftBoneLength = source.LeftBoneLength;
            clone.RightBoneLength = source.RightBoneLength;
            clone.BreastSize = source.BreastSize;
            clone.ColliderRadius = source.ColliderRadius;
            clone.JiggleStrength = source.JiggleStrength;
            clone.SquishAmount = source.SquishAmount;
            clone.StretchAmount = source.StretchAmount;
            clone.SideFlowAmount = source.SideFlowAmount;
            clone.Weak = CloneForcesPublic(source.Weak);
            clone.Strong = CloneForcesPublic(source.Strong);
            clone.WeakGravity = CloneForcesPublic(source.WeakGravity);
            clone.StrongGravity = CloneForcesPublic(source.StrongGravity);
            clone.WaterBalloon =
                source.WaterBalloon == null
                    ? new WaterBalloonSettings()
                    : source.WaterBalloon.Clone();
            return clone;
        }

        public static PhysBoneForces CloneForcesPublic(PhysBoneForces source)
        {
            var clone = new PhysBoneForces();
            if (source == null)
            {
                return clone;
            }

            clone.Pull = source.Pull;
            clone.Spring = source.Spring;
            clone.Momentum = source.Momentum;
            clone.Stiffness = source.Stiffness;
            clone.Immobile = source.Immobile;
            clone.Gravity = source.Gravity;
            clone.GravityFalloff = source.GravityFalloff;
            clone.Radius = source.Radius;
            clone.MaxAngle = source.MaxAngle;
            clone.StretchMotion = source.StretchMotion;
            clone.MaxStretch = source.MaxStretch;
            clone.MaxSquish = source.MaxSquish;
            clone.IntegrationType = source.IntegrationType;
            clone.Omega0Hz = source.Omega0Hz;
            clone.Zeta = source.Zeta;
            return clone;
        }
    }
}
