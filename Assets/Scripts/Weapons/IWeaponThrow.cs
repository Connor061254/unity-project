using Unity.Netcode;
using UnityEngine;

public interface IWeaponThrow 
{
     void ThrowAttack(NetworkObject thrower, Vector3 Velocity, Vector3 throwPosition);
}
