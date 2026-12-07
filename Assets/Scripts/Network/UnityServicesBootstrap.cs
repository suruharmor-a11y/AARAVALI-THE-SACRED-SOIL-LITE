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
        public string PlayerId => AuthenticationService.Instance.IsSignedIn
            ? AuthenticationService.Instance.PlayerId : string.Empty;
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
                    throw new InvalidOperationException(
                        "This Unity project is not linked to a Unity Dashboard project. Open Project Settings > Services and link the correct project before using Authentication, Lobby, Relay or Matchmaker.");

                if (UnityServices.State != ServicesInitializationState.Initialized)
                    await UnityServices.InitializeAsync();

#if UNITY_SERVER
                IsReady = UnityServices.State == ServicesInitializationState.Initialized;
                string message = IsReady ? "Dedicated server services initialized." : "Dedicated server services did not initialize.";
#else
                if (!AuthenticationService.Instance.IsSignedIn)
                    await AuthenticationService.Instance.SignInAnonymouslyAsync();
                IsReady = AuthenticationService.Instance.IsSignedIn;
                string message = IsReady ? PlayerId : "Authentication did not complete.";
#endif
                ReadyChanged?.Invoke(IsReady, message);
                if (!IsReady) Debug.LogError(message);
            }
            catch (Exception ex)
            {
                IsReady = false;
                Debug.LogError($"Aaravali services initialization failed: {ex}");
                ReadyChanged?.Invoke(false, ex.Message);
            }
            finally
            {
                IsInitializing = false;
            }
        }
    }
}
