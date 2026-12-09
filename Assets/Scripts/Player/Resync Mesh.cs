using Unity.Mathematics;
using UnityEngine;

public class ResyncMesh : MonoBehaviour
{
    public void AlignMeshToController(Vector3 controllerPosition)
    {
        this.transform.position = controllerPosition;
    }
}
