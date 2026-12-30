using System;
using System.Threading.Tasks;
using Netcode.Transports.Facepunch;
using Steamworks;
using Steamworks.Data;
using Unity.Netcode;
using UnityEngine;

public class SteamInviteHandler : MonoBehaviour
{
    public GameObject championSelectionUI;
    private FacepunchTransport transport;

    void Start()
    {
        if (NetworkManager.Singleton != null)
        {
            transport = NetworkManager.Singleton.GetComponent<FacepunchTransport>();
        }

        SteamFriends.OnGameLobbyJoinRequested += OnGameLobbyJoinRequested;
    }

    private void OnDestroy()
    {
        SteamFriends.OnGameLobbyJoinRequested -= OnGameLobbyJoinRequested;

        if (NetworkManager.Singleton != null)
        {
            NetworkManager.Singleton.OnClientConnectedCallback -= OnClientConnected;
        }
    }

    private async void OnGameLobbyJoinRequested(Lobby lobby, SteamId friendId)
    {
        Debug.Log("Accepted invite! Joining friend's Steam lobby...");

        try
        {
            if (!SteamClient.IsValid)
            {
                Debug.LogError("SteamClient is not initialized yet.");
                return;
            }

            if (!lobby.Id.IsValid)
            {
                Debug.LogError("Received an invalid Steam lobby ID.");
                return;
            }

            RoomEnter joinedLobby = await lobby.Join();
            if (this == null) return;

            if (joinedLobby != RoomEnter.Success)
            {
                Debug.LogError($"Failed to join Steam lobby: {joinedLobby}");
                return;
            }

            Debug.Log("Joined lobby! Shutting down local island...");

            if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening)
            {
                NetworkManager.Singleton.Shutdown();

                while (NetworkManager.Singleton != null && NetworkManager.Singleton.ShutdownInProgress)
                {
                    await Task.Yield();
                    if (this == null) return;
                }
            }

            if (NetworkManager.Singleton == null)
            {
                Debug.LogError("NetworkManager.Singleton is missing after shutdown.");
                return;
            }

            if (transport == null)
            {
                transport = NetworkManager.Singleton.GetComponent<FacepunchTransport>();
            }

            if (transport == null)
            {
                Debug.LogError("FacepunchTransport component not found on NetworkManager.");
                return;
            }

            SteamId targetId = lobby.Owner.Id.IsValid ? lobby.Owner.Id : friendId;
            if (!targetId.IsValid)
            {
                Debug.LogError("Could not determine a valid target Steam ID for the host.");
                return;
            }

            Debug.Log($"Connecting to friend's island ({targetId})...");
            transport.targetSteamId = targetId;

            if (championSelectionUI != null)
            {
                NetworkManager.Singleton.OnClientConnectedCallback -= OnClientConnected;
                NetworkManager.Singleton.OnClientConnectedCallback += OnClientConnected;
            }

            NetworkManager.Singleton.StartClient();
        }
        catch (Exception ex)
        {
            Debug.LogException(ex);
        }
    }

    private void OnClientConnected(ulong clientId)
    {
        if (NetworkManager.Singleton == null) return;

        if (clientId == NetworkManager.Singleton.LocalClientId)
        {
            Debug.Log("Connected to the host! Activating UI.");
            if (championSelectionUI != null)
            {
                championSelectionUI.SetActive(true);
            }

            NetworkManager.Singleton.OnClientConnectedCallback -= OnClientConnected;
        }
    }
}
