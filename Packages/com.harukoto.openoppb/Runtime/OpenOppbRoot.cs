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
        public Transform LeftBone;
        public Transform RightBone;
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
        public Vector3 LeftRestScale = Vector3.one;
        public Vector3 RightRestScale = Vector3.one;
        public bool UsedPreset;
        public string PresetSource;
        public string AppliedSettingsJson;
        public bool KeepExistingBreastPhysics;
        public string LeftPhysBoneParameter;
        public string RightPhysBoneParameter;
        public bool UseNatuPyPreset;
        public float NatuPyVolumeMl = 400f;
        public string NatuPyCondition = "none";
        public bool EnableWaterBalloon = true;
    }
}
