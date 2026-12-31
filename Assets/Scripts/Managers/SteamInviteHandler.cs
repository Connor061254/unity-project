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

            // 1. Join the Steam lobby FIRST
            RoomEnter joinedLobby = await lobby.Join();

            if (joinedLobby != RoomEnter.Success)
            {
                Debug.LogError($"Failed to join Steam lobby: {joinedLobby}");
                return;
            }

            // 2. Read lobby.Owner.Id BEFORE shutting down NetworkManager/FacepunchTransport
            SteamId hostSteamId = lobby.Owner.Id;
            if (!hostSteamId.IsValid && friendId.IsValid)
            {
                hostSteamId = friendId;
            }

            Debug.Log($"Joined lobby! Host SteamId: {hostSteamId}. Shutting down local island...");

            // 3. Shut down the local host/client safely
            if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening)
            {
                NetworkManager.Singleton.Shutdown();

                while (NetworkManager.Singleton.ShutdownInProgress)
                {
                    await Task.Yield();
                }
            }

            if (transport == null && NetworkManager.Singleton != null)
            {
                transport = NetworkManager.Singleton.GetComponent<FacepunchTransport>();
            }

            if (transport == null)
            {
                Debug.LogError("FacepunchTransport not found on NetworkManager.");
                return;
            }

            Debug.Log("Connecting to friend's island...");

            transport.targetSteamId = hostSteamId;

            if (championSelectionUI != null)
            {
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
