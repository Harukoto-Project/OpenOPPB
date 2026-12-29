using Harukoto.OpenOPPB;
using UnityEngine;
using VRC.Dynamics;
using VRC.SDK3.Dynamics.PhysBone.Components;

namespace Harukoto.OpenOPPB.Editor
{
    public static class PhysBoneFactory
    {
        public static VRCPhysBone Attach(
            GameObject host,
            Transform root,
            PhysBoneForces forces,
            string parameter,
            Vector3 endpoint
        )
        {
            var bone = host.GetComponent<VRCPhysBone>();
            if (bone == null)
            {
                bone = host.AddComponent<VRCPhysBone>();
            }

            bone.rootTransform = root;
            bone.endpointPosition = endpoint;
            bone.pull = forces.Pull;
            bone.spring = forces.IntegrationType == 1 ? forces.Momentum : forces.Spring;
            bone.stiffness = forces.Stiffness;
            bone.immobile = forces.Immobile;
            bone.gravity = forces.Gravity;
            bone.gravityFalloff = forces.GravityFalloff;
            bone.radius = forces.Radius;
            bone.integrationType =
                forces.IntegrationType == 1
                    ? VRCPhysBoneBase.IntegrationType.Advanced
                    : VRCPhysBoneBase.IntegrationType.Simplified;
            bone.limitType = VRCPhysBoneBase.LimitType.Angle;
            bone.maxAngleX = forces.MaxAngle;
            bone.stretchMotion = forces.StretchMotion;
            bone.maxStretch = forces.MaxStretch;
            bone.maxSquish = forces.MaxSquish;
            bone.allowGrabbing = VRCPhysBoneBase.AdvancedBool.True;
            bone.allowPosing = VRCPhysBoneBase.AdvancedBool.False;
            bone.allowCollision = VRCPhysBoneBase.AdvancedBool.True;
            bone.parameter = parameter;
            bone.isAnimated = true;
            bone.resetWhenDisabled = true;
            return bone;
        }
    }
}
