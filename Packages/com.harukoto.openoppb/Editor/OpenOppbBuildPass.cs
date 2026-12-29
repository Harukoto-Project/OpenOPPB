using nadena.dev.ndmf;
using UnityEngine;
using UnityEngine.Animations;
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
                .Run("OpenOPPB", ctx => OpenOppbBuildPass.Apply(ctx.AvatarRootObject));
        }
    }

    public static class OpenOppbBuildPass
    {
        public static void Apply(GameObject avatarRoot)
        {
            if (avatarRoot == null)
            {
                return;
            }

            var root = avatarRoot.GetComponentInChildren<OpenOppbRoot>(true);
            if (root == null || root.KeepExistingBreastPhysics)
            {
                return;
            }

            ReplaceBreastPhysics(avatarRoot.transform, root, root.LeftBonePath, true);
            ReplaceBreastPhysics(avatarRoot.transform, root, root.RightBonePath, false);
        }

        static void ReplaceBreastPhysics(
            Transform avatar,
            OpenOppbRoot root,
            string path,
            bool left
        )
        {
            if (string.IsNullOrEmpty(path))
            {
                return;
            }

            var bone = avatar.Find(path);
            var variants = root.transform.Find("Variants");
            if (bone == null || variants == null)
            {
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

                if (physBone.transform == bone || physBone.rootTransform == bone)
                {
                    physBone.enabled = false;
                }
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
            constraint.IsActive = true;
            constraint.Locked = true;
            constraint.GlobalWeight = 1f;
            marker = bone.gameObject.AddComponent<OpenOppbMarker>();
            marker.Kind = OpenOppbInstaller.MarkerKindParent;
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
            constraint.AddSource(source);
        }
    }
}
