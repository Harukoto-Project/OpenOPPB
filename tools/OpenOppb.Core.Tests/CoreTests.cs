using System.IO;
using Harukoto.OpenOPPB;
using Xunit;

namespace OpenOppb.Core.Tests
{
    public sealed class CoreTests
    {
        [Fact]
        public void MatchesCommonBreastBoneNames()
        {
            var match = BoneNameMatcher.Match(new[] { "Chest", "Breast_L", "Breast_R", "Hair_L" });
            Assert.True(match.FoundBoth);
            Assert.Equal("Breast_L", match.LeftName);
            Assert.Equal("Breast_R", match.RightName);
        }

        [Fact]
        public void MatchesJapaneseAndDottedNames()
        {
            var match = BoneNameMatcher.Match(new[] { "胸.L", "胸.R", "Spine" });
            Assert.True(match.FoundBoth);
            Assert.Equal("胸.L", match.LeftName);
            Assert.Equal("胸.R", match.RightName);
        }

        [Fact]
        public void MatchesOppaiLeftRight()
        {
            var match = BoneNameMatcher.Match(new[] { "OppaiLeft", "OppaiRight" });
            Assert.True(match.FoundBoth);
        }

        [Fact]
        public void WeakDampingKeepsMoreSpringThanStrongDamping()
        {
            var weak = SpringDamperMapping.MapWeak(1f, 0.08f, false);
            var strong = SpringDamperMapping.MapStrong(1f, 0.08f, false);
            Assert.True(weak.Spring > strong.Spring);
            Assert.True(strong.Immobile > weak.Immobile);
            Assert.True(strong.Stiffness > weak.Stiffness);
            Assert.Equal(0.10f, weak.Zeta);
            Assert.Equal(0.40f, strong.Zeta);
        }

        [Fact]
        public void LargerBreastsGetLargerColliderAndLowerFrequency()
        {
            var small = BreastMetrics.FromMeasurements(
                new Vec3(-0.06f, 0.04f, 0.09f),
                new Vec3(0.06f, 0.04f, 0.09f),
                Vec3.Zero,
                0.05f,
                0.05f
            );
            var large = BreastMetrics.FromMeasurements(
                new Vec3(-0.11f, 0.05f, 0.13f),
                new Vec3(0.11f, 0.05f, 0.13f),
                Vec3.Zero,
                0.12f,
                0.12f
            );
            var smallDefaults = GenericDefaults.Compute(small);
            var largeDefaults = GenericDefaults.Compute(large);
            Assert.True(largeDefaults.ColliderRadius > smallDefaults.ColliderRadius);
            Assert.True(largeDefaults.BreastSize > smallDefaults.BreastSize);
            Assert.True(largeDefaults.Weak.Omega0Hz < smallDefaults.Weak.Omega0Hz);
        }

        [Fact]
        public void StrongDampingReducesSimulatedPeak()
        {
            var weakPeak = SpringDamperSim.PeakAbsDisplacement(2f, 0.10f, 2f, 0.005f, 3f, 5f, 1200);
            var strongPeak = SpringDamperSim.PeakAbsDisplacement(
                2f,
                0.40f,
                2f,
                0.005f,
                3f,
                5f,
                1200
            );
            Assert.True(weakPeak > strongPeak);
        }

        [Fact]
        public void SquishIncreasesRadialScale()
        {
            var rest = SquishMapping.ScaleFromPhysBone(0f, 0f, false, 0f, 0.2f, 0.12f, 0.1f);
            var squished = SquishMapping.ScaleFromPhysBone(1f, 0f, true, 0f, 0.2f, 0.12f, 0.1f);
            Assert.True(squished.X > rest.X);
            Assert.True(squished.Z < rest.Z);
        }

        [Fact]
        public void MissingPresetKeepsGenericDefaults()
        {
            var generic = GenericDefaults.Compute(GenericDefaults.FallbackMetrics());
            var merged = PresetApply.Merge(generic, null);
            Assert.Equal(generic.ColliderRadius, merged.ColliderRadius);
            Assert.Equal(generic.Weak.Pull, merged.Weak.Pull);
        }

        [Fact]
        public void PresetAppliesZeroJiggleAndSquish()
        {
            var generic = GenericDefaults.Compute(GenericDefaults.FallbackMetrics());
            var preset = new AvatarPreset();
            preset.HasSettings = true;
            preset.Settings = PresetApply.Clone(generic);
            preset.Settings.JiggleStrength = 0f;
            preset.Settings.SquishAmount = 0f;
            preset.Settings.Weak.Pull = 0f;
            preset.Settings.Weak.Gravity = 0f;
            var merged = PresetApply.Merge(generic, preset);
            Assert.Equal(0f, merged.JiggleStrength);
            Assert.Equal(0f, merged.SquishAmount);
            Assert.Equal(0f, merged.Weak.Pull);
            Assert.Equal(0f, merged.Weak.Gravity);
        }

        [Fact]
        public void IdentityHashIgnoresAvatarNameAndUsesBoneNames()
        {
            var first = IdentityHash.Compute("prefab", "fbx", "Breast_L", "Breast_R");
            var second = IdentityHash.Compute("prefab", "fbx", "Breast_L", "Breast_R");
            var renamedBones = IdentityHash.Compute("prefab", "fbx", "Oppai_L", "Oppai_R");
            Assert.Equal(first, second);
            Assert.NotEqual(first, renamedBones);
            Assert.Equal(64, first.Length);
        }

        [Fact]
        public void GeneratedNatuPyCatalogHasAllPresetsAndReliabilityFlags()
        {
            var path = PresetPath();
            var catalog = NatuPyPresetCatalog.FromJson(File.ReadAllText(path));
            var presets = catalog.GetAll();
            Assert.Equal(36, presets.Length);
            foreach (var preset in presets)
            {
                Assert.InRange(preset.Omega0Hz, 0.2f, 8f);
                Assert.InRange(preset.Zeta, 0.02f, 0.95f);
                Assert.InRange(preset.Pull, 0f, 1f);
                Assert.InRange(preset.Spring, 0f, 1f);
                Assert.InRange(preset.Momentum, 0f, 1f);
                Assert.InRange(preset.Stiffness, 0f, 1f);
                Assert.InRange(preset.Immobile, 0f, 1f);
                Assert.NotNull(preset.WaterBalloon);
                Assert.InRange(preset.WaterBalloon.SecondaryBlendWeight, 0f, 1f);
                Assert.InRange(preset.WaterBalloon.SecondaryOmegaRatio, 0.2f, 2f);
                Assert.InRange(preset.WaterBalloon.VolumePreserveStrength, 0f, 1f);
                Assert.Equal(preset.Condition == "sports", preset.LowReliability);
                Assert.Equal(
                    preset.Condition == "sports",
                    !string.IsNullOrEmpty(preset.ReliabilityNote)
                );
            }
        }

        [Fact]
        public void SquishVolumePreservationKeepsApproximateVolume()
        {
            var scale = SquishMapping.ScaleFromPhysBone(
                0.8f,
                0.1f,
                false,
                0f,
                0.2f,
                0.12f,
                0.1f,
                1f
            );
            Assert.InRange(scale.X * scale.X * scale.Z, 0.97f, 1.03f);
        }

        [Fact]
        public void NatuPyApplyCopiesSettingsWithoutMutatingGeneric()
        {
            var generic = GenericDefaults.Compute(GenericDefaults.FallbackMetrics());
            var before = generic.Weak.Pull;
            var catalog = NatuPyPresetCatalog.FromJson(File.ReadAllText(PresetPath()));
            var preset = catalog.Find(400f, "none");
            var applied = NatuPyPresetCatalog.ApplyTo(generic, preset);
            Assert.Equal(before, generic.Weak.Pull);
            Assert.Equal(preset.Pull, applied.Weak.Pull);
            Assert.Equal(
                preset.WaterBalloon.SecondaryBlendWeight,
                applied.WaterBalloon.SecondaryBlendWeight
            );
            Assert.NotSame(generic.WaterBalloon, applied.WaterBalloon);
        }

        static string PresetPath()
        {
            var directory = new DirectoryInfo(Directory.GetCurrentDirectory());
            while (directory != null)
            {
                var path = Path.Combine(
                    directory.FullName,
                    "Packages/com.harukoto.openoppb/Runtime/Resources/OpenOppbNatuPyPresets.json"
                );
                if (File.Exists(path))
                    return path;
                directory = directory.Parent;
            }
            throw new FileNotFoundException("OpenOppbNatuPyPresets.json");
        }
    }
}
