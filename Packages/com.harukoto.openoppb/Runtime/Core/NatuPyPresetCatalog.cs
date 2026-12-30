using System;
using System.Collections.Generic;

namespace Harukoto.OpenOPPB
{
    public sealed class NatuPyPresetCatalog
    {
        readonly NatuPyStandardPreset[] presets;

        public NatuPyPresetCatalog(NatuPyStandardPreset[] values)
        {
            presets = values ?? new NatuPyStandardPreset[0];
        }

        public static NatuPyPresetCatalog FromJson(string json)
        {
            return new NatuPyPresetCatalog(NatuPyPresetJson.Deserialize(json).Presets);
        }

        public NatuPyStandardPreset[] GetAll()
        {
            return (NatuPyStandardPreset[])presets.Clone();
        }

        public NatuPyStandardPreset Find(float volumeMl, string condition)
        {
            for (var i = 0; i < presets.Length; i++)
                if (
                    Math.Abs(presets[i].VolumeMl - volumeMl) < 0.01f
                    && string.Equals(
                        presets[i].Condition,
                        condition,
                        StringComparison.OrdinalIgnoreCase
                    )
                )
                    return presets[i];
            return null;
        }

        public static OppbSettings ApplyTo(OppbSettings generic, NatuPyStandardPreset preset)
        {
            var result = PresetApply.Clone(
                generic ?? GenericDefaults.Compute(GenericDefaults.FallbackMetrics())
            );
            if (preset == null)
                return result;
            var primary = new PhysBoneForces();
            primary.Pull = preset.Pull;
            primary.Spring = preset.Spring;
            primary.Momentum = preset.Momentum;
            primary.Stiffness = preset.Stiffness;
            primary.Immobile = preset.Immobile;
            primary.Gravity = preset.Gravity;
            primary.GravityFalloff = preset.GravityFalloff;
            primary.MaxAngle = preset.MaxAngle;
            primary.StretchMotion = preset.StretchMotion;
            primary.MaxStretch = preset.MaxStretch;
            primary.MaxSquish = preset.MaxSquish;
            primary.Omega0Hz = preset.Omega0Hz;
            primary.Zeta = preset.Zeta;
            primary.Radius = result.ColliderRadius;
            result.Weak = PresetApply.CloneForcesPublic(primary);
            result.Strong = PresetApply.CloneForcesPublic(primary);
            result.WeakGravity = PresetApply.CloneForcesPublic(primary);
            result.StrongGravity = PresetApply.CloneForcesPublic(primary);
            result.Strong.Zeta = Mathx.Clamp(primary.Zeta + 0.2f, 0f, 1.2f);
            result.Strong.Stiffness = Mathx.Clamp(primary.Stiffness + 0.08f, 0f, 1f);
            result.Strong.Immobile = Mathx.Clamp(primary.Immobile + 0.08f, 0f, 1f);
            result.Strong.Spring = Mathx.Clamp(primary.Spring * 0.82f, 0f, 1f);
            result.Strong.Momentum = Mathx.Clamp(primary.Momentum * 0.82f, 0f, 1f);
            result.WeakGravity.Gravity = primary.Gravity * 1.35f;
            result.WeakGravity.GravityFalloff = Math.Min(primary.GravityFalloff, 0.28f);
            result.StrongGravity.Gravity = primary.Gravity * 1.35f;
            result.StrongGravity.GravityFalloff = Math.Min(primary.GravityFalloff, 0.28f);
            result.StrongGravity.Zeta = result.Strong.Zeta;
            result.StrongGravity.Stiffness = result.Strong.Stiffness;
            result.StrongGravity.Immobile = result.Strong.Immobile;
            result.StrongGravity.Spring = result.Strong.Spring;
            result.StrongGravity.Momentum = result.Strong.Momentum;
            result.BreastSize = Mathx.Clamp(preset.VolumeMl / 400f, 0.3f, 2.5f);
            result.WaterBalloon =
                preset.WaterBalloon == null
                    ? WaterBalloonSettings.CreateDefault(primary, result.BreastSize, false)
                    : preset.WaterBalloon.Clone();
            result.WaterBalloon.SecondaryForces.Radius = result.ColliderRadius;
            return result;
        }
    }
}
