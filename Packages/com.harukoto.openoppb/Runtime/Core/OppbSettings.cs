using System;

namespace Harukoto.OpenOPPB
{
    [Serializable]
    public sealed class OppbSettings
    {
        public Vec3 LeftLocalPosition;
        public Vec3 RightLocalPosition;
        public Vec3 LeftEndpoint;
        public Vec3 RightEndpoint;
        public float LeftBoneLength;
        public float RightBoneLength;
        public float BreastSize;
        public float ColliderRadius;
        public float JiggleStrength;
        public PhysBoneForces Weak;
        public PhysBoneForces Strong;
        public PhysBoneForces WeakGravity;
        public PhysBoneForces StrongGravity;
        public float SquishAmount;
        public float StretchAmount;
        public float SideFlowAmount;
        public WaterBalloonSettings WaterBalloon;

        public OppbSettings()
        {
            Weak = new PhysBoneForces();
            Strong = new PhysBoneForces();
            WeakGravity = new PhysBoneForces();
            StrongGravity = new PhysBoneForces();
            WaterBalloon = new WaterBalloonSettings();
        }
    }
}
