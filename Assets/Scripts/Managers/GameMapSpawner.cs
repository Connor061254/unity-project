using UnityEngine;
using Unity.Netcode;

public class GameMapSpawner : NetworkBehaviour
{
    public override void OnNetworkSpawn()
    {
        if(!IsServer) return;

        SpawnAllPlayers();
    }

    private void SpawnAllPlayers()
    {
        foreach (ulong clientID in NetworkManager.Singleton.ConnectedClientsIds)
        {
            if (!NetworkManager.Singleton.ConnectedClients.TryGetValue(clientID, out NetworkClient client)
                || client == null
                || client.PlayerObject == null)
            {
                Debug.LogError($"Cannot spawn a match avatar: client {clientID} has no player object.");
                continue;
            }

            PlayerDataBackpack backpack = client.PlayerObject.GetComponent<PlayerDataBackpack>();

            if (backpack == null)
            {
                Debug.LogError($"Cannot spawn a match avatar: client {clientID}'s player object is missing PlayerDataBackpack.");
                continue;
            }

            if (backpack.currentLobbyChamp != null && backpack.currentLobbyChamp.IsSpawned)
            {
                backpack.currentLobbyChamp.Despawn();
            }

            float TeamId = backpack.TeamIndex.Value;

            GameObject spawnLocation = GameObject.FindWithTag("Team" + TeamId + "Spawn");

            Vector3 spawnPos = Vector3.zero;
            if (spawnLocation != null)
            {
                Vector3 offset = new Vector3(Random.Range(-2f, 2f), 0, Random.Range(-2f, 2f));
                spawnPos = spawnLocation.transform.position + offset;
            }

            backpack.SpawnAvatarInGame(spawnPos);
        }
    }
}
