using UnityEngine;
using VRC.SDKBase;

namespace Harukoto.OpenOPPB
{
    [DisallowMultipleComponent]
    [AddComponentMenu("")]
    public sealed class OpenOppbMarker : MonoBehaviour, IEditorOnly
    {
        public string Kind;
    }
}
