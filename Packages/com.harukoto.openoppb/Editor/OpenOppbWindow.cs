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
        bool _useNatuPyPreset;
        float _natuPyVolumeMl = 400f;
        string _natuPyCondition = "none";
        bool _enableWaterBalloon = true;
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
            EditorGUILayout.LabelField(
                "標準プリセット（NatuPy・オフライン）",
                EditorStyles.boldLabel
            );
            _useNatuPyPreset = EditorGUILayout.Toggle(
                "NatuPy標準プリセットを使う（オフライン）",
                _useNatuPyPreset
            );
            if (_useNatuPyPreset)
            {
                var volumes = new[]
                {
                    100f,
                    200f,
                    300f,
                    400f,
                    534.21f,
                    635.07f,
                    743.54f,
                    859.93f,
                    984.55f,
                };
                var labels = new[]
                {
                    "100mL",
                    "200mL",
                    "300mL",
                    "400mL",
                    "534.21mL",
                    "635.07mL",
                    "743.54mL",
                    "859.93mL",
                    "984.55mL",
                };
                var selected = 3;
                for (var i = 0; i < volumes.Length; i++)
                    if (Mathf.Abs(_natuPyVolumeMl - volumes[i]) < 0.01f)
                        selected = i;
                selected = EditorGUILayout.Popup("サイズ", selected, labels);
                _natuPyVolumeMl = volumes[selected];
                var conditions = new[] { "none", "bra", "sports", "bikini" };
                var conditionLabels = new[] { "なし", "ブラ", "スポーツブラ", "ビキニ" };
                var conditionIndex = System.Array.IndexOf(conditions, _natuPyCondition);
                if (conditionIndex < 0)
                    conditionIndex = 0;
                _natuPyCondition = conditions[
                    EditorGUILayout.Popup("条件", conditionIndex, conditionLabels)
                ];
                if (_natuPyCondition == "sports")
                {
                    var presetAsset = Resources.Load<TextAsset>("OpenOppbNatuPyPresets");
                    var preset =
                        presetAsset == null
                            ? null
                            : NatuPyPresetCatalog
                                .FromJson(presetAsset.text)
                                .Find(_natuPyVolumeMl, _natuPyCondition);
                    EditorGUILayout.HelpBox(
                        preset != null
                            ? preset.ReliabilityNote
                            : "スポーツブラ条件の信頼性は低めです。",
                        MessageType.Warning
                    );
                }
            }

            _enableWaterBalloon = EditorGUILayout.Toggle(
                "水風船モーション（二次揺れ＋体積保存つぶれ・伸び）",
                _enableWaterBalloon
            );
            if (_keepExistingBreastPhysics && _enableWaterBalloon)
                EditorGUILayout.HelpBox(
                    "併用モードでは体積保存つぶれ・伸びのみ適用されます。",
                    MessageType.Info
                );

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
            _useNatuPyPreset = installedRoot != null && installedRoot.UseNatuPyPreset;
            _natuPyVolumeMl = installedRoot != null ? installedRoot.NatuPyVolumeMl : 400f;
            _natuPyCondition = installedRoot != null ? installedRoot.NatuPyCondition : "none";
            _enableWaterBalloon = installedRoot == null || installedRoot.EnableWaterBalloon;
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
            request.UseNatuPyPreset = _useNatuPyPreset;
            request.NatuPyVolumeMl = _natuPyVolumeMl;
            request.NatuPyCondition = _natuPyCondition;
            request.EnableWaterBalloon = _enableWaterBalloon;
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
