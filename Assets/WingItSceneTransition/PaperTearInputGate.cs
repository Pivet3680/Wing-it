using UnityEngine;

namespace WingIt.Transition
{
    [DisallowMultipleComponent]
    public sealed class PaperTearInputGate : MonoBehaviour
    {
        [Tooltip("Input-reading behaviours to suspend during a transition into this scene.")]
        [SerializeField] private Behaviour[] inputReaders;

        private bool[] restoreEnabled;

        internal void Hold()
        {
            if (restoreEnabled != null || inputReaders == null) return;
            restoreEnabled = new bool[inputReaders.Length];
            for (int i = 0; i < inputReaders.Length; i++)
            {
                Behaviour reader = inputReaders[i];
                if (!reader || !reader.enabled) continue;
                reader.enabled = false;
                restoreEnabled[i] = true;
            }
        }

        internal void Release()
        {
            if (restoreEnabled == null) return;
            for (int i = 0; i < inputReaders.Length; i++)
                if (restoreEnabled[i] && inputReaders[i]) inputReaders[i].enabled = true;
            restoreEnabled = null;
        }

        private void OnDestroy() => Release();
    }
}
