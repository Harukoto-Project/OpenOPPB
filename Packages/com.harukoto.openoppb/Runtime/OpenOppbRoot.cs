using UnityEngine;

namespace Harukoto.OpenOPPB
{
    [DisallowMultipleComponent]
    [AddComponentMenu("")]
    public sealed class OpenOppbRoot : MonoBehaviour
    {
        public string AvatarName;
        public string IdentityHash;
        public string LeftBonePath;
        public string RightBonePath;
        public string GeneratedFolder;
        public float BreastSize;
        public float ColliderRadius;
        public float JiggleStrength;
        public float LeftBoneLength;
        public float RightBoneLength;
        public Vector3 LeftLocalPosition;
        public Vector3 RightLocalPosition;
        public Vector3 LeftEndpoint;
        public Vector3 RightEndpoint;
        public bool UsedPreset;
        public string PresetSource;
    }
}
