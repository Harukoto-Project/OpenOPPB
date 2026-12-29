using Harukoto.OpenOPPB;
using UnityEditor;
using UnityEngine;
using VRC.SDK3.Avatars.Components;

namespace Harukoto.OpenOPPB.Editor
{
    public sealed class OpenOppbWindow : EditorWindow
    {
        VRCAvatarDescriptor _avatar;
        Transform _leftBone;
        Transform _rightBone;
        DetectedBreastBones _detected;
        string _status = "アバターを選んでインストールしてください。プリセットは任意です。";
        string _apiBaseUrl = PresetClient.DefaultBaseUrl;
        bool _tryPreset;
        bool _keepExistingBreastPhysics;
        Vector2 _scroll;

        void OnEnable()
        {
            RestoreInstalledOptions();
        }

        void OnGUI()
        {
            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            EditorGUILayout.LabelField("OpenOPPB", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "プリセットがなくても、ボーン自動検出と汎用設定で揺れ・垂れ・つぶれが入ります。プリセットは見た目を整える任意の追加です。",
                MessageType.Info
            );
            EditorGUI.BeginChangeCheck();
            _avatar = (VRCAvatarDescriptor)
                EditorGUILayout.ObjectField("アバター", _avatar, typeof(VRCAvatarDescriptor), true);
            if (EditorGUI.EndChangeCheck())
            {
                _leftBone = null;
                _rightBone = null;
                RefreshDetection();
                RestoreInstalledOptions();
            }

            if (_avatar != null && GUILayout.Button("胸ボーンを再検出"))
            {
                RefreshDetection();
            }

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("胸ボーン", EditorStyles.boldLabel);
            if (_detected != null && _detected.Chest != null)
            {
                EditorGUILayout.LabelField("Chest", _detected.Chest.name);
            }

            _leftBone = (Transform)
                EditorGUILayout.ObjectField("左", _leftBone, typeof(Transform), true);
            _rightBone = (Transform)
                EditorGUILayout.ObjectField("右", _rightBone, typeof(Transform), true);
            if (OpenOppbInstaller.HasExistingBreastPhysics(_avatar, _leftBone, _rightBone))
            {
                EditorGUILayout.HelpBox(
                    _keepExistingBreastPhysics
                        ? "既存の胸PhysBoneまたは制約を検出しました。置き換えずに併用し、つぶれ機能のみ適用します。"
                        : "既存の胸PhysBoneまたは制約を検出しました。ビルド時にOpenOPPBへ置き換えます。",
                    MessageType.Info
                );
            }

            if (!_keepExistingBreastPhysics)
            {
                var replaceTargets = OpenOppbInstaller.DescribeBreastPhysBonesToReplace(
                    _avatar,
                    _leftBone,
                    _rightBone
                );
                if (!string.IsNullOrEmpty(replaceTargets))
                {
                    EditorGUILayout.HelpBox(
                        "ビルド時に無効化する胸PhysBone: " + replaceTargets,
                        MessageType.Info
                    );
                }
            }

            var keepWarning = OpenOppbInstaller.KeepModeWarning(
                _keepExistingBreastPhysics,
                _avatar != null ? _avatar.transform : null,
                _leftBone,
                _rightBone
            );
            if (!string.IsNullOrEmpty(keepWarning))
            {
                EditorGUILayout.HelpBox(keepWarning, MessageType.Warning);
            }

            _keepExistingBreastPhysics = EditorGUILayout.Toggle(
                "置き換えずに併用する（つぶれ機能のみ適用）",
                _keepExistingBreastPhysics
            );
            if (_detected != null && !_detected.FoundBoth)
            {
                EditorGUILayout.HelpBox(
                    "自動検出できませんでした。左右の胸ボーンを手動で指定してください。",
                    MessageType.Warning
                );
            }

            EditorGUILayout.Space();
            using (
                new EditorGUI.DisabledScope(
                    _avatar == null || _leftBone == null || _rightBone == null
                )
            )
            {
                if (GUILayout.Button("インストール", GUILayout.Height(36f)))
                {
                    RunInstall(false);
                }
            }

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("任意のプリセット", EditorStyles.boldLabel);
            _tryPreset = EditorGUILayout.Toggle("取得できれば適用", _tryPreset);
            _apiBaseUrl = EditorGUILayout.TextField("API", _apiBaseUrl);
            using (
                new EditorGUI.DisabledScope(
                    _avatar == null || _leftBone == null || _rightBone == null
                )
            )
            {
                if (GUILayout.Button("プリセットを取得して適用"))
                {
                    RunInstall(true);
                }
            }

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("プリセット作成補助", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "インストール後、シーン上のハンドルで位置とサイズを調整できます。レポート送信は任意です。",
                MessageType.None
            );
            using (new EditorGUI.DisabledScope(_avatar == null))
            {
                if (GUILayout.Button("レポート送信"))
                {
                    SendReport();
                }
            }

            EditorGUILayout.Space();
            EditorGUILayout.HelpBox(_status, MessageType.None);
            EditorGUILayout.EndScrollView();
        }

        void RefreshDetection()
        {
            _detected = AvatarBoneDetector.Detect(_avatar);
            if (_detected.Left != null)
            {
                _leftBone = _detected.Left;
            }

            if (_detected.Right != null)
            {
                _rightBone = _detected.Right;
            }

            if (_detected.FoundBoth)
            {
                _status = "胸ボーンを検出しました。インストールできます。";
            }
            else
            {
                _status = "胸ボーンを手動で指定してください。";
            }
        }

        void RestoreInstalledOptions()
        {
            var installed =
                _avatar != null ? _avatar.transform.Find(OpenOppbInstaller.RootName) : null;
            var installedRoot = installed != null ? installed.GetComponent<OpenOppbRoot>() : null;
            _keepExistingBreastPhysics =
                installedRoot != null && installedRoot.KeepExistingBreastPhysics;
        }

        void RunInstall(bool tryPreset)
        {
            var boneError = OpenOppbInstaller.ValidateBones(
                _avatar != null ? _avatar.transform : null,
                _leftBone,
                _rightBone
            );
            if (boneError != null)
            {
                _status = boneError;
                EditorUtility.DisplayDialog("OpenOPPB", boneError, "OK");
                return;
            }

            var request = new InstallRequest();
            request.Avatar = _avatar;
            request.LeftBone = _leftBone;
            request.RightBone = _rightBone;
            request.ApplyPresetIfAvailable = tryPreset || _tryPreset;
            request.KeepExistingBreastPhysics = _keepExistingBreastPhysics;
            request.ApiBaseUrl = _apiBaseUrl;
            var result = OpenOppbInstaller.Install(request);
            _status = result.Message;
            if (!result.Success)
            {
                EditorUtility.DisplayDialog("OpenOPPB", result.Message, "OK");
            }
        }

        void SendReport()
        {
            var boneError = OpenOppbInstaller.ValidateBones(
                _avatar != null ? _avatar.transform : null,
                _leftBone,
                _rightBone
            );
            if (boneError != null)
            {
                _status = boneError;
                return;
            }

            var identity = AvatarIdentity.Capture(_avatar, _leftBone, _rightBone);
            var root = _avatar.transform.Find(OpenOppbInstaller.RootName);
            var openRoot = root != null ? root.GetComponent<OpenOppbRoot>() : null;
            var settings = OpenOppbInstaller.ReadAuthoring(openRoot, _leftBone, _rightBone);
            var payload = new ReportPayload();
            payload.AvatarId = identity.IdentityHash;
            payload.AvatarName = identity.AvatarName;
            payload.IdentityHash = identity.IdentityHash;
            payload.PrefabGuid = identity.PrefabGuid;
            payload.FbxGuid = identity.FbxGuid;
            payload.Settings = settings;
            payload.Bones = new[]
            {
                MakeBone(_leftBone, "left", _avatar.transform),
                MakeBone(_rightBone, "right", _avatar.transform),
            };
            string message;
            var ok = PresetClient.SendReport(payload, _apiBaseUrl, out message);
            _status = ok ? message : message + "。インストール自体は汎用設定のまま使えます。";
        }

        static ReportBone MakeBone(Transform bone, string side, Transform avatar)
        {
            var report = new ReportBone();
            report.Name = bone.name;
            report.Path = AvatarBoneDetector.PathFromRoot(avatar, bone);
            report.Side = side;
            var parent = bone.parent != null ? bone.parent : avatar;
            var local = bone.position - parent.position;
            report.LocalPosition = new Vec3(local.x, local.y, local.z);
            report.Length = AvatarBoneDetector.EstimateBoneLength(bone);
            return report;
        }
    }
}
