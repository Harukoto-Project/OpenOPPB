using System;
using System.Linq;
using Harukoto.OpenOPPB;
using Harukoto.OpenOPPB.Editor;
using UnityEngine;
using VRC.SDKBase;
using Xunit;

namespace OpenOppb.Core.Tests
{
    public sealed class BuildCleanupTests
    {
        [Fact]
        public void OpenOppbComponentsAreEditorOnlyAndRemovedFromBuildClone()
        {
            Assert.All(
                new[] { typeof(OpenOppbAuthoring), typeof(OpenOppbMarker), typeof(OpenOppbRoot) },
                type => Assert.Contains(typeof(IEditorOnly), type.GetInterfaces())
            );

            var original = new GameObject("avatar");
            original.AddComponent<OpenOppbRoot>().enabled = false;
            var inactive = new GameObject("inactive");
            inactive.activeSelf = false;
            inactive.transform.SetParent(original.transform);
            inactive.AddComponent<OpenOppbMarker>();
            var generated = new GameObject("generated");
            generated.transform.SetParent(original.transform);
            generated.AddComponent<GeneratedPhysBone>();
            generated.AddComponent<GeneratedConstraint>();
            var clone = original.Clone();

            OpenOppbComponentCleanup.RemoveComponents(clone);

            Assert.Empty(clone.GetComponentsInChildren<OpenOppbRoot>(true));
            Assert.Empty(clone.GetComponentsInChildren<OpenOppbMarker>(true));
            Assert.Empty(clone.GetComponentsInChildren<OpenOppbAuthoring>(true));
            Assert.Single(clone.GetComponentsInChildren<GeneratedPhysBone>(true));
            Assert.Single(clone.GetComponentsInChildren<GeneratedConstraint>(true));
            Assert.NotNull(clone.transform.Find("generated"));
            Assert.Single(original.GetComponentsInChildren<OpenOppbRoot>(true));
            Assert.Single(original.GetComponentsInChildren<OpenOppbMarker>(true));
        }

        [Fact]
        public void CleanupAcceptsNullAndDoesNotDependOnTransformEarlyReturnConditions()
        {
            OpenOppbComponentCleanup.RemoveComponents(null);

            var noRoot = new GameObject("avatar");
            noRoot.AddComponent<OpenOppbMarker>();
            OpenOppbComponentCleanup.RemoveComponents(noRoot);
            Assert.Empty(noRoot.GetComponentsInChildren<OpenOppbMarker>(true));

            foreach (var keepExisting in new[] { false, true })
            {
                var avatar = new GameObject("avatar");
                var root = avatar.AddComponent<OpenOppbRoot>();
                root.KeepExistingBreastPhysics = keepExisting;
                avatar.AddComponent<OpenOppbAuthoring>();
                OpenOppbComponentCleanup.RemoveComponents(avatar);
                Assert.Empty(
                    avatar.GetComponentsInChildren<Component>(true).OfType<OpenOppbRoot>()
                );
                Assert.Empty(
                    avatar.GetComponentsInChildren<Component>(true).OfType<OpenOppbAuthoring>()
                );
            }

            var missingBones = new GameObject("avatar");
            missingBones.AddComponent<OpenOppbRoot>();
            OpenOppbComponentCleanup.RemoveComponents(missingBones);
            Assert.Empty(missingBones.GetComponentsInChildren<OpenOppbRoot>(true));
        }
    }

    public sealed class GeneratedPhysBone : MonoBehaviour { }

    public sealed class GeneratedConstraint : MonoBehaviour { }
}
