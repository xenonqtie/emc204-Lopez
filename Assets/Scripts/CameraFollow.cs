using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    [SerializeField] private Vector3 offset = new Vector3(0f, 4f, -8f);
    [SerializeField] private float followSpeed = 10f;
    [SerializeField] private float rotationSpeed = 8f;

    private Transform target;

    private void LateUpdate()
    {
        if (target == null)
        {
            CarThrust car = FindFirstObjectByType<CarThrust>();
            if (car != null) target = car.transform;
            return;
        }

        Vector3 desiredPosition = target.TransformPoint(offset);
        transform.position = Vector3.Lerp(transform.position, desiredPosition, followSpeed * Time.deltaTime);

        Quaternion desiredRotation = Quaternion.LookRotation(target.position - transform.position, Vector3.up);
        transform.rotation = Quaternion.Slerp(transform.rotation, desiredRotation, rotationSpeed * Time.deltaTime);
    }
}