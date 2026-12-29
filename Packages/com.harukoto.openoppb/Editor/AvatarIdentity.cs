using System.Text;
using Harukoto.OpenOPPB;
using UnityEditor;
using UnityEngine;
using VRC.SDK3.Avatars.Components;

namespace Harukoto.OpenOPPB.Editor
{
    public sealed class AvatarIdentityInfo
    {
        public string AvatarName;
        public string PrefabGuid;
        public string FbxGuid;
        public string BoneSignature;
        public string IdentityHash;
    }

    public static class AvatarIdentity
    {
        public static AvatarIdentityInfo Capture(
            VRCAvatarDescriptor descriptor,
            Transform left,
            Transform right
        )
        {
            var info = new AvatarIdentityInfo();
            info.AvatarName = descriptor != null ? descriptor.gameObject.name : string.Empty;
            info.PrefabGuid = FindGuid(descriptor != null ? descriptor.gameObject : null);
            info.FbxGuid = FindMeshGuid(descriptor);
            info.BoneSignature = BuildBoneSignature(descriptor, left, right);
            info.IdentityHash = IdentityHash.Compute(
                info.AvatarName,
                info.PrefabGuid,
                info.FbxGuid,
                info.BoneSignature
            );
            return info;
        }

        static string FindGuid(GameObject go)
        {
            if (go == null)
            {
                return string.Empty;
            }

            var source = PrefabUtility.GetCorrespondingObjectFromSource(go);
            var target = source != null ? source : go;
            var path = AssetDatabase.GetAssetPath(target);
            if (string.IsNullOrEmpty(path))
            {
                return string.Empty;
            }

            return AssetDatabase.AssetPathToGUID(path);
        }

        static string FindMeshGuid(VRCAvatarDescriptor descriptor)
        {
            if (descriptor == null)
            {
                return string.Empty;
            }

            var renderer = descriptor.GetComponentInChildren<SkinnedMeshRenderer>(true);
            if (renderer == null || renderer.sharedMesh == null)
            {
                return string.Empty;
            }

            var path = AssetDatabase.GetAssetPath(renderer.sharedMesh);
            if (string.IsNullOrEmpty(path))
            {
                return string.Empty;
            }

            return AssetDatabase.AssetPathToGUID(path);
        }

        static string BuildBoneSignature(
            VRCAvatarDescriptor descriptor,
            Transform left,
            Transform right
        )
        {
            var builder = new StringBuilder();
            if (descriptor != null)
            {
                var transforms = descriptor.GetComponentsInChildren<Transform>(true);
                builder.Append(transforms.Length);
            }

            builder.Append('|');
            builder.Append(left != null ? left.name : string.Empty);
            builder.Append('|');
            builder.Append(right != null ? right.name : string.Empty);
            builder.Append('|');
            builder.Append(left != null ? left.childCount : 0);
            builder.Append('|');
            builder.Append(right != null ? right.childCount : 0);
            return builder.ToString();
        }
    }
}
