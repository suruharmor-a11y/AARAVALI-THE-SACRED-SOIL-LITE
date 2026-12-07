using System;
using System.Net;
using System.Net.Sockets;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Aaravali.Lite.Network
{
    /// <summary>
    /// Optional direct IPv4 host/client path for same-LAN testing and explicitly port-forwarded servers.
    /// Prefer Relay for internet play; direct UDP does not provide Relay's DTLS protection.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DirectIpConnectionManager : MonoBehaviour
    {
        [SerializeField, Min(1)] private int defaultPort = 7777;

        public event Action<string> StatusChanged;
        public bool IsConnected => NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening;

        public bool StartHost(string portText)
        {
            if (!TryGetPort(portText, out ushort port)) return false;
            if (!TryGetNetwork(out NetworkManager manager, out UnityTransport transport)) return false;
            if (manager.IsListening)
            {
                StatusChanged?.Invoke("Disconnect from the current session before starting a direct-IP host.");
                return false;
            }

            try
            {
                transport.UseEncryption = false;
                transport.SetConnectionData("0.0.0.0", port, "0.0.0.0");
                manager.OnClientDisconnectCallback -= HandleClientDisconnected;
                manager.OnClientDisconnectCallback += HandleClientDisconnected;
                if (!manager.StartHost())
                {
                    manager.OnClientDisconnectCallback -= HandleClientDisconnected;
                    StatusChanged?.Invoke("Direct-IP host could not start. Check the port and NetworkManager configuration.");
                    return false;
                }

                StatusChanged?.Invoke($"Direct-IP host started on UDP port {port}. Share your LAN IPv4 address; internet players need router port forwarding.");
                if (manager.SceneManager == null)
                {
                    manager.Shutdown();
                    StatusChanged?.Invoke("Direct-IP host stopped because NGO scene management is disabled.");
                    return false;
                }
                if (SceneManager.GetActiveScene().name != "02_Lobby")
                {
                    SceneEventProgressStatus sceneStatus = manager.SceneManager.LoadScene(
                        "02_Lobby", LoadSceneMode.Single);
                    if (sceneStatus != SceneEventProgressStatus.Started)
                    {
                        manager.Shutdown();
                        StatusChanged?.Invoke($"Direct-IP host stopped because the shared Lobby could not load: {sceneStatus}");
                        return false;
                    }
                }
                return true;
            }
            catch (Exception exception)
            {
                if (manager != null)
                {
                    manager.OnClientDisconnectCallback -= HandleClientDisconnected;
                    if (manager.IsListening) manager.Shutdown();
                }
                Debug.LogException(exception);
                StatusChanged?.Invoke($"Direct-IP host failed: {exception.Message}");
                return false;
            }
        }

        public bool StartClient(string address, string portText)
        {
            if (!TryGetPort(portText, out ushort port)) return false;
            if (!IPAddress.TryParse((address ?? string.Empty).Trim(), out IPAddress parsed) ||
                parsed.AddressFamily != AddressFamily.InterNetwork)
            {
                StatusChanged?.Invoke("Enter a valid IPv4 address, for example 192.168.1.20.");
                return false;
            }

            if (!TryGetNetwork(out NetworkManager manager, out UnityTransport transport)) return false;
            if (manager.IsListening)
            {
                StatusChanged?.Invoke("Disconnect from the current session before joining a direct-IP host.");
                return false;
            }

            try
            {
                transport.UseEncryption = false;
                transport.SetConnectionData(parsed.ToString(), port);
                manager.OnClientDisconnectCallback -= HandleClientDisconnected;
                manager.OnClientDisconnectCallback += HandleClientDisconnected;
                if (!manager.StartClient())
                {
                    manager.OnClientDisconnectCallback -= HandleClientDisconnected;
                    StatusChanged?.Invoke("Direct-IP client could not start. Check the address, port and NetworkManager configuration.");
                    return false;
                }

                StatusChanged?.Invoke($"Connecting to {parsed}:{port} over UDP...");
                return true;
            }
            catch (Exception exception)
            {
                if (manager != null)
                {
                    manager.OnClientDisconnectCallback -= HandleClientDisconnected;
                    if (manager.IsListening) manager.Shutdown();
                }
                Debug.LogException(exception);
                StatusChanged?.Invoke($"Direct-IP join failed: {exception.Message}");
                return false;
            }
        }

        public void StopConnection()
        {
            NetworkManager manager = NetworkManager.Singleton;
            if (manager != null)
            {
                manager.OnClientDisconnectCallback -= HandleClientDisconnected;
                if (manager.IsListening) manager.Shutdown();
            }
            StatusChanged?.Invoke("Disconnected from direct-IP session.");
        }

        private void HandleClientDisconnected(ulong clientId)
        {
            NetworkManager manager = NetworkManager.Singleton;
            if (manager != null && !manager.IsServer && clientId == manager.LocalClientId)
                StatusChanged?.Invoke("Direct-IP host disconnected. Return to the Main Menu and reconnect.");
        }

        private void OnDestroy()
        {
            NetworkManager manager = NetworkManager.Singleton;
            if (manager != null)
                manager.OnClientDisconnectCallback -= HandleClientDisconnected;
        }

        public static string GetLocalIPv4Address()
        {
            try
            {
                foreach (IPAddress address in Dns.GetHostEntry(Dns.GetHostName()).AddressList)
                    if (address.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(address))
                        return address.ToString();
            }
            catch (Exception exception) { Debug.LogWarning("Could not discover LAN IPv4 address: " + exception.Message); }
            return string.Empty;
        }

        private bool TryGetPort(string value, out ushort port)
        {
            int parsed = defaultPort;
            if (!string.IsNullOrWhiteSpace(value) &&
                (!int.TryParse(value.Trim(), out parsed) || parsed < 1 || parsed > 65535))
            {
                port = 0;
                StatusChanged?.Invoke("Enter a UDP port between 1 and 65535.");
                return false;
            }

            parsed = Mathf.Clamp(parsed, 1, 65535);
            port = (ushort)parsed;
            return true;
        }

        private bool TryGetNetwork(out NetworkManager manager, out UnityTransport transport)
        {
            manager = NetworkManager.Singleton;
            transport = manager != null ? manager.GetComponent<UnityTransport>() : null;
            if (manager == null || transport == null)
            {
                StatusChanged?.Invoke("NetworkManager or UnityTransport is missing. Run Aaravali One-Click Setup.");
                return false;
            }
            if (manager.NetworkConfig == null || !manager.NetworkConfig.EnableSceneManagement)
            {
                StatusChanged?.Invoke("NGO scene management is disabled; shared Lobby transitions cannot work.");
                return false;
            }
            return true;
        }
    }
}