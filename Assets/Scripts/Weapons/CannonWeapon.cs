using Unity.Mathematics;
using Unity.Netcode;
using UnityEngine;

// The cannon signs the IWeapon contract
public class CannonWeapon : NetworkBehaviour, IWeapon 
{
    [Header("Cannon Setup")]
    public GameObject cannonballPrefab; 
    public Transform firePoint;

         
    
    [Header("Firing Settings")]
    public float fireForce = 2000f;     
    public float recoilForce = 40f; 

    private KnockBack assingedKnockback;

    // This is the method the player script will trigger when you press the "Melee" button
    public void Attack(GameObject attacker)
    {
        NetworkObject playerNetObj = GetComponentInParent<NetworkObject>();
        if (IsOwner && playerNetObj != null)
        {
            ApplyRecoil();
        }
       PerformShootCannonRpc(firePoint.position, firePoint.rotation);
    }

    public void SetupWeaponOwner(KnockBack playerKockback)
    {
        assingedKnockback = playerKockback;
    }

    private void ApplyRecoil()
    {
        Debug.Log("Recoil Applied!");
        var playerKnockback = assingedKnockback;
            if(playerKnockback != null)
            {
                Vector3 recoilDirection = -firePoint.forward;
                playerKnockback.AddKnockBack(recoilForce, recoilDirection);
                Debug.Log("Successfully called AddKnockBack!");
            }
        else
        {
            Debug.LogError("CRITICAL: Weapon could not find the KnockBack script in its parents!");
        }
    }

    [Rpc(SendTo.Server)]
    private void PerformShootCannonRpc(Vector3 firePosition, Quaternion fireRotation)
    {
        GameObject newCannonball = Instantiate(cannonballPrefab, firePosition, fireRotation);
        NetworkObject netObj = newCannonball.GetComponent<NetworkObject>();

        if(netObj != null)
        {
            netObj.Spawn();
        }
        
        var ballRb = newCannonball.GetComponent<Rigidbody>();
        
        if (ballRb != null)
        {
            ballRb.AddForce((fireRotation * Vector3.forward) * fireForce, ForceMode.Impulse);
        }
    }
}