using UnityEditor;
using UnityEngine;
using VRC.SDK3.Avatars.ScriptableObjects;

namespace Harukoto.OpenOPPB.Editor
{
    public static class MenuFactory
    {
        public static VRCExpressionsMenu Build(string folder, bool squishOnly)
        {
            var menuPath = folder + "/OpenOPPB_Menu.asset";
            var existing = AssetDatabase.LoadAssetAtPath<VRCExpressionsMenu>(menuPath);
            if (existing != null)
            {
                AssetDatabase.DeleteAsset(menuPath);
            }

            var innerPath = folder + "/OpenOPPB_Inner.asset";
            var existingInner = AssetDatabase.LoadAssetAtPath<VRCExpressionsMenu>(innerPath);
            if (existingInner != null)
            {
                AssetDatabase.DeleteAsset(innerPath);
            }

            var inner = ScriptableObject.CreateInstance<VRCExpressionsMenu>();
            inner.name = "OpenOPPB_Inner";
            inner.controls = new System.Collections.Generic.List<VRCExpressionsMenu.Control>();
            inner.controls.Add(MakeToggle("つぶれ", "OpenOPPB_Squish", 1));
            if (!squishOnly)
            {
                inner.controls.Add(MakeToggle("重力強調", "OpenOPPB_Gravity", 1));
                inner.controls.Add(MakeToggle("揺れオフ", "OpenOPPB_Mode", 0));
                inner.controls.Add(MakeToggle("弱減衰", "OpenOPPB_Mode", 1));
                inner.controls.Add(MakeToggle("強減衰", "OpenOPPB_Mode", 2));
                inner.controls.Add(MakeToggle("弱減衰と重力", "OpenOPPB_Mode", 3));
                inner.controls.Add(MakeToggle("強減衰と重力", "OpenOPPB_Mode", 4));
            }
            AssetDatabase.CreateAsset(inner, innerPath);
            var root = ScriptableObject.CreateInstance<VRCExpressionsMenu>();
            root.name = "OpenOPPB_Menu";
            root.controls = new System.Collections.Generic.List<VRCExpressionsMenu.Control>();
            var submenu = new VRCExpressionsMenu.Control();
            submenu.name = "OpenOPPB";
            submenu.type = VRCExpressionsMenu.Control.ControlType.SubMenu;
            submenu.subMenu = inner;
            root.controls.Add(submenu);
            AssetDatabase.CreateAsset(root, menuPath);
            return root;
        }

        static VRCExpressionsMenu.Control MakeToggle(string name, string parameter, int value)
        {
            var control = new VRCExpressionsMenu.Control();
            control.name = name;
            control.type = VRCExpressionsMenu.Control.ControlType.Toggle;
            control.parameter = new VRCExpressionsMenu.Control.Parameter();
            control.parameter.name = parameter;
            control.value = value;
            return control;
        }
    }
}
