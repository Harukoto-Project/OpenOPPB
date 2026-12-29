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
                if (!string.IsNullOrEmpty(preset.Left.Name) || preset.Left.Length > 0f)
                {
                    if (preset.Left.Length > 0.01f)
                    {
                        result.LeftBoneLength = preset.Left.Length;
                    }

                    if (preset.Left.Radius > 0.005f)
                    {
                        result.ColliderRadius = preset.Left.Radius;
                    }

                    result.LeftLocalPosition = preset.Left.LocalPosition;
                    if (preset.Left.Endpoint.Magnitude > 0.005f)
                    {
                        result.LeftEndpoint = preset.Left.Endpoint;
                    }
                }
            }

            if (preset.Right != null)
            {
                if (preset.Right.Length > 0.01f)
                {
                    result.RightBoneLength = preset.Right.Length;
                }

                result.RightLocalPosition = preset.Right.LocalPosition;
                if (preset.Right.Endpoint.Magnitude > 0.005f)
                {
                    result.RightEndpoint = preset.Right.Endpoint;
                }
            }

            if (preset.HasSettings && preset.Settings != null)
            {
                OverlaySettings(result, preset.Settings);
            }

            return result;
        }

        static void OverlaySettings(OppbSettings target, OppbSettings source)
        {
            if (source.BreastSize > 0.2f)
            {
                target.BreastSize = source.BreastSize;
            }

            if (source.ColliderRadius > 0.005f)
            {
                target.ColliderRadius = source.ColliderRadius;
            }

            if (source.JiggleStrength > 0.05f)
            {
                target.JiggleStrength = source.JiggleStrength;
            }

            if (source.SquishAmount > 0.01f)
            {
                target.SquishAmount = source.SquishAmount;
            }

            if (source.StretchAmount > 0.01f)
            {
                target.StretchAmount = source.StretchAmount;
            }

            if (source.SideFlowAmount > 0.01f)
            {
                target.SideFlowAmount = source.SideFlowAmount;
            }

            OverlayForces(target.Weak, source.Weak);
            OverlayForces(target.Strong, source.Strong);
            OverlayForces(target.WeakGravity, source.WeakGravity);
            OverlayForces(target.StrongGravity, source.StrongGravity);
        }

        static void OverlayForces(PhysBoneForces target, PhysBoneForces source)
        {
            if (target == null || source == null)
            {
                return;
            }

            if (source.Pull > 0f)
            {
                target.Pull = Mathx.Clamp01(source.Pull);
            }

            if (source.Spring > 0f)
            {
                target.Spring = Mathx.Clamp01(source.Spring);
            }

            if (source.Momentum > 0f)
            {
                target.Momentum = Mathx.Clamp01(source.Momentum);
            }

            if (source.Stiffness > 0f)
            {
                target.Stiffness = Mathx.Clamp01(source.Stiffness);
            }

            if (source.Immobile > 0f)
            {
                target.Immobile = Mathx.Clamp01(source.Immobile);
            }

            if (source.Gravity != 0f)
            {
                target.Gravity = Mathx.Clamp(source.Gravity, -1f, 1f);
            }

            if (source.GravityFalloff > 0f)
            {
                target.GravityFalloff = Mathx.Clamp01(source.GravityFalloff);
            }

            if (source.Radius > 0.005f)
            {
                target.Radius = source.Radius;
            }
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
            clone.Weak = CloneForces(source.Weak);
            clone.Strong = CloneForces(source.Strong);
            clone.WeakGravity = CloneForces(source.WeakGravity);
            clone.StrongGravity = CloneForces(source.StrongGravity);
            return clone;
        }

        static PhysBoneForces CloneForces(PhysBoneForces source)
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
