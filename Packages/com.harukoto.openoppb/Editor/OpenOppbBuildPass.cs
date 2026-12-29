using nadena.dev.ndmf;
using UnityEngine;
using VRC.SDK3.Dynamics.Constraint.Components;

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
            if (root == null)
            {
                return;
            }

            EnsureConstraint(avatarRoot.transform, root.LeftBonePath);
            EnsureConstraint(avatarRoot.transform, root.RightBonePath);
        }

        static void EnsureConstraint(Transform avatar, string path)
        {
            if (string.IsNullOrEmpty(path))
            {
                return;
            }

            var bone = avatar.Find(path);
            if (bone == null)
            {
                return;
            }

            var marker = bone.GetComponent<OpenOppbMarker>();
            var constraint = bone.GetComponent<VRCParentConstraint>();
            if (marker != null && constraint != null)
            {
                constraint.IsActive = true;
            }
        }
    }
}
