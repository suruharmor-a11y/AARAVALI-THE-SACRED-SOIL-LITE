using UnityEngine;

namespace Aaravali.Lite.Network
{
    /// <summary>Keeps the single NetworkManager and UGS service root alive across network scene changes.</summary>
    [DefaultExecutionOrder(-10000)]
    [DisallowMultipleComponent]
    public sealed class NetworkRootPersistence : MonoBehaviour
    {
        private static NetworkRootPersistence instance;

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                // Disable sibling behaviours immediately so a duplicate NetworkManager
                // cannot run Awake and replace NGO's live singleton before destruction.
                foreach (MonoBehaviour component in GetComponents<MonoBehaviour>())
                    if (component != this) component.enabled = false;
                Destroy(gameObject);
                return;
            }

            instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void OnDestroy()
        {
            if (instance == this) instance = null;
        }
    }
}
