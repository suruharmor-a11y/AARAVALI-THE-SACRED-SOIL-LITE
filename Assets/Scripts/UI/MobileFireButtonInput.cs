using UnityEngine;
using UnityEngine.EventSystems;

namespace Aaravali.Lite.UI
{
    public enum MobileFireButtonMode : int { Tap = 0, Hold = 1 }

    /// <summary>Persists the player's tap/hold firing preference.</summary>
    public sealed class MobileFireButtonSettings : MonoBehaviour
    {
        private const string Key = "ARAVALI.Controls.FireMode";
        public MobileFireButtonMode Mode { get; private set; }

        private void Awake() => Mode = (MobileFireButtonMode)Mathf.Clamp(
            PlayerPrefs.GetInt(Key, 1), 0, 1);

        public void ToggleMode()
        {
            Mode = Mode == MobileFireButtonMode.Tap
                ? MobileFireButtonMode.Hold : MobileFireButtonMode.Tap;
            PlayerPrefs.SetInt(Key, (int)Mode);
            PlayerPrefs.Save();
        }
    }

    /// <summary>Pointer-driven fire input; server-side weapon cadence remains authoritative.</summary>
    public sealed class MobileFireButtonInput : MonoBehaviour, IPointerDownHandler,
        IPointerUpHandler, IPointerExitHandler
    {
        [SerializeField, Min(0.04f)] private float repeatInterval = 0.08f;
        private MobileCombatInput combat;
        private MobileFireButtonSettings settings;
        private bool held;
        private float nextShotTime;

        public void Configure(MobileCombatInput combatInput, MobileFireButtonSettings fireSettings)
        {
            combat = combatInput;
            settings = fireSettings;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (combat == null || settings == null) return;
            if (settings.Mode == MobileFireButtonMode.Tap)
            {
                combat.FirePressed();
                return;
            }
            held = true;
            nextShotTime = 0f;
            FireIfReady();
        }

        private void Update()
        {
            if (held) FireIfReady();
        }

        private void FireIfReady()
        {
            if (Time.unscaledTime < nextShotTime) return;
            combat.FirePressed();
            nextShotTime = Time.unscaledTime + repeatInterval;
        }

        public void OnPointerUp(PointerEventData eventData) => held = false;
        public void OnPointerExit(PointerEventData eventData) => held = false;
        private void OnDisable() => held = false;
    }
}
