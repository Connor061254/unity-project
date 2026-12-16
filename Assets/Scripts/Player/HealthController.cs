using System.Collections;
using System.Reflection;
using Unity.Netcode;
using Unity.VisualScripting;
using UnityEngine;

public class HealthController : NetworkBehaviour
{

    [SerializeField] private NetworkVariable<float> maxPlayerHealth = new NetworkVariable<float>(100);

    [SerializeField] private NetworkVariable<float> currentPlayerHealth = new NetworkVariable<float>(100);


    private GameObject myHealthBar;

    private Rigidbody[] ragdollRigidbodies;

    public Collider rootCollider;

    private Collider[] ragdollColliders;
    private HealthbarUI healthScript;
    private bool healthbarLookupErrorLogged;
    public GameObject hatPrefab;
    public bool isDowned;
    public float outwardForce = 3f;

    public float upwardForce = 5f;

    public Camera playerCamera;

    public Camera deathCamera;

    private Coroutine flashCorountine;
    public override void OnNetworkSpawn()
    {
        if (TryGetHealthbar())
        {
            myHealthBar = healthScript.gameObject; 
        }

        // This is the magic alarm clock! 
        // Anytime the server changes health, run the UpdateHealthUI function automatically.
        currentPlayerHealth.OnValueChanged += UpdateHealthAndCheckDeath;

        if (this.TryGetComponentInChildren<Animator>(out Animator animator))
        {
            animator.SetBool("isAlive", currentPlayerHealth.Value > 0);
        }

        // Only the server is allowed to set the starting values
        if (IsServer)
        {
            currentPlayerHealth.Value = maxPlayerHealth.Value;
        }
    }

    private void Awake()
    {
        ragdollRigidbodies = GetComponentsInChildren<Rigidbody>();

        ragdollColliders = GetComponentsInChildren<Collider>();

        SetRagdollState(false);
    }

    public void Update()
    {
        // testing
        if (Input.GetKey(KeyCode.Comma))
        {
            TakeDamage(100f);
        }
        if (Input.GetKey(KeyCode.Period))
        {
            GetComponent<Points>().points.Value++;
        }
        if (Input.GetKey(KeyCode.Tab))
        {
            Revive();
        }
    }

    public override void OnNetworkDespawn()
    {
        // Always unsubscribe when destroyed to prevent memory leaks
        currentPlayerHealth.OnValueChanged -= UpdateHealthAndCheckDeath; 
    }

    // This runs automatically whenever currentPlayerHealth.Value changes!
    private void UpdateHealthAndCheckDeath(float previousValue, float newValue)
    {
        if (TryGetHealthbar())
        {
            healthScript.SetHealth(newValue);
        }

        Debug.Log($"[HealthController] Health changed from {previousValue} to {newValue}");

        if (this.TryGetComponentInChildren<Animator>(out Animator animator))
        {
            animator.SetBool("isAlive", newValue > 0);
        }

        // If health hits 0, trigger the local death visuals
        if (newValue <= 0 && previousValue > 0)
        {
            if(TryGetComponent<PlayerController>(out PlayerController playerController) && TryGetComponent<CharacterController>(out CharacterController characterController) && TryGetComponent<OfficialPickupScript>(out OfficialPickupScript officialPickupScript))
            {
                playerController.enabled = false;
                characterController.enabled = false;
                officialPickupScript.enabled = false;
            }

            if(this.TryGetComponentInChildren<Look>(out Look look))
            {
                look.enabled = false;
            }

            if(this.TryGetComponentInChildren<CameraBob>(out CameraBob cameraBob))
            {
                cameraBob.enabled = false;
            }

            if(this.TryGetComponentInChildren<Rigidbody>(out Rigidbody rigidbody) && this.TryGetComponentInChildren<BoxCollider>(out  BoxCollider collider))
            {
                rigidbody.isKinematic = false;
                rigidbody.useGravity = true;

                collider.enabled = true;
            }

            if(playerCamera != null) playerCamera.enabled = false;

            if(deathCamera != null)
            {
                deathCamera.gameObject.SetActive(true);
                Debug.Log("death camera gameobject was turned on");
            }
            else
            {
                Debug.Log("death camera is null");
            }

            isDowned = true;

           // StartCoroutine(Respawn());
        }
    }

    private bool TryGetHealthbar()
    {
        if (healthScript == null || healthScript.myCanvasSlider == null)
        {
            healthScript = FindAnyObjectByType<HealthbarUI>(FindObjectsInactive.Include);

            if (healthScript != null && healthScript.myCanvasSlider != null)
            {
                healthScript.SetMaxHealth(maxPlayerHealth.Value);
                healthScript.SetHealth(currentPlayerHealth.Value);
            }
        }

        if (healthScript != null && healthScript.myCanvasSlider != null)
        {
            healthbarLookupErrorLogged = false;
            return true;
        }

        if (!healthbarLookupErrorLogged)
        {
            Debug.LogError("[HealthController] Could not find a HealthbarUI with an assigned Slider in the active scene.", this);
            healthbarLookupErrorLogged = true;
        }

        return false;
    }

    public void Revive()
    {
        if(currentPlayerHealth.Value > 0) return;

        if(this.TryGetComponentInChildren<Animator>(out Animator animator))
        {
            animator.enabled = true;
            animator.SetBool("isAlive", true);
        }
       
        if(TryGetComponent<PlayerController>(out PlayerController playerController) && TryGetComponent<CharacterController>(out CharacterController characterController))
        {
            playerController.enabled = true;
            characterController.enabled = true;
        }

        if(this.TryGetComponentInChildren<Look>(out Look look))
        {
            look.enabled = true;
        }

        if(this.TryGetComponentInChildren<CameraBob>(out CameraBob cameraBob))
        {
            cameraBob.enabled = true;   
        }

        if(this.TryGetComponentInChildren<Rigidbody>(out Rigidbody rigidbody) && this.TryGetComponentInChildren<BoxCollider>(out  BoxCollider collider))
        {
            rigidbody.isKinematic = true;
            rigidbody.useGravity = false;

            collider.enabled = false;
        }

        if(this.TryGetComponentInChildren<ResyncMesh>(out ResyncMesh mesh) && TryGetComponent<CharacterController>(out CharacterController controller))
        {
            mesh.AlignMeshToController(controller.transform.position);
        }

        if(playerCamera != null) playerCamera.enabled = true;

        if(deathCamera != null) deathCamera.gameObject.SetActive(false);

        currentPlayerHealth.Value = 100f;

        isDowned = false;
    }

    public void TakeDamage(float damageAmount) 
    {
        // All the client does is ask the server to handle the math
        RequestHealthTakeDamageRpc(damageAmount);

        this.TryGetComponentInChildren<CameraBob>(out CameraBob cameraBob);

        if(cameraBob != null)
        {
            cameraBob.TriggerDamageKick();
        }
    }

    [Rpc(SendTo.Server)]
    private void RequestHealthTakeDamageRpc(float damageAmount)
    {
        currentPlayerHealth.Value -= damageAmount;

        DamageEffectRpc();

        if (currentPlayerHealth.Value <= 0)
        {
            Points getPoints = GetComponent<Points>();
            int hatsToDrop = getPoints.points.Value;

            if (hatsToDrop > 0)
            {
                DropHatsServerSide(transform.position, hatsToDrop);
            }
            else
            {
                Debug.Log("no points");
            }

            getPoints.RemovePoints();
        }
    }

    [Rpc(SendTo.ClientsAndHost)]
    private void DamageEffectRpc()
    {
        if(!IsOwner) return;

        if(flashCorountine != null)
        {
            StopCoroutine(flashCorountine);
        }

        flashCorountine = StartCoroutine(FlashRed());
    }

    // Notice there's no RPC tag here, because we only call this from inside the damage RPC (which is already on the server)
    private void DropHatsServerSide(Vector3 dropPosition, int amountOfHats)
    {
        Debug.Log("hat drop called");
        for (int i = 0; i < amountOfHats; i++)
        {
            Debug.Log("enough points");
            Vector3 randomOffset = new Vector3(
                Random.Range(-1f, 1f),
                1f,
                Random.Range(-1f, 1f)
            );

            float randomX = Random.Range(-1f,1f);
            float randomZ = Random.Range(-1f,1f);
            Vector3 sproutDirection = new Vector3(randomX * outwardForce, upwardForce, randomZ * outwardForce);

            GameObject spawnedhat = Instantiate(hatPrefab, dropPosition + randomOffset, Quaternion.identity);
            spawnedhat.GetComponent<NetworkObject>().Spawn();

            spawnedhat.GetComponent<Rigidbody>().AddForce(sproutDirection, ForceMode.Impulse);
        }
    }
    
    private IEnumerator Respawn()
    {
        yield return new WaitForSeconds(5f);

        GetComponent<Collider>().enabled = true;
        GetComponent<MeshRenderer>().enabled = true;

        if(TryGetComponent<PlayerController>(out PlayerController component) && TryGetComponent<Look>(out Look lComponent))
        {
            component.enabled = true;
            lComponent.enabled = true;
        }

        if (IsServer)
        {
             currentPlayerHealth.Value = 100f;
        }
       
    }

    private void SetRagdollState(bool isRagdollActive)
    {
        foreach (Rigidbody r in ragdollRigidbodies)
        {
           r.isKinematic = !isRagdollActive;
           r.useGravity = isRagdollActive;
        }

        foreach (Collider c in ragdollColliders)
        {
            if(c == rootCollider) continue;

            c.enabled = isRagdollActive;
        }
    }

    private IEnumerator FlashRed()
    {
         var meshRenderer = GetComponentInChildren<SkinnedMeshRenderer>();
        
        if(!meshRenderer) yield break;

        var dmgEffectMaterial = meshRenderer.materials[1];
        dmgEffectMaterial.SetFloat("_color_strength", 0.45f);

        yield return new WaitForSeconds(0.3f);

        dmgEffectMaterial.SetFloat("_color_strength", 0f);
        flashCorountine = null;
    }
}
