using Mono.CSharp;
using Unity.Netcode;
using UnityEngine;


public class RockWeapon : NetworkBehaviour, IWeapon, IWeaponThrow
{

    private float nextAttackTime = 0f;

    private float range = 2f;

    public NetworkObject lastOwner;

    private ItemData itemInfo;


    private float throwForce = 4;

    public float attackCooldown = 2f;

    public AnimationCurve damageCurve;

    public float minimumEffectiveDistance = 3f;

    public float thrownDistanceReducer = 0.4f;

    public float spinStrength = 2f;

    private Vector3 myThrowPosition;


    public void Attack(GameObject attacker)
    {
         float delay = 1f;
        Vector3 attackPoint = transform.position + (transform.forward * range);
        Collider[] hitColliders = Physics.OverlapSphere(attackPoint, 1f);
        nextAttackTime = UnityEngine.Time.time + delay;

        var enemiesHitThisSwing = new System.Collections.Generic.List<HealthController>();

        

        foreach (Collider hit in hitColliders)
        {
            Debug.Log("I hit: " + hit.name + " on object: " + hit.transform.root.name);
            var enemy = hit.GetComponentInParent<HealthController>();
            float damage = GetComponent<DamageDealer>().damageNumber;

            if (enemy != null)
            {
                if (!enemiesHitThisSwing.Contains(enemy))
                {
                    if(GetComponent<SpecialAbility>() != null && attacker.GetComponent<Identification>().type == CharacterType.CutlassKate)
                    {
                        enemy.GetComponent<EffectsManager>().StartBleed();
                    }
                    else
                    {
                        enemy.TakeDamage(damage);
                    }
                    
                    

                    enemiesHitThisSwing.Add(enemy);
                }
            
            }
        }
    }

    public void ThrowAttack(NetworkObject thrower, Vector3 Velocity, Vector3 throwPosition)
    {   
        PerformThrowRpc(thrower, Velocity, throwPosition);
    }

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
    private void PerformThrowRpc(NetworkObjectReference thrower, Vector3 Velocity, Vector3 throwPosition)
    {
        if(thrower.TryGet(out NetworkObject throwerObj))
        {
            var inventory = throwerObj.GetComponent<InventoryManager>();
            var itemProp = this.gameObject.GetComponent<ItemProperties>();
            var pickupScript = throwerObj.GetComponent<OfficialPickupScript>();
            var playerController = throwerObj.GetComponent<PlayerController>();
            var animator = throwerObj.GetComponentInChildren<Animator>();

            myThrowPosition = throwPosition;

            pickupScript.currentHeldObject = null;

            itemInfo = itemProp.referenceData;

            inventory.RemoveItem(itemInfo);
        
            lastOwner = throwerObj;

            //float baseThrowForce = 15f;

            //float finalThrowForce = powerMultiplier * baseThrowForce;

            var rb = GetComponent<Rigidbody>();

            this.NetworkObject.TryRemoveParent();

            if(this.gameObject.TryGetComponentInChildren<Collider>(out var rockCollider)) rockCollider.enabled = true;
       
            rb.useGravity = true;
            rb.isKinematic = false;
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;


            //Vector3 throwDirection = (targetPoint - transform.position).normalized;

           // throwDirection += Vector3.up * 0.3f;

            //throwDirection.Normalize();

            //rb.AddForce(throwDirection * finalThrowForce, ForceMode.Impulse);

            transform.position = myThrowPosition;

            rb.linearVelocity = Velocity;

            Vector3 randomDirection = Random.insideUnitSphere;

            rb.AddTorque(randomDirection * spinStrength, ForceMode.Impulse);    

            pickupScript.ClearHeldObjectOnClients(this.NetworkObject);

            if (GetComponent<SpecialAbility>() != null && throwerObj.GetComponent<Identification>().type == CharacterType.BeanstalkBill)
        {
            StartCoroutine(GetComponent<SpecialAbility>().SplitShotTimer());
        }
            playerController.baseWeaponSpeed = 0f;

            if(animator != null)
            {
                animator.SetBool("isHoldingMediumRock", false);
            }
        }

    }

    void OnCollisionEnter(Collision collision)
    {
        if(!lastOwner || collision.gameObject == lastOwner.gameObject) return;

        HealthController targetHealth = collision.gameObject.GetComponent<HealthController>();

        if(targetHealth != null)
        {
            float damage = GetComponent<DamageDealer>().damageNumber;
            float speed = this.gameObject.GetComponent<Rigidbody>().linearVelocity.magnitude;

            float curveMultiplier = damageCurve.Evaluate(speed);
            float thrownDamage = curveMultiplier * damage;

            float distanceTraveled = Vector3.Distance(myThrowPosition, transform.position);

            if(distanceTraveled < minimumEffectiveDistance)
            {
                thrownDamage = thrownDamage * thrownDistanceReducer;
            }

            Debug.Log("Speed: " + speed + " | Multiplier: " + curveMultiplier + " | Damage: " + thrownDamage);

            if (lastOwner.gameObject.GetComponent<Identification>().type == CharacterType.CutlassKate)
            {
                collision.gameObject.GetComponent<EffectsManager>().StartBleed();
            }
            else
            {
                targetHealth.TakeDamage(thrownDamage);
            }
        }
        

        lastOwner = null;
    }

    public void SetThrowPosition(Vector3 position)
    {
        myThrowPosition = position;
    }
}
