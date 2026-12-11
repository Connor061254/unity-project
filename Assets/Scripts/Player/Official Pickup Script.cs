using UnityEngine;
using Unity.Netcode;
using Steamworks.Ugc;


public class OfficialPickupScript : NetworkBehaviour
{
    public Transform holdPosition;
    public float pickupRange = 2f;
    public float throwForce = 8f;
    public GameObject heldObject;
    private bool canPickup = true;

    public ItemData itemInfo;

    public float dropForce = 2f;
    public Camera mainCamera;

    public Animator animator;

    private InteractableItem currentTarget;
    public GameObject currentHeldObject;

    [SerializeField]private PlayerController playerController;

    void Start() { }

    void Update()
    {
        if(!IsOwner) return;
        
        if (Input.GetKeyDown(KeyCode.E) && canPickup)
        {
            AttemptToPickup();
        }
        else if (heldObject != null)
        {
            if (Input.GetKeyDown(KeyCode.Q))
            {
                Drop();
            }
        }
    }

    // THE VIRTUAL PARENT: This glues the item to your hand every single frame!
    void LateUpdate()
    {
        if(!IsOwner) return;

        if (heldObject != null && currentHeldObject != null)
        {
            var itemSettings = heldObject.GetComponent<ItemPickupPosition>();
            if (itemSettings != null)
            {
                heldObject.transform.position = holdPosition.position + holdPosition.TransformDirection(itemSettings.positionOffset);
                heldObject.transform.rotation = holdPosition.rotation * Quaternion.Euler(itemSettings.rotationOffset);
            }
            else
            {
                heldObject.transform.position = holdPosition.position;
                heldObject.transform.rotation = holdPosition.rotation;
            }
        }
    }

    void FixedUpdate()
    {
        Ray ray = mainCamera.ScreenPointToRay(new Vector3(Screen.width / 2f, Screen.height / 2f, 0));
        RaycastHit hit;
        if (Physics.Raycast(ray, out hit, pickupRange))
        {
            Debug.Log("Raycast hit object" + hit.collider.gameObject.name);
            var hitItem = hit.collider.GetComponentInParent<InteractableItem>();
           
           if (hitItem == null)
            {
                Debug.Log("Failed to find THe Interactable script");
            }
            else
            {
                Debug.Log("Success found the interactable script");
            }
            if(hitItem != null)
            {
                if(currentTarget != hitItem)
                {
                    if(currentTarget != null) currentTarget.HidePrompt();

                    currentTarget = hitItem;
                    if (currentTarget.transform.CompareTag("Chest"))
                    {
                        currentTarget.ShowOpenPrompt();
                    }
                    else
                    {
                        currentTarget.ShowPopUpPrompt();
                    }
                    
                }
            }
            else
            {
                if(currentTarget != null)
                {
                    currentTarget.HidePrompt();
                    currentTarget = null;
                }
            }
        }
        else
        {
            if(currentTarget != null)
            {
                currentTarget.HidePrompt();
                currentTarget = null;
            }
        }
    }

    void AttemptToPickup()
    {
        int layerMask = 1 << 6;
        layerMask = ~layerMask;
        Ray ray = mainCamera.ScreenPointToRay(new Vector3(Screen.width / 2f, Screen.height / 2f, 0));
        RaycastHit hit;
        
        if (Physics.Raycast(ray, out hit, pickupRange, layerMask))
        {
            if (hit.transform != null && hit.transform.CompareTag("PickUp"))
            {
                NetworkObject networkObject = hit.transform.GetComponentInParent<NetworkObject>();
                CannonWeapon weaponScript = hit.transform.GetComponent<CannonWeapon>();
                
                if (networkObject != null)
                {
                    heldObject = networkObject.gameObject;
                }

                if(heldObject.GetComponent<SpecialAbility>() != null)
                {
                    PassIdentity();
                }
                if(weaponScript != null)
                {
                    weaponScript.SetupWeaponOwner(GetComponent<KnockBack>());
                }

                if (heldObject != null)
                {
                   RequestPickUpServerRpc(networkObject.NetworkObjectId);
                }
            }
            if(hit.transform != null && hit.transform)

            if(hit.transform != null && hit.transform.CompareTag("Chest"))
            {
                hit.transform.GetComponent<Chest>().OpenChest();
            }
        }
    }

    [ServerRpc]   
    void RequestPickUpServerRpc(ulong itemId, ServerRpcParams rpcParams = default)
    {
        if(NetworkManager.Singleton.SpawnManager.SpawnedObjects.TryGetValue(itemId, out NetworkObject item))
        {

            if(item.OwnerClientId != NetworkManager.ServerClientId && item.OwnerClientId != rpcParams.Receive.SenderClientId)
            {
                return;
            }

            if(Vector3.Distance(gameObject.transform.position, item.transform.position) > pickupRange + 1f)
            {
                return;
            }

            var itemProp = item.GetComponent<ItemProperties>();
            var inventory = this.gameObject.GetComponent<InventoryManager>();

            if(itemProp != null && inventory != null)
            {
                bool wasPickedUp = inventory.AddItem(itemProp.referenceData);

                if (!wasPickedUp)
                {
                    Debug.Log("Inventory full");
                    return;
                }
            }
             Rigidbody[] allRbs = item.gameObject.GetComponentsInChildren<Rigidbody>();
                            foreach (Rigidbody r in allRbs)
                            {
                                r.isKinematic = true;
                                r.useGravity = false;
                            }

                            Collider[] allCols = item.gameObject.GetComponentsInChildren<Collider>();
                            foreach (Collider c in allCols)
                            {
                                c.enabled = false;
                            }

            item.ChangeOwnership(rpcParams.Receive.SenderClientId);
            PerformPickUpClientRpc(itemId);
        }
    }

    [ClientRpc]
    void PerformPickUpClientRpc(ulong itemId)
    {
        if(NetworkManager.Singleton.SpawnManager.SpawnedObjects.TryGetValue(itemId, out NetworkObject item))
        {
            heldObject = item.gameObject;

            if(currentHeldObject != null)
            {
                currentHeldObject.SetActive(false);
            }
            PerformPickup();
        }
    }

    void PerformPickup()
    {
        currentHeldObject = heldObject;

        ApplyWeaponBaseSpeedEffect(currentHeldObject);

        Rigidbody[] allRbs = heldObject.GetComponentsInChildren<Rigidbody>();
        foreach (Rigidbody r in allRbs)
        {
            r.isKinematic = true;
            r.useGravity = false;
        }

        Collider[] allCols = heldObject.GetComponentsInChildren<Collider>();
        foreach (Collider c in allCols)
        {
            c.enabled = false;
        }

        if(animator != null)
        {
            var identity = currentHeldObject.GetComponent<WeaponIdentity>();

            if(identity != null)
            {
                if (identity.weaponIdentity == weaponIdentity.mediumRock)
                {
                    Debug.Log("setting pose to hold position"); 
                    animator.SetBool("isHoldingMediumRock", true);
                } 
                else
                {
                    Debug.Log("animator is null");
                }
            }
           
        }
       
    }

    void Drop()
    {
        StartCoroutine(DropCooldown()); 
        
        if (heldObject.GetComponent<SpecialAbility>())
        {
            heldObject.GetComponent<SpecialAbility>().ReduceSpeed();
        }

        NetworkObject networkObject = heldObject.GetComponent<NetworkObject>();
        if(networkObject != null)
        {
            RequestDropServerRpc(networkObject.NetworkObjectId, mainCamera.transform.forward);
        }

       
    }

    [ServerRpc]
    void RequestDropServerRpc(ulong itemId, Vector3 dropDirection, ServerRpcParams rpcparams = default)
    {
        if(NetworkManager.Singleton.SpawnManager.SpawnedObjects.TryGetValue(itemId, out NetworkObject item))
        {
            var inventory = this.gameObject.GetComponent<InventoryManager>();
            
            var itemProp = heldObject.GetComponent<ItemProperties>();
            if (itemProp != null && inventory != null)
            {
                itemInfo = itemProp.referenceData;
                inventory.RemoveItem(itemInfo);
            } 
        
        if(item.OwnerClientId != rpcparams.Receive.SenderClientId) return;
            // Take ownership back for the Server
            item.RemoveOwnership();
            PerformDropClientRpc(itemId, dropDirection);
        }
    }

    [ClientRpc]
    void PerformDropClientRpc(ulong itemId, Vector3 dropDirection)
    {
        if(NetworkManager.Singleton.SpawnManager.SpawnedObjects.TryGetValue(itemId, out NetworkObject item))
        {
            GameObject droppedItem = item.gameObject;
            
            Rigidbody[] allRbs = droppedItem.GetComponentsInChildren<Rigidbody>();
            foreach (Rigidbody r in allRbs)
            {
                r.isKinematic = false;
                r.useGravity = true;
                r.AddForce(dropDirection * dropForce, ForceMode.VelocityChange);
            }
            
            Collider[] allCols = droppedItem.GetComponentsInChildren<Collider>();
            Debug.Log($"Found {allCols.Length} colliders on {droppedItem.name}");
            foreach (Collider c in allCols)
            {
                c.enabled = true;
                Debug.Log($"Successfully enabled: {c.gameObject.name}");

            }

            // Setting these to null instantly tells LateUpdate() to stop holding the item
            if(heldObject == droppedItem)
            {
                heldObject = null;
                currentHeldObject = null;
            }

            if(animator != null)
            {
                animator.SetBool("isHoldingMediumRock", false);
            }

            var playerController = GetComponent<PlayerController>();    
            playerController.baseWeaponSpeed = 0f;
        }
    }

    public void ClearHeldObjectOnClients(NetworkObjectReference itemRef)
    {
        NotiftyClientsOfThrowRpc(itemRef);
    }

    [Rpc(SendTo.ClientsAndHost)]
     private void NotiftyClientsOfThrowRpc(NetworkObjectReference itemRef)
    {
        if(itemRef.TryGet(out NetworkObject item))
        {
            foreach(var r in item.GetComponentsInChildren<Rigidbody>()) r.isKinematic = false;
            foreach(var c in item.GetComponentsInChildren<Collider>()) c.enabled = true;

            if (heldObject == item.gameObject)
            {
                heldObject = null;
                currentHeldObject = null;
            }
        }
    }

    public void PassIdentity()
    {
        playerController = this.GetComponent<PlayerController>();
        CharacterType identity = this.GetComponent<Identification>().type;

        if(heldObject != null && heldObject.GetComponent<SpecialAbility>() != null)
        {
            heldObject.GetComponent<SpecialAbility>().InitalizeRock(identity, playerController);
        }
    }

    System.Collections.IEnumerator DropCooldown()
    {
        canPickup = false;
        yield return new WaitForSeconds(0.5f); 
        canPickup = true;
    }

    public void ApplyWeaponBaseSpeedEffect(GameObject weapon)
    {
        weapon.TryGetComponent<WeaponIdentity>(out WeaponIdentity weaponType);

        var playerController = GetComponent<PlayerController>();

        if(weaponType != null)
        {
              switch (weaponType.weaponIdentity)
            {
                case weaponIdentity.smallRock:
                playerController.baseWeaponSpeed = 0f;
                break;

                case weaponIdentity.mediumRock:
                playerController.baseWeaponSpeed = -1f;
                break;

                case weaponIdentity.largeRock:
                playerController.baseWeaponSpeed = -2.5f;
                break;
            }
        }
    }
}