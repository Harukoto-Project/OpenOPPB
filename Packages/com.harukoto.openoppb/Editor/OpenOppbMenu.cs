using UnityEditor;
using UnityEngine;

namespace Harukoto.OpenOPPB.Editor
{
    public static class OpenOppbMenu
    {
        [MenuItem("Harukoto Project/OpenOPPB")]
        public static void Open()
        {
            var window = EditorWindow.GetWindow<OpenOppbWindow>();
            window.titleContent = new GUIContent("OpenOPPB");
            window.minSize = new Vector2(420f, 520f);
            window.Show();
        }
    }
}
