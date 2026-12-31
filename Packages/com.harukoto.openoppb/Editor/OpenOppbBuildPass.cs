using System.Collections.Generic;
using nadena.dev.ndmf;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.UIElements;
using VRC.Dynamics;
using VRC.SDK3.Dynamics.Constraint.Components;
using VRC.SDK3.Dynamics.PhysBone.Components;

[assembly: ExportsPlugin(typeof(Harukoto.OpenOPPB.Editor.OpenOppbPlugin))]

namespace Harukoto.OpenOPPB.Editor
{
    public sealed class OpenOppbPlugin : Plugin<OpenOppbPlugin>
    {
        public override string QualifiedName
        {
            get { return "com.harukoto.openoppb"; }
        }

        public override string DisplayName
        {
            get { return "OpenOPPB"; }
        }

        protected override void Configure()
        {
            InPhase(BuildPhase.Transforming)
                .BeforePlugin("nadena.dev.modular-avatar")
                .Run("OpenOPPB", ctx => OpenOppbBuildPass.Apply(ctx.AvatarRootObject));

            InPhase(BuildPhase.Optimizing)
                .AfterPlugin("nadena.dev.modular-avatar")
                .Run(
                    "Remove OpenOPPB components",
                    ctx => OpenOppbBuildPass.RemoveComponents(ctx.AvatarRootObject)
                );
        }
    }

    public static class OpenOppbBuildPass
    {
        public static void RemoveComponents(GameObject avatarRoot)
        {
            OpenOppbComponentCleanup.RemoveComponents(avatarRoot);
        }

        public static void Apply(GameObject avatarRoot)
        {
            if (avatarRoot == null)
            {
                return;
            }

            var root = avatarRoot.GetComponentInChildren<OpenOppbRoot>(true);
            if (root == null)
            {
                return;
            }

            if (root.KeepExistingBreastPhysics)
            {
                AssignKeepPhysBoneParameter(
                    avatarRoot.transform,
                    root.LeftBone,
                    root.LeftBonePath,
                    root.LeftPhysBoneParameter
                );
                AssignKeepPhysBoneParameter(
                    avatarRoot.transform,
                    root.RightBone,
                    root.RightBonePath,
                    root.RightPhysBoneParameter
                );
                return;
            }

            ReplaceBreastPhysics(
                avatarRoot.transform,
                root,
                root.LeftBone,
                root.LeftBonePath,
                true
            );
            ReplaceBreastPhysics(
                avatarRoot.transform,
                root,
                root.RightBone,
                root.RightBonePath,
                false
            );
        }

        static void ReplaceBreastPhysics(
            Transform avatar,
            OpenOppbRoot root,
            Transform bone,
            string path,
            bool left
        )
        {
            if (bone == null && !string.IsNullOrEmpty(path))
            {
                bone = avatar.Find(path);
            }

            var variants = root.transform.Find("Variants");
            if (bone == null || variants == null)
            {
                ErrorReport.ReportError(
                    new OpenOppbBuildMessage(
                        "OpenOPPBの胸ボーンまたはVariantsが見つからないため、置き換えを中止しました",
                        ErrorSeverity.NonFatal
                    )
                );
                return;
            }

            var physBones = avatar.GetComponentsInChildren<VRCPhysBone>(true);
            for (var i = 0; i < physBones.Length; i++)
            {
                var physBone = physBones[i];
                if (physBone == null || physBone.transform.IsChildOf(root.transform))
                {
                    continue;
                }

                if (!OpenOppbInstaller.PhysBoneDrivesBreast(physBone, bone))
                {
                    continue;
                }

                if (OpenOppbInstaller.IsBreastLocalPhysBone(physBone, bone))
                {
                    physBone.enabled = false;
                    continue;
                }

                if (physBone.ignoreTransforms == null)
                {
                    physBone.ignoreTransforms = new List<Transform>();
                }

                if (!physBone.ignoreTransforms.Contains(bone))
                {
                    physBone.ignoreTransforms.Add(bone);
                }

                ErrorReport.ReportError(
                    new OpenOppbBuildMessage(
                        "親側のPhysBoneが胸ボーンへ影響するため、胸ボーンを除外対象へ追加しました",
                        ErrorSeverity.Information
                    )
                );
            }

            var marker = bone.GetComponent<OpenOppbMarker>();
            if (marker != null && marker.Kind == OpenOppbInstaller.MarkerKindParent)
            {
                var owned = bone.GetComponent<VRCParentConstraint>();
                if (owned != null)
                {
                    Object.DestroyImmediate(owned);
                }

                Object.DestroyImmediate(marker);
            }

            var components = bone.GetComponents<Component>();
            for (var i = 0; i < components.Length; i++)
            {
                var component = components[i];
                if (component == null || component is OpenOppbMarker || component is VRCPhysBone)
                {
                    continue;
                }

                var type = component.GetType();
                var isVrcConstraint =
                    type.Namespace != null
                    && type.Namespace.StartsWith("VRC.SDK3.Dynamics.Constraint");
                if (component is IConstraint || isVrcConstraint)
                {
                    Object.DestroyImmediate(component);
                }
            }

            var constraint = bone.gameObject.AddComponent<VRCParentConstraint>();
            AddSource(constraint, FindVariant(variants, "Weak", left), 1f);
            AddSource(constraint, FindVariant(variants, "Strong", left), 0f);
            AddSource(constraint, FindVariant(variants, "WeakGravity", left), 0f);
            AddSource(constraint, FindVariant(variants, "StrongGravity", left), 0f);
            AddSource(constraint, FindVariant(variants, "Off", left), 0f);
            var secondary = FindSecondaryVariant(variants, left);
            if (secondary != null)
            {
                AddSource(constraint, secondary, 0f);
            }
            constraint.IsActive = true;
            constraint.Locked = true;
            constraint.GlobalWeight = 1f;
            marker = bone.gameObject.AddComponent<OpenOppbMarker>();
            marker.Kind = OpenOppbInstaller.MarkerKindParent;
        }

        static Transform FindSecondaryVariant(Transform variants, bool left)
        {
            var secondary = variants.Find("WaterBalloonSecondary");
            if (secondary == null)
            {
                return null;
            }

            var group = secondary.Find("ChestFollow");
            var variant = group != null ? group.Find(left ? "Left" : "Right") : null;
            if (variant != null || left)
            {
                return variant;
            }

            group = secondary.Find("ChestFollowRight");
            return group != null ? group.Find("Right") : null;
        }

        static void AssignKeepPhysBoneParameter(
            Transform avatar,
            Transform bone,
            string path,
            string parameter
        )
        {
            if (string.IsNullOrEmpty(parameter))
            {
                return;
            }

            if (bone == null && !string.IsNullOrEmpty(path))
            {
                bone = avatar.Find(path);
            }

            var physBone = OpenOppbInstaller.FindBreastPhysBone(avatar, bone);
            if (physBone == null)
            {
                ErrorReport.ReportError(
                    new OpenOppbBuildMessage(
                        "併用モードの胸PhysBoneが見つからないため、つぶれは元のScaleを維持します",
                        ErrorSeverity.NonFatal
                    )
                );
                return;
            }

            if (string.IsNullOrEmpty(physBone.parameter))
            {
                physBone.parameter = parameter;
            }
        }

        static Transform FindVariant(Transform variants, string name, bool left)
        {
            var variant = variants.Find(name);
            var side = left ? "Left" : "Right";
            var follow = variant != null ? variant.Find(side + "Follow") : null;
            return follow != null ? follow.Find(side) : null;
        }

        static void AddSource(VRCParentConstraint constraint, Transform target, float weight)
        {
            if (target == null)
            {
                return;
            }

            var source = new VRCConstraintSource();
            source.SourceTransform = target;
            source.Weight = weight;
            constraint.Sources.Add(source);
        }
    }

    sealed class OpenOppbBuildMessage : IError
    {
        readonly string _message;
        readonly ErrorSeverity _severity;

        public OpenOppbBuildMessage(string message, ErrorSeverity severity)
        {
            _message = message;
            _severity = severity;
        }

        public ErrorSeverity Severity
        {
            get { return _severity; }
        }

        public void AddReference(ObjectReference obj) { }

        public VisualElement CreateVisualElement(ErrorReport report)
        {
            return new Label(_message);
        }

        public string ToMessage()
        {
            return _message;
        }
    }
}
