using System;
using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.Core;
using UnityEngine;

namespace Aaravali.Lite.Network
{
    [DisallowMultipleComponent]
    public sealed class UnityServicesBootstrap : MonoBehaviour
    {
        public static UnityServicesBootstrap Instance { get; private set; }
        public bool IsReady { get; private set; }
        public bool IsInitializing { get; private set; }
        public string PlayerId
        {
            get
            {
                if (UnityServices.State != ServicesInitializationState.Initialized) return string.Empty;
                return AuthenticationService.Instance.IsSignedIn
                    ? AuthenticationService.Instance.PlayerId : string.Empty;
            }
        }
        public event Action<bool, string> ReadyChanged;

        private Task initializationTask;

        private async void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            await InitializeAsync();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public Task InitializeAsync()
        {
            if (IsReady) return Task.CompletedTask;
            if (initializationTask != null) return initializationTask;
            initializationTask = InitializeInternalAsync();
            return initializationTask;
        }

        public async Task RetryInitializationAsync()
        {
            if (IsReady || IsInitializing) return;
            initializationTask = null;
            await InitializeAsync();
        }

        private async Task InitializeInternalAsync()
        {
            IsInitializing = true;
            try
            {
                if (string.IsNullOrWhiteSpace(Application.cloudProjectId))
                {
                    const string projectLinkMessage = "Unity Dashboard project is not linked in Project Settings > Services. Online UGS features are disabled; use LAN / Direct IP when available.";
                    IsReady = false;
                    Debug.LogWarning("Aaravali: " + projectLinkMessage);
                    ReadyChanged?.Invoke(false, projectLinkMessage);
                    return;
                }

                if (UnityServices.State != ServicesInitializationState.Initialized)
                    await UnityServices.InitializeAsync();

#if UNITY_SERVER
                IsReady = UnityServices.State == ServicesInitializationState.Initialized;
                string statusMessage = IsReady ? "Dedicated server services initialized." : "Dedicated server services did not initialize.";
#else
                if (!AuthenticationService.Instance.IsSignedIn)
                    await AuthenticationService.Instance.SignInAnonymouslyAsync();
                IsReady = AuthenticationService.Instance.IsSignedIn;
                string statusMessage = IsReady ? PlayerId : "Authentication did not complete.";
#endif
                ReadyChanged?.Invoke(IsReady, statusMessage);
                if (!IsReady) Debug.LogWarning("Aaravali services are not ready: " + statusMessage);
            }
            catch (Exception ex)
            {
                IsReady = false;
                string errorMessage = "Online services unavailable; LAN / Direct IP can still be used if configured. " + ex.Message;
                Debug.LogWarning("Aaravali services initialization skipped/failed: " + ex.Message);
                ReadyChanged?.Invoke(false, errorMessage);
            }
            finally
            {
                IsInitializing = false;
            }
        }
    }
}
