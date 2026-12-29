namespace Harukoto.OpenOPPB
{
    public static class GravityPoseMapping
    {
        public static float FlattenFromAngle(float angle)
        {
            return Mathx.Clamp01(angle) * 0.55f;
        }

        public static float SideFlowFromAngle(float angle, float sideFlowAmount)
        {
            return Mathx.Clamp01(angle) * sideFlowAmount;
        }

        public static float DroopFromAngle(float angle)
        {
            return Mathx.Clamp01(angle) * 0.40f;
        }
    }
}
