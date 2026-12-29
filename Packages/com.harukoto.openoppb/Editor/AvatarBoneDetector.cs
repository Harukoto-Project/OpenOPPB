using System.Collections.Generic;
using Harukoto.OpenOPPB;
using UnityEngine;
using VRC.SDK3.Avatars.Components;

namespace Harukoto.OpenOPPB.Editor
{
    public sealed class DetectedBreastBones
    {
        public Transform Chest;
        public Transform Left;
        public Transform Right;
        public readonly List<Transform> Candidates = new List<Transform>();
        public bool FoundBoth;
    }

    public static class AvatarBoneDetector
    {
        public static DetectedBreastBones Detect(VRCAvatarDescriptor descriptor)
        {
            var result = new DetectedBreastBones();
            if (descriptor == null)
            {
                return result;
            }

            var animator = descriptor.GetComponent<Animator>();
            if (animator != null && animator.isHuman)
            {
                result.Chest = animator.GetBoneTransform(HumanBodyBones.UpperChest);
                if (result.Chest == null)
                {
                    result.Chest = animator.GetBoneTransform(HumanBodyBones.Chest);
                }
            }

            if (result.Chest == null)
            {
                result.Chest = FindByName(descriptor.transform, "Chest");
            }

            var searchRoot = result.Chest != null ? result.Chest : descriptor.transform;
            CollectCandidates(searchRoot, result.Candidates);
            var names = new List<string>(result.Candidates.Count);
            for (var i = 0; i < result.Candidates.Count; i++)
            {
                names.Add(result.Candidates[i].name);
            }

            var match = BoneNameMatcher.Match(names);
            if (match.LeftIndex >= 0)
            {
                result.Left = result.Candidates[match.LeftIndex];
            }

            if (match.RightIndex >= 0)
            {
                result.Right = result.Candidates[match.RightIndex];
            }

            result.FoundBoth = result.Left != null && result.Right != null;
            return result;
        }

        public static float EstimateBoneLength(Transform bone)
        {
            if (bone == null)
            {
                return 0.08f;
            }

            if (bone.childCount > 0)
            {
                var max = 0f;
                for (var i = 0; i < bone.childCount; i++)
                {
                    var child = bone.GetChild(i);
                    var dist = Vector3.Distance(bone.position, child.position);
                    if (dist > max)
                    {
                        max = dist;
                    }
                }

                if (max > 0.01f)
                {
                    return max;
                }
            }

            var renderer = bone.GetComponentInParent<SkinnedMeshRenderer>();
            if (renderer != null)
            {
                var size = renderer.bounds.size;
                var estimate = Mathf.Max(size.x, size.y, size.z) * 0.08f;
                if (estimate > 0.02f)
                {
                    return Mathf.Clamp(estimate, 0.03f, 0.16f);
                }
            }

            return 0.08f;
        }

        public static string PathFromRoot(Transform root, Transform target)
        {
            if (root == null || target == null)
            {
                return string.Empty;
            }

            if (target == root)
            {
                return string.Empty;
            }

            var stack = new Stack<string>();
            var current = target;
            while (current != null && current != root)
            {
                stack.Push(current.name);
                current = current.parent;
            }

            if (current != root)
            {
                return string.Empty;
            }

            return string.Join("/", stack.ToArray());
        }

        static void CollectCandidates(Transform root, List<Transform> output)
        {
            var all = root.GetComponentsInChildren<Transform>(true);
            for (var i = 0; i < all.Length; i++)
            {
                if (BoneNameMatcher.IsBreastCandidate(all[i].name))
                {
                    output.Add(all[i]);
                }
            }
        }

        static Transform FindByName(Transform root, string token)
        {
            var all = root.GetComponentsInChildren<Transform>(true);
            for (var i = 0; i < all.Length; i++)
            {
                if (all[i].name.IndexOf(token, System.StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return all[i];
                }
            }

            return null;
        }
    }
}
