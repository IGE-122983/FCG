using UnityEngine.EventSystems;
using UnityEngine;
using UnityEngine.InputSystem;

public class CameraController : MonoBehaviour
{
    [Header("Camera Settings")]
    [SerializeField] private Transform target;
    [SerializeField] private float rotationSpeed = 5f;
    [SerializeField] private float zoomSpeed = 10f;
    [SerializeField] private float panSpeed = 0.5f;
    [SerializeField] private float minZoom = 5f;
    [SerializeField] private float maxZoom = 50f;

    private float distance;
    private float rotationX;
    private float rotationY;

    void Start()
    {
        if (target == null)
        {
            Debug.LogError("Camera target não atribuído!");
            enabled = false;
            return;
        }

        Vector3 direction = transform.position - target.position;

        distance = direction.magnitude;

        rotationX = Mathf.Atan2(
            direction.x, direction.z
        ) * Mathf.Rad2Deg;

        rotationY = Mathf.Asin(
            direction.y / distance
        ) * Mathf.Rad2Deg;

        UpdateCameraPosition();
    }

    void LateUpdate()
    {
         if (EventSystem.current != null &&
        EventSystem.current.IsPointerOverGameObject())
        return;

        if (Mouse.current == null)
            return;

        // Movimento do rato
        Vector2 mouseDelta = Mouse.current.delta.ReadValue();

        // Rotação com botão esquerdo
        if (Mouse.current.leftButton.isPressed)
        {
            rotationX += mouseDelta.x * rotationSpeed * Time.deltaTime;
            rotationY -= mouseDelta.y * rotationSpeed * Time.deltaTime;

            rotationY = Mathf.Clamp(rotationY, -80f, 80f);
        }

        // Zoom com a roda do rato
        float scroll = Mouse.current.scroll.ReadValue().y;

        distance -= scroll * zoomSpeed * Time.deltaTime;
        distance = Mathf.Clamp(distance, minZoom, maxZoom);

        /// Translação com botão direito
        if (Mouse.current.rightButton.isPressed)
        {
            Vector3 right = transform.right;
            Vector3 up = transform.up;

            Vector3 deslocacao =
                (right * mouseDelta.x + up * mouseDelta.y)
                * panSpeed;

            target.position += deslocacao;
        }
        UpdateCameraPosition();
    }

    private void UpdateCameraPosition()
    {
        Quaternion rotation = Quaternion.Euler(
            rotationY, rotationX, 0f
        );

        Vector3 offset = rotation * new Vector3(
            0f, 0f, -distance
        );

        transform.position = target.position + offset;
        transform.rotation = rotation;
    }
}
