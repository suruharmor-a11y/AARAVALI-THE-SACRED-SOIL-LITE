using Aaravali.Lite.Gameplay;
using Unity.Netcode;
using UnityEngine;

namespace Aaravali.Lite.UI
{
    /// <summary>Owner-local ADS and optic selector. Bind button down/up to AimPressed/AimReleased.</summary>
    public sealed class MobileAimInput : MonoBehaviour
    {
        [SerializeField] private bool toggleAim;
        [SerializeField] private AimScopeLevel selectedScope = AimScopeLevel.IronRedHolo;
        private ThirdPersonCameraRig rig;
        private PlayerCombatSystem combat;
        private int lastWeaponIndex = -1;
        private bool aiming;

        public void AimPressed()
        {
            ResolveRig();
            if (rig == null) return;
            aiming = toggleAim ? !aiming : true;
            rig.SetAimState(aiming, selectedScope);
        }

        public void AimReleased()
        {
            if (toggleAim) return;
            aiming = false;
            ResolveRig();
            if (rig != null) rig.SetAimState(false, selectedScope);
        }

        public void SelectScope(int scopeIndex)
        {
            selectedScope = (AimScopeLevel)Mathf.Clamp(scopeIndex, 0, AimSensitivitySettings.ScopeCount - 1);
            ResolveRig();
            if (rig != null) rig.SetAimState(aiming, selectedScope);
        }

        private void Update()
        {
            ResolveRig();
            if (combat == null || !combat.IsSpawned) return;
            int weaponIndex = combat.EquippedWeaponIndex.Value;
            if (weaponIndex == lastWeaponIndex) return;
            lastWeaponIndex = weaponIndex;
            selectedScope = combat.DefaultScopeForEquippedWeapon;
            if (rig != null) rig.SetAimState(aiming, selectedScope);
        }

        public void NextScopePressed()
        {
            int next = ((int)selectedScope + 1) % AimSensitivitySettings.ScopeCount;
            SelectScope(next);
        }

        public void SetScopeIndex(int scopeIndex) => SelectScope(scopeIndex);
        public void SetToggleAim(bool enabled) => toggleAim = enabled;

        private void ResolveRig()
        {
            if (rig != null && rig.IsSpawned && rig.IsOwner) return;
            NetworkManager manager = NetworkManager.Singleton;
            NetworkObject player = manager != null && manager.LocalClient != null
                ? manager.LocalClient.PlayerObject : null;
            rig = player != null ? player.GetComponent<ThirdPersonCameraRig>() : null;
            combat = player != null ? player.GetComponent<PlayerCombatSystem>() : null;
        }

        private void OnDisable()
        {
            if (rig != null && rig.IsSpawned && rig.IsOwner)
                rig.SetAimState(false, selectedScope);
            aiming = false;
        }
    }
}
