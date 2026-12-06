using System;
using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.Core;
using UnityEngine;

namespace Aaravali.Lite.Network
{
    public sealed class UnityServicesBootstrap : MonoBehaviour
    {
        public static UnityServicesBootstrap Instance { get; private set; }
        public bool IsReady { get; private set; }
        public string PlayerId => AuthenticationService.Instance.IsSignedIn ? AuthenticationService.Instance.PlayerId : string.Empty;
        public event Action<bool, string> ReadyChanged;

        private async void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            await InitializeAsync();
        }

        public async Task InitializeAsync()
        {
            try
            {
                if (UnityServices.State != ServicesInitializationState.Initialized)
                    await UnityServices.InitializeAsync();
                if (!AuthenticationService.Instance.IsSignedIn)
                    await AuthenticationService.Instance.SignInAnonymouslyAsync();
                IsReady = AuthenticationService.Instance.IsSignedIn;
                ReadyChanged?.Invoke(IsReady, IsReady ? PlayerId : "Authentication did not complete.");
            }
            catch (Exception ex)
            {
                IsReady = false;
                Debug.LogError($"Aaravali services initialization failed: {ex}");
                ReadyChanged?.Invoke(false, ex.Message);
            }
        }
    }
}