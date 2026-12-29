using UnityEngine;

namespace Harukoto.OpenOPPB
{
    [DisallowMultipleComponent]
    [AddComponentMenu("")]
    public sealed class OpenOppbAuthoring : MonoBehaviour
    {
        public Transform LeftHandle;
        public Transform RightHandle;
        public Transform LeftEndpointHandle;
        public Transform RightEndpointHandle;
        public float ColliderRadius = 0.04f;
        public float JiggleStrength = 0.75f;
        public float BreastSize = 1f;
    }
}
