using System;

namespace Harukoto.OpenOPPB
{
    [Serializable]
    public sealed class PhysBoneForces
    {
        public float Pull;
        public float Spring;
        public float Momentum;
        public float Stiffness;
        public float Immobile;
        public float Gravity;
        public float GravityFalloff;
        public float Radius;
        public float MaxAngle;
        public float StretchMotion;
        public float MaxStretch;
        public float MaxSquish;
        public int IntegrationType;
        public float Omega0Hz;
        public float Zeta;
    }
}
