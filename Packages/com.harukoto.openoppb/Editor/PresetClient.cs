using System;
using Harukoto.OpenOPPB;
using UnityEngine;
using UnityEngine.Networking;

namespace Harukoto.OpenOPPB.Editor
{
    public sealed class PresetFetchResult
    {
        public bool ReachedApi;
        public bool Found;
        public AvatarPreset Preset;
        public string Message;
    }

    public static class PresetClient
    {
        public const string DefaultBaseUrl = "https://api.hrkt.org/services/oppb";

        public static PresetFetchResult Fetch(string avatarId, string baseUrl)
        {
            var result = new PresetFetchResult();
            result.ReachedApi = false;
            result.Found = false;
            result.Message = string.Empty;
            if (string.IsNullOrEmpty(avatarId))
            {
                result.Message = "avatarIdが空です";
                return result;
            }

            var root = string.IsNullOrEmpty(baseUrl) ? DefaultBaseUrl : baseUrl.TrimEnd('/');
            var url = root + "/presets/" + UnityWebRequest.EscapeURL(avatarId);
            try
            {
                using (var request = UnityWebRequest.Get(url))
                {
                    request.timeout = 8;
                    var operation = request.SendWebRequest();
                    var start = DateTime.UtcNow;
                    while (!operation.isDone)
                    {
                        if ((DateTime.UtcNow - start).TotalSeconds > 9)
                        {
                            request.Abort();
                            result.Message = "APIへの接続がタイムアウトしました";
                            return result;
                        }

                        System.Threading.Thread.Sleep(15);
                    }

                    if (request.result != UnityWebRequest.Result.Success)
                    {
                        if (request.responseCode == 404)
                        {
                            result.ReachedApi = true;
                            result.Message = "一致するプリセットはありません";
                            return result;
                        }

                        result.Message = "APIに接続できませんでした";
                        return result;
                    }

                    result.ReachedApi = true;
                    var json =
                        request.downloadHandler != null
                            ? request.downloadHandler.text
                            : string.Empty;
                    var preset = ParsePreset(json);
                    if (preset == null)
                    {
                        result.Message = "プリセットの解析に失敗しました";
                        return result;
                    }

                    result.Found = true;
                    result.Preset = preset;
                    result.Message = "プリセットを取得しました";
                    return result;
                }
            }
            catch (Exception)
            {
                result.Message = "APIに接続できませんでした";
                return result;
            }
        }

        public static bool SendReport(ReportPayload payload, string baseUrl, out string message)
        {
            message = string.Empty;
            if (payload == null)
            {
                message = "送信内容が空です";
                return false;
            }

            var root = string.IsNullOrEmpty(baseUrl) ? DefaultBaseUrl : baseUrl.TrimEnd('/');
            var url = root + "/reports";
            var json = JsonUtility.ToJson(payload);
            try
            {
                using (var request = new UnityWebRequest(url, UnityWebRequest.kHttpVerbPOST))
                {
                    var body = System.Text.Encoding.UTF8.GetBytes(json);
                    request.uploadHandler = new UploadHandlerRaw(body);
                    request.downloadHandler = new DownloadHandlerBuffer();
                    request.SetRequestHeader("Content-Type", "application/json");
                    request.timeout = 8;
                    var operation = request.SendWebRequest();
                    var start = DateTime.UtcNow;
                    while (!operation.isDone)
                    {
                        if ((DateTime.UtcNow - start).TotalSeconds > 9)
                        {
                            request.Abort();
                            message = "APIへの接続がタイムアウトしました";
                            return false;
                        }

                        System.Threading.Thread.Sleep(15);
                    }

                    if (request.result != UnityWebRequest.Result.Success)
                    {
                        message = "レポート送信に失敗しました";
                        return false;
                    }

                    message = "レポートを送信しました";
                    return true;
                }
            }
            catch (Exception)
            {
                message = "レポート送信に失敗しました";
                return false;
            }
        }

        static AvatarPreset ParsePreset(string json)
        {
            if (string.IsNullOrEmpty(json))
            {
                return null;
            }

            try
            {
                var dto = JsonUtility.FromJson<ApiPresetDto>(json);
                if (dto == null || string.IsNullOrEmpty(dto.avatarId))
                {
                    return null;
                }

                var preset = new AvatarPreset();
                preset.AvatarId = dto.avatarId;
                preset.AvatarName = dto.avatarName ?? string.Empty;
                preset.ReportCount = dto.reportCount;
                preset.Left = ToPose(dto.left);
                preset.Right = ToPose(dto.right);
                preset.HasSettings = dto.settings != null;
                preset.Settings = ToSettings(dto.settings);
                return preset;
            }
            catch (Exception)
            {
                return null;
            }
        }

        static PresetBonePose ToPose(ApiBoneDto dto)
        {
            if (dto == null)
            {
                return null;
            }

            var pose = new PresetBonePose();
            pose.Name = dto.name ?? string.Empty;
            pose.Length = dto.length;
            pose.Radius = dto.radius;
            pose.LocalPosition = new Vec3(
                dto.localPosition.x,
                dto.localPosition.y,
                dto.localPosition.z
            );
            pose.Endpoint = new Vec3(dto.endpoint.x, dto.endpoint.y, dto.endpoint.z);
            return pose;
        }

        static OppbSettings ToSettings(ApiSettingsDto dto)
        {
            if (dto == null)
            {
                return null;
            }

            var settings = new OppbSettings();
            settings.WaterBalloon = null;
            settings.BreastSize = dto.breastSize;
            settings.ColliderRadius = dto.colliderRadius;
            settings.JiggleStrength = dto.jiggleStrength;
            settings.SquishAmount = dto.squishAmount;
            settings.StretchAmount = dto.stretchAmount;
            settings.SideFlowAmount = dto.sideFlowAmount;
            settings.LeftBoneLength = dto.leftBoneLength;
            settings.RightBoneLength = dto.rightBoneLength;
            settings.LeftLocalPosition = new Vec3(
                dto.leftLocalPosition.x,
                dto.leftLocalPosition.y,
                dto.leftLocalPosition.z
            );
            settings.RightLocalPosition = new Vec3(
                dto.rightLocalPosition.x,
                dto.rightLocalPosition.y,
                dto.rightLocalPosition.z
            );
            settings.LeftEndpoint = new Vec3(
                dto.leftEndpoint.x,
                dto.leftEndpoint.y,
                dto.leftEndpoint.z
            );
            settings.RightEndpoint = new Vec3(
                dto.rightEndpoint.x,
                dto.rightEndpoint.y,
                dto.rightEndpoint.z
            );
            settings.Weak = ToForces(dto.weak);
            settings.Strong = ToForces(dto.strong);
            settings.WeakGravity = ToForces(dto.weakGravity);
            settings.StrongGravity = ToForces(dto.strongGravity);
            return settings;
        }

        static PhysBoneForces ToForces(ApiForcesDto dto)
        {
            var forces = new PhysBoneForces();
            if (dto == null)
            {
                return forces;
            }

            forces.Pull = dto.pull;
            forces.Spring = dto.spring;
            forces.Momentum = dto.momentum;
            forces.Stiffness = dto.stiffness;
            forces.Immobile = dto.immobile;
            forces.Gravity = dto.gravity;
            forces.GravityFalloff = dto.gravityFalloff;
            forces.Radius = dto.radius;
            forces.MaxAngle = dto.maxAngle;
            forces.StretchMotion = dto.stretchMotion;
            forces.MaxStretch = dto.maxStretch;
            forces.MaxSquish = dto.maxSquish;
            forces.IntegrationType = dto.integrationType;
            forces.Omega0Hz = dto.omega0Hz;
            forces.Zeta = dto.zeta;
            return forces;
        }

        [Serializable]
        class ApiVecDto
        {
            public float x;
            public float y;
            public float z;
        }

        [Serializable]
        class ApiBoneDto
        {
            public string name;
            public ApiVecDto localPosition;
            public ApiVecDto endpoint;
            public float length;
            public float radius;
        }

        [Serializable]
        class ApiForcesDto
        {
            public float pull;
            public float spring;
            public float momentum;
            public float stiffness;
            public float immobile;
            public float gravity;
            public float gravityFalloff;
            public float radius;
            public float maxAngle;
            public float stretchMotion;
            public float maxStretch;
            public float maxSquish;
            public int integrationType;
            public float omega0Hz;
            public float zeta;
        }

        [Serializable]
        class ApiSettingsDto
        {
            public ApiVecDto leftLocalPosition;
            public ApiVecDto rightLocalPosition;
            public ApiVecDto leftEndpoint;
            public ApiVecDto rightEndpoint;
            public float leftBoneLength;
            public float rightBoneLength;
            public float breastSize;
            public float colliderRadius;
            public float jiggleStrength;
            public float squishAmount;
            public float stretchAmount;
            public float sideFlowAmount;
            public ApiForcesDto weak;
            public ApiForcesDto strong;
            public ApiForcesDto weakGravity;
            public ApiForcesDto strongGravity;
        }

        [Serializable]
        class ApiPresetDto
        {
            public string avatarId;
            public string avatarName;
            public int reportCount;
            public ApiBoneDto left;
            public ApiBoneDto right;
            public ApiSettingsDto settings;
        }
    }
}
