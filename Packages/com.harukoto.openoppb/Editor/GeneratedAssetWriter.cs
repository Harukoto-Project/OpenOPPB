using System.IO;
using UnityEditor;
using UnityEngine;

namespace Harukoto.OpenOPPB.Editor
{
    public static class GeneratedAssetWriter
    {
        public static string EnsureFolder(string avatarName)
        {
            var safe = Sanitize(avatarName);
            var root = "Assets/OpenOPPB Generated";
            if (!AssetDatabase.IsValidFolder(root))
            {
                AssetDatabase.CreateFolder("Assets", "OpenOPPB Generated");
            }

            var folder = root + "/" + safe;
            if (!AssetDatabase.IsValidFolder(folder))
            {
                AssetDatabase.CreateFolder(root, safe);
            }

            return folder;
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
