using System;

namespace Harukoto.OpenOPPB
{
    [Serializable]
    public sealed class PresetBonePose
    {
        public string Name;
        public Vec3 LocalPosition;
        public Vec3 Endpoint;
        public float Length;
        public float Radius;
    }

    [Serializable]
    public sealed class AvatarPreset
    {
        public string AvatarId;
        public string AvatarName;
        public int ReportCount;
        public PresetBonePose Left;
        public PresetBonePose Right;
        public OppbSettings Settings;
        public bool HasSettings;
    }

    [Serializable]
    public sealed class PresetListResponse
    {
        public AvatarPreset[] Presets;
    }

    [Serializable]
    public sealed class ReportBone
    {
        public string Name;
        public string Path;
        public string Side;
        public Vec3 LocalPosition;
        public float Length;
    }

    [Serializable]
    public sealed class ReportPayload
    {
        public string AvatarId;
        public string AvatarName;
        public string IdentityHash;
        public string PrefabGuid;
        public string FbxGuid;
        public ReportBone[] Bones;
        public OppbSettings Settings;
    }
}
