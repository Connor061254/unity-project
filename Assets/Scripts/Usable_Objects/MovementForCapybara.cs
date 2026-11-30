using UnityEditor.Callbacks;
using UnityEngine;

public class MovementForCapybara : MonoBehaviour
{

    private bool movingForward;
    private bool movingBackward;
    private bool turningLeft;
    private bool turningRight;

    public float forwardSpeed;
    public float backwardSpeed;
    public float leftTurnSpeed;
    public float rightTurnSpeed;
    Rigidbody rb;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        rb = gameObject.GetComponent<Rigidbody>();
    }

    // Update is called once per frame
    void Update()
    {
        movingForward = Input.GetKey(KeyCode.W);
        movingBackward = Input.GetKey(KeyCode.S);
        turningLeft = Input.GetKey(KeyCode.A);
        turningRight = Input.GetKey(KeyCode.D);
    }

    void FixedUpdate()
    {
        if(movingForward) rb.AddForce(transform.forward * forwardSpeed, ForceMode.Force);
        if(movingBackward) rb.AddForce(-transform.forward * backwardSpeed, ForceMode.Force);
        if(turningLeft) rb.AddTorque(Vector3.up * leftTurnSpeed, ForceMode.VelocityChange);
        if(turningRight) rb.AddTorque(Vector3.up * rightTurnSpeed, ForceMode.VelocityChange);
    }
}
