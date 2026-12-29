using System.IO;
using UnityEditor;
using UnityEngine;

namespace Harukoto.OpenOPPB.Editor
{
    public static class GeneratedAssetWriter
    {
        public const string RootFolder = "Assets/OpenOPPB Generated";

        public static string EnsureFolder(
            string avatarName,
            string existingFolder,
            Transform avatar
        )
        {
            if (IsOwnedFolder(existingFolder) && !FolderUsedByOtherAvatar(existingFolder, avatar))
            {
                return existingFolder;
            }

            if (!AssetDatabase.IsValidFolder(RootFolder))
            {
                AssetDatabase.CreateFolder("Assets", "OpenOPPB Generated");
            }

            var uniquePath = AssetDatabase.GenerateUniqueAssetPath(
                RootFolder + "/" + Sanitize(avatarName)
            );
            var folderName = Path.GetFileName(uniquePath);
            AssetDatabase.CreateFolder(RootFolder, folderName);
            return RootFolder + "/" + folderName;
        }

        public static bool IsOwnedFolder(string folder)
        {
            return !string.IsNullOrEmpty(folder)
                && folder.StartsWith(RootFolder + "/")
                && AssetDatabase.IsValidFolder(folder);
        }

        static bool FolderUsedByOtherAvatar(string folder, Transform avatar)
        {
            var roots = Resources.FindObjectsOfTypeAll<OpenOppbRoot>();
            for (var i = 0; i < roots.Length; i++)
            {
                var root = roots[i];
                if (root == null || root.GeneratedFolder != folder)
                {
                    continue;
                }

                if (avatar == null || !root.transform.IsChildOf(avatar))
                {
                    return true;
                }
            }

            return false;
        }

        public static T SaveAsset<T>(T asset, string path)
            where T : Object
        {
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null)
            {
                EditorUtility.CopySerialized(asset, existing);
                EditorUtility.SetDirty(existing);
                Object.DestroyImmediate(asset);
                return existing;
            }

            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        public static string Sanitize(string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                return "Avatar";
            }

            var invalid = Path.GetInvalidFileNameChars();
            var chars = name.ToCharArray();
            for (var i = 0; i < chars.Length; i++)
            {
                for (var j = 0; j < invalid.Length; j++)
                {
                    if (chars[i] == invalid[j] || chars[i] == '/' || chars[i] == '\\')
                    {
                        chars[i] = '_';
                        break;
                    }
                }
            }

            var sanitized = new string(chars).Trim();
            return string.IsNullOrEmpty(sanitized) ? "Avatar" : sanitized;
        }
    }
}
