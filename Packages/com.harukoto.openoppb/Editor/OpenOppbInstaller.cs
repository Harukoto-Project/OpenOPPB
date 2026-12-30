using System;
using Harukoto.OpenOPPB;
using nadena.dev.modular_avatar.core;
using UnityEditor;
using UnityEngine;
using VRC.Dynamics;
using VRC.SDK3.Avatars.Components;
using VRC.SDK3.Dynamics.Constraint.Components;
using VRC.SDK3.Dynamics.PhysBone.Components;

namespace Harukoto.OpenOPPB.Editor
{
    public sealed class InstallRequest
    {
        public VRCAvatarDescriptor Avatar;
        public Transform LeftBone;
        public Transform RightBone;
        public bool ApplyPresetIfAvailable;
        public bool KeepExistingBreastPhysics;
        public bool UseNatuPyPreset;
        public float NatuPyVolumeMl = 400f;
        public string NatuPyCondition = "none";
        public string ApiBaseUrl;
        public OppbSettings OverrideSettings;
    }

    public sealed class InstallResult
    {
        public bool Success;
        public string Message;
        public OpenOppbRoot Root;
        public bool UsedPreset;
        public string PresetSource;
    }

    public static class OpenOppbInstaller
    {
        public const string RootName = "OpenOPPB";
        public const string MarkerKindParent = "parent";

        public static InstallResult Install(InstallRequest request)
        {
            var result = new InstallResult();
            result.Success = false;
            result.UsedPreset = false;
            result.PresetSource = "generic";
            if (request == null || request.Avatar == null)
            {
                result.Message = "アバターを指定してください";
                return result;
            }

            var boneError = ValidateBones(
                request.Avatar.transform,
                request.LeftBone,
                request.RightBone
            );
            if (boneError != null)
            {
                result.Message = boneError;
                return result;
            }

            var avatar = request.Avatar;
            var existingRoot = avatar.transform.Find(RootName);
            var existing = existingRoot != null ? existingRoot.GetComponent<OpenOppbRoot>() : null;
            var existingFolder = existing != null ? existing.GeneratedFolder : string.Empty;
            var leftRest = request.LeftBone.localScale;
            var rightRest = request.RightBone.localScale;
            if (existing != null)
            {
                leftRest = existing.LeftRestScale;
                rightRest = existing.RightRestScale;
            }

            var leftLength = AvatarBoneDetector.EstimateBoneLength(request.LeftBone);
            var rightLength = AvatarBoneDetector.EstimateBoneLength(request.RightBone);
            var chest =
                request.LeftBone.parent != null ? request.LeftBone.parent : avatar.transform;
            var metrics = BreastMetrics.FromMeasurements(
                ToCore(request.LeftBone.position),
                ToCore(request.RightBone.position),
                ToCore(chest.position),
                leftLength,
                rightLength
            );
            var settings = GenericDefaults.Compute(metrics);
            if (request.UseNatuPyPreset)
            {
                try
                {
                    var catalog = LoadNatuPyPresets();
                    var preset = catalog.Find(request.NatuPyVolumeMl, request.NatuPyCondition);
                    if (preset != null)
                    {
                        settings = NatuPyPresetCatalog.ApplyTo(settings, preset);
                        result.PresetSource = "natupy";
                    }
                    else
                    {
                        Debug.LogWarning(
                            "NatuPyプリセットが見つからないため、汎用設定を使用します。"
                        );
                    }
                }
                catch (Exception)
                {
                    Debug.LogWarning("NatuPyプリセットを読み込めないため、汎用設定を使用します。");
                }
            }
            var identity = AvatarIdentity.Capture(avatar, request.LeftBone, request.RightBone);
            if (request.ApplyPresetIfAvailable)
            {
                var fetched = PresetClient.Fetch(identity.IdentityHash, request.ApiBaseUrl);
                if (fetched.Found && fetched.Preset != null)
                {
                    settings = PresetApply.Merge(settings, fetched.Preset);
                    result.UsedPreset = true;
                    result.PresetSource = "api";
                }
                else
                {
                    if (!request.UseNatuPyPreset)
                    {
                        var bundled = BundledPresets.PickBySize(metrics.BreastSize);
                        settings = PresetApply.Merge(settings, bundled);
                        result.PresetSource = fetched.ReachedApi ? "bundled" : "generic";
                        if (!fetched.ReachedApi)
                        {
                            settings = GenericDefaults.Compute(metrics);
                            result.PresetSource = "generic";
                        }
                    }
                }
            }

            if (request.OverrideSettings != null)
            {
                settings = PresetApply.Clone(request.OverrideSettings);
            }
            if (settings.WaterBalloon == null || settings.WaterBalloon.SecondaryForces == null)
            {
                settings.WaterBalloon = WaterBalloonSettings.CreateDefault(
                    settings.Weak,
                    settings.BreastSize
                );
            }

            Undo.IncrementCurrentGroup();
            var undo = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Install OpenOPPB");
            RemoveOwnedConstraints(avatar.transform);
            RemoveExisting(avatar.transform);
            var folder = GeneratedAssetWriter.EnsureFolder(
                avatar.gameObject.name,
                existingFolder,
                avatar.transform
            );
            var rootObject = new GameObject(RootName);
            Undo.RegisterCreatedObjectUndo(rootObject, "Install OpenOPPB");
            rootObject.transform.SetParent(avatar.transform, false);
            var root = rootObject.AddComponent<OpenOppbRoot>();
            if (!request.KeepExistingBreastPhysics)
            {
                BuildVariants(rootObject.transform, avatar.transform, request, settings);
            }

            BuildAuthoring(rootObject.transform, request, settings);
            var leftPath = AvatarBoneDetector.PathFromRoot(avatar.transform, request.LeftBone);
            var rightPath = AvatarBoneDetector.PathFromRoot(avatar.transform, request.RightBone);
            var leftPrefix = "OP_PB_L";
            var rightPrefix = "OP_PB_R";
            if (request.KeepExistingBreastPhysics)
            {
                leftPrefix = ResolveKeepPhysBoneParameter(
                    avatar.transform,
                    request.LeftBone,
                    "OP_PB_L"
                );
                rightPrefix = ResolveKeepPhysBoneParameter(
                    avatar.transform,
                    request.RightBone,
                    "OP_PB_R"
                );
                var leftPhysBone = FindBreastPhysBone(avatar.transform, request.LeftBone);
                var rightPhysBone = FindBreastPhysBone(avatar.transform, request.RightBone);
                if (leftPhysBone != null && leftPhysBone == rightPhysBone)
                {
                    rightPrefix = leftPrefix;
                }
            }
            var animator = AnimatorFactory.Build(
                folder,
                settings,
                leftPath,
                rightPath,
                leftRest,
                rightRest,
                request.KeepExistingBreastPhysics,
                leftPrefix,
                rightPrefix
            );
            var menu = MenuFactory.Build(folder, request.KeepExistingBreastPhysics);
            AttachModularAvatar(
                rootObject,
                animator.Controller,
                menu,
                request.KeepExistingBreastPhysics
            );
            FillRoot(
                root,
                avatar,
                identity,
                request,
                settings,
                folder,
                result,
                leftRest,
                rightRest,
                leftPrefix,
                rightPrefix
            );
            EditorUtility.SetDirty(avatar.gameObject);
            AssetDatabase.SaveAssets();
            Undo.CollapseUndoOperations(undo);
            result.Success = true;
            result.Root = root;
            result.Message = result.UsedPreset
                ? "プリセットを適用してインストールしました"
                : "汎用設定でインストールしました";
            var keepWarning = KeepModeWarning(
                request.KeepExistingBreastPhysics,
                avatar.transform,
                request.LeftBone,
                request.RightBone
            );
            if (!string.IsNullOrEmpty(keepWarning))
            {
                result.Message = result.Message + "。" + keepWarning;
            }

            return result;
        }

        static NatuPyPresetCatalog LoadNatuPyPresets()
        {
            var asset = Resources.Load<TextAsset>("OpenOppbNatuPyPresets");
            if (asset == null)
            {
                throw new InvalidOperationException("同梱プリセットがありません。");
            }

            return NatuPyPresetCatalog.FromJson(asset.text);
        }

        public static string ValidateBones(Transform avatar, Transform left, Transform right)
        {
            if (avatar == null)
            {
                return "アバターを指定してください";
            }

            if (left == null || right == null)
            {
                return "左右の胸ボーンを指定してください";
            }

            if (left == right)
            {
                return "左右は別のボーンにしてください";
            }

            if (left == avatar || right == avatar)
            {
                return "胸ボーンはアバタールート以外を指定してください";
            }

            if (!left.IsChildOf(avatar) || !right.IsChildOf(avatar))
            {
                return "胸ボーンは対象アバターの子にしてください";
            }

            return null;
        }

        public static bool HasExistingBreastPhysics(
            VRCAvatarDescriptor avatar,
            Transform left,
            Transform right
        )
        {
            if (avatar == null || left == null || right == null)
            {
                return false;
            }

            var physBones = avatar.GetComponentsInChildren<VRCPhysBone>(true);
            for (var i = 0; i < physBones.Length; i++)
            {
                if (
                    PhysBoneDrivesBreast(physBones[i], left)
                    || PhysBoneDrivesBreast(physBones[i], right)
                )
                {
                    return true;
                }
            }

            return HasConstraint(left) || HasConstraint(right);
        }

        public static Transform EffectivePhysBoneRoot(VRCPhysBone physBone)
        {
            if (physBone == null)
            {
                return null;
            }

            return physBone.rootTransform != null ? physBone.rootTransform : physBone.transform;
        }

        public static bool PhysBoneAffectsBone(VRCPhysBone physBone, Transform bone)
        {
            var root = EffectivePhysBoneRoot(physBone);
            if (root == null || bone == null)
            {
                return false;
            }

            if (IsIgnoredByPhysBone(physBone, bone))
            {
                return false;
            }

            return root == bone || root.IsChildOf(bone) || bone.IsChildOf(root);
        }

        public static bool PhysBoneDrivesBreast(VRCPhysBone physBone, Transform bone)
        {
            return IsBreastLocalPhysBone(physBone, bone) || IsParentBreastPhysBone(physBone, bone);
        }

        public static bool IsBreastLocalPhysBone(VRCPhysBone physBone, Transform bone)
        {
            var root = EffectivePhysBoneRoot(physBone);
            return IsOnBreastBoneChain(root, bone);
        }

        public static bool IsParentBreastPhysBone(VRCPhysBone physBone, Transform bone)
        {
            var root = EffectivePhysBoneRoot(physBone);
            if (root == null || bone == null || root == bone || !bone.IsChildOf(root))
            {
                return false;
            }

            return !IsIgnoredByPhysBone(physBone, bone);
        }

        public static bool IsOnBreastBoneChain(Transform candidate, Transform breast)
        {
            if (candidate == null || breast == null)
            {
                return false;
            }

            if (candidate == breast)
            {
                return true;
            }

            if (!candidate.IsChildOf(breast))
            {
                return false;
            }

            var current = candidate;
            while (current != null && current != breast)
            {
                if (current.GetComponent<Renderer>() != null)
                {
                    return false;
                }

                current = current.parent;
            }

            return current == breast;
        }

        static bool IsIgnoredByPhysBone(VRCPhysBone physBone, Transform bone)
        {
            if (physBone.ignoreTransforms == null)
            {
                return false;
            }

            for (var i = 0; i < physBone.ignoreTransforms.Count; i++)
            {
                var ignored = physBone.ignoreTransforms[i];
                if (ignored != null && (bone == ignored || bone.IsChildOf(ignored)))
                {
                    return true;
                }
            }

            return false;
        }

        public static VRCPhysBone FindBreastPhysBone(Transform avatar, Transform bone)
        {
            if (avatar == null || bone == null)
            {
                return null;
            }

            var owned = avatar.Find(RootName);
            var physBones = avatar.GetComponentsInChildren<VRCPhysBone>(true);
            VRCPhysBone parentMatch = null;
            for (var i = 0; i < physBones.Length; i++)
            {
                var physBone = physBones[i];
                if (
                    physBone == null
                    || (owned != null && physBone.transform.IsChildOf(owned))
                    || !PhysBoneDrivesBreast(physBone, bone)
                )
                {
                    continue;
                }

                if (IsBreastLocalPhysBone(physBone, bone))
                {
                    return physBone;
                }

                if (parentMatch == null)
                {
                    parentMatch = physBone;
                }
            }

            return parentMatch;
        }

        public static string ResolveKeepPhysBoneParameter(
            Transform avatar,
            Transform bone,
            string fallback
        )
        {
            var physBone = FindBreastPhysBone(avatar, bone);
            if (physBone == null)
            {
                return string.Empty;
            }

            if (!string.IsNullOrEmpty(physBone.parameter))
            {
                return physBone.parameter;
            }

            return AllocatePhysBoneParameter(avatar, fallback);
        }

        public static string KeepModeWarning(
            bool keepExisting,
            Transform avatar,
            Transform left,
            Transform right
        )
        {
            if (!keepExisting || avatar == null)
            {
                return string.Empty;
            }

            var leftPhysBone = FindBreastPhysBone(avatar, left);
            var rightPhysBone = FindBreastPhysBone(avatar, right);
            if (leftPhysBone == null || rightPhysBone == null)
            {
                return "PhysBoneが無い側は、つぶれ操作でも元のScaleを維持します";
            }

            if (
                string.IsNullOrEmpty(leftPhysBone.parameter)
                || string.IsNullOrEmpty(rightPhysBone.parameter)
            )
            {
                return "パラメータ未設定のPhysBoneには、ビルド時にOpenOPPB用パラメータを割り当てます";
            }

            return string.Empty;
        }

        public static string DescribeBreastPhysBonesToReplace(
            VRCAvatarDescriptor avatar,
            Transform left,
            Transform right
        )
        {
            if (avatar == null || left == null || right == null)
            {
                return string.Empty;
            }

            var names = string.Empty;
            var owned = avatar.transform.Find(RootName);
            var physBones = avatar.GetComponentsInChildren<VRCPhysBone>(true);
            for (var i = 0; i < physBones.Length; i++)
            {
                var physBone = physBones[i];
                if (
                    physBone == null
                    || (owned != null && physBone.transform.IsChildOf(owned))
                    || (
                        !IsBreastLocalPhysBone(physBone, left)
                        && !IsBreastLocalPhysBone(physBone, right)
                    )
                )
                {
                    continue;
                }

                if (names.Length > 0)
                {
                    names += "、";
                }

                names += physBone.gameObject.name;
            }

            return names;
        }

        static string AllocatePhysBoneParameter(Transform avatar, string fallback)
        {
            if (!PhysBoneParameterUsed(avatar, fallback))
            {
                return fallback;
            }

            for (var i = 2; i < 100; i++)
            {
                var candidate = fallback + i;
                if (!PhysBoneParameterUsed(avatar, candidate))
                {
                    return candidate;
                }
            }

            return fallback + "X";
        }

        static bool PhysBoneParameterUsed(Transform avatar, string parameter)
        {
            if (avatar == null || string.IsNullOrEmpty(parameter))
            {
                return false;
            }

            var physBones = avatar.GetComponentsInChildren<VRCPhysBone>(true);
            for (var i = 0; i < physBones.Length; i++)
            {
                if (physBones[i] != null && physBones[i].parameter == parameter)
                {
                    return true;
                }
            }

            return false;
        }

        static bool HasConstraint(Transform bone)
        {
            var components = bone.GetComponents<Component>();
            for (var i = 0; i < components.Length; i++)
            {
                var component = components[i];
                if (component == null || component is OpenOppbMarker)
                {
                    continue;
                }

                var type = component.GetType();
                if (
                    component is UnityEngine.Animations.IConstraint
                    || (
                        type.Namespace != null
                        && type.Namespace.StartsWith("VRC.SDK3.Dynamics.Constraint")
                    )
                )
                {
                    return true;
                }
            }

            return false;
        }

        public static OppbSettings ReadAuthoring(
            OpenOppbRoot root,
            Transform leftBone,
            Transform rightBone
        )
        {
            var metrics = BreastMetrics.FromMeasurements(
                ToCore(leftBone.position),
                ToCore(rightBone.position),
                ToCore(leftBone.parent != null ? leftBone.parent.position : leftBone.position),
                AvatarBoneDetector.EstimateBoneLength(leftBone),
                AvatarBoneDetector.EstimateBoneLength(rightBone)
            );
            var settings = LoadSavedSettings(root) ?? GenericDefaults.Compute(metrics);
            if (root == null)
            {
                return settings;
            }

            var authoring = root.GetComponentInChildren<OpenOppbAuthoring>(true);
            if (authoring == null)
            {
                return settings;
            }

            var leftChest = leftBone.parent != null ? leftBone.parent : leftBone;
            var rightChest = rightBone.parent != null ? rightBone.parent : rightBone;
            if (authoring.LeftHandle != null)
            {
                settings.LeftLocalPosition = ToCore(
                    authoring.LeftHandle.position - leftChest.position
                );
            }

            if (authoring.RightHandle != null)
            {
                settings.RightLocalPosition = ToCore(
                    authoring.RightHandle.position - rightChest.position
                );
            }

            if (authoring.LeftEndpointHandle != null)
            {
                settings.LeftEndpoint = ToCore(
                    leftBone.InverseTransformPoint(authoring.LeftEndpointHandle.position)
                );
            }

            if (authoring.RightEndpointHandle != null)
            {
                settings.RightEndpoint = ToCore(
                    rightBone.InverseTransformPoint(authoring.RightEndpointHandle.position)
                );
            }

            settings.ColliderRadius = authoring.ColliderRadius;
            settings.JiggleStrength = authoring.JiggleStrength;
            settings.BreastSize = authoring.BreastSize;
            settings.Weak.Radius = authoring.ColliderRadius;
            settings.Strong.Radius = authoring.ColliderRadius;
            settings.WeakGravity.Radius = authoring.ColliderRadius;
            settings.StrongGravity.Radius = authoring.ColliderRadius;
            return settings;
        }

        static OppbSettings LoadSavedSettings(OpenOppbRoot root)
        {
            if (root == null || string.IsNullOrEmpty(root.AppliedSettingsJson))
            {
                return null;
            }

            var loaded = JsonUtility.FromJson<OppbSettings>(root.AppliedSettingsJson);
            if (loaded == null || loaded.Weak == null)
            {
                return null;
            }

            return PresetApply.Clone(loaded);
        }

        static void FillRoot(
            OpenOppbRoot root,
            VRCAvatarDescriptor avatar,
            AvatarIdentityInfo identity,
            InstallRequest request,
            OppbSettings settings,
            string folder,
            InstallResult result,
            Vector3 leftRest,
            Vector3 rightRest,
            string leftPrefix,
            string rightPrefix
        )
        {
            root.AvatarName = avatar.gameObject.name;
            root.IdentityHash = identity.IdentityHash;
            root.LeftBonePath = AvatarBoneDetector.PathFromRoot(avatar.transform, request.LeftBone);
            root.RightBonePath = AvatarBoneDetector.PathFromRoot(
                avatar.transform,
                request.RightBone
            );
            root.LeftBone = request.LeftBone;
            root.RightBone = request.RightBone;
            root.GeneratedFolder = folder;
            root.BreastSize = settings.BreastSize;
            root.ColliderRadius = settings.ColliderRadius;
            root.JiggleStrength = settings.JiggleStrength;
            root.LeftBoneLength = settings.LeftBoneLength;
            root.RightBoneLength = settings.RightBoneLength;
            root.LeftLocalPosition = ToUnity(settings.LeftLocalPosition);
            root.RightLocalPosition = ToUnity(settings.RightLocalPosition);
            root.LeftEndpoint = ToUnity(settings.LeftEndpoint);
            root.RightEndpoint = ToUnity(settings.RightEndpoint);
            root.LeftRestScale = leftRest;
            root.RightRestScale = rightRest;
            root.UsedPreset = result.UsedPreset;
            root.PresetSource = result.PresetSource;
            root.AppliedSettingsJson = JsonUtility.ToJson(settings);
            root.KeepExistingBreastPhysics = request.KeepExistingBreastPhysics;
            root.LeftPhysBoneParameter = leftPrefix;
            root.RightPhysBoneParameter = rightPrefix;
            root.UseNatuPyPreset = request.UseNatuPyPreset;
            root.NatuPyVolumeMl = request.NatuPyVolumeMl;
            root.NatuPyCondition = request.NatuPyCondition;
        }

        static void RemoveExisting(Transform avatar)
        {
            var existing = avatar.Find(RootName);
            if (existing != null)
            {
                Undo.DestroyObjectImmediate(existing.gameObject);
            }
        }

        static void RemoveOwnedConstraints(Transform avatar)
        {
            var markers = avatar.GetComponentsInChildren<OpenOppbMarker>(true);
            for (var i = 0; i < markers.Length; i++)
            {
                var marker = markers[i];
                if (marker == null)
                {
                    continue;
                }

                if (marker.Kind == MarkerKindParent)
                {
                    var constraint = marker.GetComponent<VRCParentConstraint>();
                    if (constraint != null)
                    {
                        Undo.DestroyObjectImmediate(constraint);
                    }
                }

                Undo.DestroyObjectImmediate(marker);
            }
        }

        static VariantBones BuildVariants(
            Transform root,
            Transform avatar,
            InstallRequest request,
            OppbSettings settings
        )
        {
            var variantsRoot = new GameObject("Variants");
            Undo.RegisterCreatedObjectUndo(variantsRoot, "Install OpenOPPB");
            variantsRoot.transform.SetParent(root, false);
            var bones = new VariantBones();
            bones.OffLeft = CreateRestBone(
                variantsRoot.transform,
                "Off",
                "Left",
                request.LeftBone,
                false
            );
            bones.OffRight = CreateRestBone(
                variantsRoot.transform,
                "Off",
                "Right",
                request.RightBone,
                false
            );
            bones.WeakLeft = CreatePhysBone(
                variantsRoot.transform,
                "Weak",
                "Left",
                request.LeftBone,
                settings.Weak,
                "OP_PB_L",
                ToUnity(settings.LeftEndpoint),
                true
            );
            bones.WeakRight = CreatePhysBone(
                variantsRoot.transform,
                "Weak",
                "Right",
                request.RightBone,
                settings.Weak,
                "OP_PB_R",
                ToUnity(settings.RightEndpoint),
                false
            );
            bones.StrongLeft = CreatePhysBone(
                variantsRoot.transform,
                "Strong",
                "Left",
                request.LeftBone,
                settings.Strong,
                "OP_PB_L",
                ToUnity(settings.LeftEndpoint),
                false
            );
            bones.StrongRight = CreatePhysBone(
                variantsRoot.transform,
                "Strong",
                "Right",
                request.RightBone,
                settings.Strong,
                "OP_PB_R",
                ToUnity(settings.RightEndpoint),
                false
            );
            bones.WeakGravityLeft = CreatePhysBone(
                variantsRoot.transform,
                "WeakGravity",
                "Left",
                request.LeftBone,
                settings.WeakGravity,
                "OP_PB_L",
                ToUnity(settings.LeftEndpoint),
                false
            );
            bones.WeakGravityRight = CreatePhysBone(
                variantsRoot.transform,
                "WeakGravity",
                "Right",
                request.RightBone,
                settings.WeakGravity,
                "OP_PB_R",
                ToUnity(settings.RightEndpoint),
                false
            );
            bones.StrongGravityLeft = CreatePhysBone(
                variantsRoot.transform,
                "StrongGravity",
                "Left",
                request.LeftBone,
                settings.StrongGravity,
                "OP_PB_L",
                ToUnity(settings.LeftEndpoint),
                false
            );
            bones.StrongGravityRight = CreatePhysBone(
                variantsRoot.transform,
                "StrongGravity",
                "Right",
                request.RightBone,
                settings.StrongGravity,
                "OP_PB_R",
                ToUnity(settings.RightEndpoint),
                false
            );
            variantsRoot.transform.Find("Weak").gameObject.SetActive(true);
            variantsRoot.transform.Find("Off").gameObject.SetActive(false);
            variantsRoot.transform.Find("Strong").gameObject.SetActive(false);
            variantsRoot.transform.Find("WeakGravity").gameObject.SetActive(false);
            variantsRoot.transform.Find("StrongGravity").gameObject.SetActive(false);
            if (settings.WaterBalloon != null)
            {
                var secondary = EnsureGroup(variantsRoot.transform, "WaterBalloonSecondary", true);
                var leftChest =
                    request.LeftBone.parent != null ? request.LeftBone.parent : request.LeftBone;
                var rightChest =
                    request.RightBone.parent != null ? request.RightBone.parent : request.RightBone;
                var leftFollow = CreateChestFollow(secondary, leftChest, "ChestFollow");
                var rightFollow =
                    leftChest == rightChest
                        ? leftFollow
                        : CreateChestFollow(secondary, rightChest, "ChestFollowRight");
                var left = CreateSecondaryBone(
                    leftFollow,
                    "Left",
                    request.LeftBone,
                    settings.WaterBalloon.SecondaryForces,
                    ToUnity(settings.LeftEndpoint)
                );
                var right = CreateSecondaryBone(
                    rightFollow,
                    "Right",
                    request.RightBone,
                    settings.WaterBalloon.SecondaryForces,
                    ToUnity(settings.RightEndpoint)
                );
                bones.SecondaryLeft = left;
                bones.SecondaryRight = right;
            }
            return bones;
        }

        static Transform CreateChestFollow(Transform parent, Transform chest, string name)
        {
            var follow = new GameObject(name);
            Undo.RegisterCreatedObjectUndo(follow, "Install OpenOPPB");
            follow.transform.SetParent(parent, false);
            follow.transform.position = chest.position;
            follow.transform.rotation = chest.rotation;
            var constraint = follow.AddComponent<VRCParentConstraint>();
            AddSource(constraint, chest, 1f);
            constraint.IsActive = true;
            constraint.Locked = true;
            constraint.GlobalWeight = 1f;
            return follow.transform;
        }

        static Transform CreateSecondaryBone(
            Transform parent,
            string side,
            Transform source,
            PhysBoneForces forces,
            Vector3 endpoint
        )
        {
            var bone = new GameObject(side);
            Undo.RegisterCreatedObjectUndo(bone, "Install OpenOPPB");
            bone.transform.SetParent(parent, true);
            bone.transform.position = source.position;
            bone.transform.rotation = source.rotation;
            PhysBoneFactory.Attach(bone, bone.transform, forces, string.Empty, endpoint);
            return bone.transform;
        }

        static Transform CreateRestBone(
            Transform variantsRoot,
            string variant,
            string side,
            Transform source,
            bool active
        )
        {
            var group = EnsureGroup(variantsRoot, variant, active);
            var follow = new GameObject(side + "Follow");
            Undo.RegisterCreatedObjectUndo(follow, "Install OpenOPPB");
            follow.transform.SetParent(group, true);
            var chest = source.parent != null ? source.parent : source;
            follow.transform.position = chest.position;
            follow.transform.rotation = chest.rotation;
            var followConstraint = follow.AddComponent<VRCParentConstraint>();
            AddSource(followConstraint, chest, 1f);
            followConstraint.IsActive = true;
            followConstraint.Locked = true;
            followConstraint.GlobalWeight = 1f;
            var bone = new GameObject(side);
            Undo.RegisterCreatedObjectUndo(bone, "Install OpenOPPB");
            bone.transform.SetParent(follow.transform, true);
            bone.transform.position = source.position;
            bone.transform.rotation = source.rotation;
            return bone.transform;
        }

        static Transform CreatePhysBone(
            Transform variantsRoot,
            string variant,
            string side,
            Transform source,
            PhysBoneForces forces,
            string parameter,
            Vector3 endpoint,
            bool active
        )
        {
            var bone = CreateRestBone(variantsRoot, variant, side, source, active);
            PhysBoneFactory.Attach(bone.gameObject, bone, forces, parameter, endpoint);
            return bone;
        }

        static Transform EnsureGroup(Transform variantsRoot, string variant, bool active)
        {
            var existing = variantsRoot.Find(variant);
            if (existing != null)
            {
                return existing;
            }

            var group = new GameObject(variant);
            Undo.RegisterCreatedObjectUndo(group, "Install OpenOPPB");
            group.transform.SetParent(variantsRoot, false);
            group.SetActive(active);
            return group.transform;
        }

        static void BuildAuthoring(Transform root, InstallRequest request, OppbSettings settings)
        {
            var authoringObject = new GameObject("Authoring");
            Undo.RegisterCreatedObjectUndo(authoringObject, "Install OpenOPPB");
            authoringObject.transform.SetParent(root, false);
            var authoring = authoringObject.AddComponent<OpenOppbAuthoring>();
            var leftChest =
                request.LeftBone.parent != null ? request.LeftBone.parent : request.LeftBone;
            var rightChest =
                request.RightBone.parent != null ? request.RightBone.parent : request.RightBone;
            authoring.LeftHandle = CreateHandle(
                authoringObject.transform,
                "LeftHandle",
                leftChest.position + ToUnity(settings.LeftLocalPosition)
            );
            authoring.RightHandle = CreateHandle(
                authoringObject.transform,
                "RightHandle",
                rightChest.position + ToUnity(settings.RightLocalPosition)
            );
            authoring.LeftEndpointHandle = CreateHandle(
                authoringObject.transform,
                "LeftEndpoint",
                request.LeftBone.TransformPoint(ToUnity(settings.LeftEndpoint))
            );
            authoring.RightEndpointHandle = CreateHandle(
                authoringObject.transform,
                "RightEndpoint",
                request.RightBone.TransformPoint(ToUnity(settings.RightEndpoint))
            );
            authoring.ColliderRadius = settings.ColliderRadius;
            authoring.JiggleStrength = settings.JiggleStrength;
            authoring.BreastSize = settings.BreastSize;
        }

        static Transform CreateHandle(Transform parent, string name, Vector3 world)
        {
            var handle = new GameObject(name);
            Undo.RegisterCreatedObjectUndo(handle, "Install OpenOPPB");
            handle.transform.SetParent(parent, true);
            handle.transform.position = world;
            return handle.transform;
        }

        static void AddSource(VRCParentConstraint constraint, Transform target, float weight)
        {
            var source = new VRCConstraintSource();
            source.SourceTransform = target;
            source.Weight = weight;
            constraint.Sources.Add(source);
        }

        static void AttachModularAvatar(
            GameObject root,
            RuntimeAnimatorController controller,
            VRC.SDK3.Avatars.ScriptableObjects.VRCExpressionsMenu menu,
            bool squishOnly
        )
        {
            var parameters = root.AddComponent<ModularAvatarParameters>();
            parameters.parameters.Add(
                MakeParam("OpenOPPB_Squish", ParameterSyncType.Bool, 1f, true)
            );
            if (!squishOnly)
            {
                parameters.parameters.Add(
                    MakeParam("OpenOPPB_Mode", ParameterSyncType.Int, 1f, true)
                );
                parameters.parameters.Add(
                    MakeParam("OpenOPPB_Gravity", ParameterSyncType.Bool, 0f, true)
                );
                parameters.parameters.Add(MakePrefix("OP_PB_L"));
                parameters.parameters.Add(MakePrefix("OP_PB_R"));
            }
            var merge = root.AddComponent<ModularAvatarMergeAnimator>();
            merge.animator = controller;
            merge.layerType = VRCAvatarDescriptor.AnimLayerType.FX;
            merge.pathMode = MergeAnimatorPathMode.Absolute;
            merge.matchAvatarWriteDefaults = true;
            merge.deleteAttachedAnimator = true;
            var installer = root.AddComponent<ModularAvatarMenuInstaller>();
            installer.menuToAppend = menu;
        }

        static ParameterConfig MakeParam(
            string name,
            ParameterSyncType type,
            float defaultValue,
            bool saved
        )
        {
            var config = new ParameterConfig();
            config.nameOrPrefix = name;
            config.syncType = type;
            config.defaultValue = defaultValue;
            config.saved = saved;
            config.hasExplicitDefaultValue = true;
            config.localOnly = false;
            return config;
        }

        static ParameterConfig MakePrefix(string prefix)
        {
            var config = new ParameterConfig();
            config.nameOrPrefix = prefix;
            config.syncType = ParameterSyncType.NotSynced;
            config.localOnly = true;
            config.internalParameter = true;
            config.isPrefix = true;
            return config;
        }

        static Vec3 ToCore(Vector3 value)
        {
            return new Vec3(value.x, value.y, value.z);
        }

        static Vector3 ToUnity(Vec3 value)
        {
            return new Vector3(value.X, value.Y, value.Z);
        }

        sealed class VariantBones
        {
            public Transform OffLeft;
            public Transform OffRight;
            public Transform WeakLeft;
            public Transform WeakRight;
            public Transform StrongLeft;
            public Transform StrongRight;
            public Transform WeakGravityLeft;
            public Transform WeakGravityRight;
            public Transform StrongGravityLeft;
            public Transform StrongGravityRight;
            public Transform SecondaryLeft;
            public Transform SecondaryRight;
        }
    }
}
