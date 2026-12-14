
using UnityEngine;

public class PlayerController : MonoBehaviour
{
    [Header("Movement")]
    public float moveSpeed = 7f;

    public Atom myAtom;

    private Camera mainCamera;

    private Plane groundPlane =
        new Plane(Vector3.up, Vector3.zero);

    void Awake()
    {
        mainCamera = Camera.main;

        if (myAtom == null)
            myAtom = GetComponent<Atom>();
    }

    void Update()
    {
        if (myAtom == null || myAtom.ballCount <= 0)
            return;

        HandleMovement();
    }

    void HandleMovement()
    {
        if (mainCamera == null)
            return;

        if (!Input.GetMouseButton(0))
            return;

        Ray ray = mainCamera.ScreenPointToRay(
            Input.mousePosition
        );

        if (groundPlane.Raycast(ray, out float distance))
        {
            Vector3 targetPoint = ray.GetPoint(distance);

            transform.position = Vector3.MoveTowards(
                transform.position,
                targetPoint,
                moveSpeed * Time.deltaTime
            );

            Vector3 lookDir =
                targetPoint - transform.position;

            lookDir.y = 0;

            if (lookDir != Vector3.zero)
            {
                transform.rotation =
                    Quaternion.LookRotation(lookDir);
            }
        }
    }
}
