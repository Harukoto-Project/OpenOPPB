using Harukoto.OpenOPPB;
using nadena.dev.modular_avatar.core;
using UnityEditor;
using UnityEngine;
using VRC.Dynamics;
using VRC.SDK3.Avatars.Components;
using VRC.SDK3.Dynamics.Constraint.Components;

namespace Harukoto.OpenOPPB.Editor
{
    public sealed class InstallRequest
    {
        public VRCAvatarDescriptor Avatar;
        public Transform LeftBone;
        public Transform RightBone;
        public bool ApplyPresetIfAvailable;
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

            if (request.LeftBone == null || request.RightBone == null)
            {
                result.Message = "左右の胸ボーンを指定してください";
                return result;
            }

            var avatar = request.Avatar;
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

            if (request.OverrideSettings != null)
            {
                settings = PresetApply.Clone(request.OverrideSettings);
            }

            Undo.IncrementCurrentGroup();
            var undo = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Install OpenOPPB");
            RemoveExisting(avatar.transform);
            var folder = GeneratedAssetWriter.EnsureFolder(avatar.gameObject.name);
            var rootObject = new GameObject(RootName);
            Undo.RegisterCreatedObjectUndo(rootObject, "Install OpenOPPB");
            rootObject.transform.SetParent(avatar.transform, false);
            var root = rootObject.AddComponent<OpenOppbRoot>();
            var variants = BuildVariants(rootObject.transform, avatar.transform, request, settings);
            BuildAuthoring(rootObject.transform, request, settings);
            ApplyBreastConstraints(request.LeftBone, variants, true);
            ApplyBreastConstraints(request.RightBone, variants, false);
            var leftPath = AvatarBoneDetector.PathFromRoot(avatar.transform, request.LeftBone);
            var rightPath = AvatarBoneDetector.PathFromRoot(avatar.transform, request.RightBone);
            var animator = AnimatorFactory.Build(folder, settings, leftPath, rightPath);
            var menu = MenuFactory.Build(folder);
            AttachModularAvatar(rootObject, animator.Controller, menu);
            FillRoot(root, avatar, identity, request, settings, folder, result);
            EditorUtility.SetDirty(avatar.gameObject);
            AssetDatabase.SaveAssets();
            Undo.CollapseUndoOperations(undo);
            result.Success = true;
            result.Root = root;
            result.Message = result.UsedPreset
                ? "プリセットを適用してインストールしました"
                : "汎用設定でインストールしました";
            return result;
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
            var settings = GenericDefaults.Compute(metrics);
            if (root == null)
            {
                return settings;
            }

            var authoring = root.GetComponentInChildren<OpenOppbAuthoring>(true);
            if (authoring == null)
            {
                return settings;
            }

            if (authoring.LeftHandle != null)
            {
                settings.LeftLocalPosition = ToCore(
                    authoring.LeftHandle.position
                        - (leftBone.parent != null ? leftBone.parent.position : leftBone.position)
                );
            }

            if (authoring.RightHandle != null)
            {
                settings.RightLocalPosition = ToCore(
                    authoring.RightHandle.position
                        - (
                            rightBone.parent != null
                                ? rightBone.parent.position
                                : rightBone.position
                        )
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

        static void FillRoot(
            OpenOppbRoot root,
            VRCAvatarDescriptor avatar,
            AvatarIdentityInfo identity,
            InstallRequest request,
            OppbSettings settings,
            string folder,
            InstallResult result
        )
        {
            root.AvatarName = avatar.gameObject.name;
            root.IdentityHash = identity.IdentityHash;
            root.LeftBonePath = AvatarBoneDetector.PathFromRoot(avatar.transform, request.LeftBone);
            root.RightBonePath = AvatarBoneDetector.PathFromRoot(
                avatar.transform,
                request.RightBone
            );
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
            root.UsedPreset = result.UsedPreset;
            root.PresetSource = result.PresetSource;
        }

        static void RemoveExisting(Transform avatar)
        {
            var existing = avatar.Find(RootName);
            if (existing != null)
            {
                Undo.DestroyObjectImmediate(existing.gameObject);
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
            return bones;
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
            authoring.LeftHandle = CreateHandle(
                authoringObject.transform,
                "LeftHandle",
                request.LeftBone.position
            );
            authoring.RightHandle = CreateHandle(
                authoringObject.transform,
                "RightHandle",
                request.RightBone.position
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

        static void ApplyBreastConstraints(Transform breast, VariantBones variants, bool left)
        {
            var constraint = breast.GetComponent<VRCParentConstraint>();
            if (constraint == null)
            {
                constraint = Undo.AddComponent<VRCParentConstraint>(breast.gameObject);
            }

            constraint.ClearSources();
            AddSource(constraint, left ? variants.WeakLeft : variants.WeakRight, 1f);
            AddSource(constraint, left ? variants.StrongLeft : variants.StrongRight, 0f);
            AddSource(constraint, left ? variants.WeakGravityLeft : variants.WeakGravityRight, 0f);
            AddSource(
                constraint,
                left ? variants.StrongGravityLeft : variants.StrongGravityRight,
                0f
            );
            AddSource(constraint, left ? variants.OffLeft : variants.OffRight, 0f);
            constraint.IsActive = true;
            constraint.Locked = true;
            constraint.GlobalWeight = 1f;
        }

        static void AddSource(VRCParentConstraint constraint, Transform target, float weight)
        {
            var source = new VRCConstraintSource();
            source.SourceTransform = target;
            source.Weight = weight;
            constraint.AddSource(source);
        }

        static void AttachModularAvatar(
            GameObject root,
            RuntimeAnimatorController controller,
            VRC.SDK3.Avatars.ScriptableObjects.VRCExpressionsMenu menu
        )
        {
            var parameters = root.AddComponent<ModularAvatarParameters>();
            parameters.parameters.Add(MakeParam("OpenOPPB_Mode", ParameterSyncType.Int, 1f, true));
            parameters.parameters.Add(
                MakeParam("OpenOPPB_Squish", ParameterSyncType.Bool, 1f, true)
            );
            parameters.parameters.Add(
                MakeParam("OpenOPPB_Gravity", ParameterSyncType.Bool, 0f, true)
            );
            parameters.parameters.Add(MakePrefix("OP_PB_L"));
            parameters.parameters.Add(MakePrefix("OP_PB_R"));
            var merge = root.AddComponent<ModularAvatarMergeAnimator>();
            merge.animator = controller;
            merge.layerType = VRCAvatarDescriptor.AnimLayerType.FX;
            merge.pathMode = MergeAnimatorPathMode.Absolute;
            merge.matchAvatarWriteDefaults = true;
            merge.deleteAttachedAnimator = true;
            var installer = root.AddComponent<ModularAvatarMenuInstaller>();
            installer.menuToInstall = menu;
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
        }
    }
}
