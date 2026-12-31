using UnityEngine;

namespace Harukoto.OpenOPPB.Editor
{
    public static class OpenOppbComponentCleanup
    {
        public static void RemoveComponents(GameObject avatarRoot)
        {
            if (avatarRoot == null)
            {
                return;
            }

            var components = avatarRoot.GetComponentsInChildren<Component>(true);
            for (var i = 0; i < components.Length; i++)
            {
                var component = components[i];
                if (
                    component is OpenOppbMarker
                    || component is OpenOppbRoot
                    || component is OpenOppbAuthoring
                )
                {
                    Object.DestroyImmediate(component);
                }
            }
        }
    }
}
