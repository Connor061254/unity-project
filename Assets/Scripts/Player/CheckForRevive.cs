using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
public class CheckForRevive : NetworkBehaviour
{
    public bool isReviving;
    private float reviveStartTime;

    private float reviveDuration = 5f;

    public LayerMask teamLayerMask;
    public Camera camera;

    public LayerMask targetLayerMask;

    private Animator animator;
    private PlayerController playerController;
    private OfficialPickupScript pickupScript;
    private HealthController currentTarget;
    public void OnRevive(InputAction.CallbackContext context)
    {
        if(!IsOwner)return;
        
        if (context.started)
        {
            TryStartRevive();
        }

        if (context.canceled)
        {
            StopRevive();
        }
    }

    void Awake()
    {
        animator = GetComponent<Animator>();
        playerController = GetComponent<PlayerController>();
        pickupScript = GetComponent<OfficialPickupScript>();
    } 

    public void Update()
    {
        if(!isReviving || !IsOwner) return;

        if(Time.time - reviveStartTime >= reviveDuration)
        {
            if(currentTarget != null)
            {
                currentTarget.Revive();
            }
            StopRevive();
        }
    }

    private void TryStartRevive()
    {
         Ray ray = camera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        if(Physics.Raycast(ray, out RaycastHit hit, 2f, targetLayerMask))
        {
            if(hit.transform.parent.gameObject.layer != teamLayerMask) return;
            
            var healthController = hit.transform.GetComponentInParent<HealthController>();

            if(healthController != null && healthController.isDowned == true)
            {
                reviveStartTime = Time.time;
                isReviving = true;
                currentTarget = healthController;
                
                if(animator != null) animator.SetBool("isReviving", true);
                if(playerController != null) playerController.enabled = false;
                if(pickupScript != null) pickupScript.enabled = false;
            }

           
        }
    }

    private void StopRevive()
    {
        if(!isReviving) return;

        isReviving = false;
        currentTarget = null;

        if(animator != null) animator.SetBool("isReviving", false);
        if(playerController != null) playerController.enabled = true;
        if(pickupScript != null) pickupScript.enabled = true;
    }
}
