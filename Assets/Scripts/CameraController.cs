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
    private bool inicializado;

    void Start()
    {
        if (target == null)
        {
            Debug.LogError("Camera target não atribuído!");
            enabled = false;
            return;
        }

        SincronizarComTransformAtual();
        inicializado = true;
    }

    private void OnEnable()
    {
        // Ao voltar da câmara de perseguição da nave (tecla V), sincroniza ângulos/distância sem saltar
        if (inicializado && target != null)
            SincronizarComTransformAtual();
    }

    private void SincronizarComTransformAtual()
    {
        Vector3 direction = transform.position - target.position;
        distance = direction.magnitude;

        if (distance < 0.0001f)
        {
            distance = Mathf.Clamp(15f, minZoom, maxZoom);
            rotationX = 0f;
            rotationY = 0f;
        }
        else
        {
            // UpdateCameraPosition coloca a câmara em offset = Euler(rotationY, rotationX, 0) * (0, 0, -distance),
            // logo o vetor para o alvo é -direction; Atan2(-x, -z) evita o salto de 180° inicial.
            rotationX = Mathf.Atan2(-direction.x, -direction.z) * Mathf.Rad2Deg;
            rotationY = Mathf.Asin(Mathf.Clamp(direction.y / distance, -1f, 1f)) * Mathf.Rad2Deg;
            rotationY = Mathf.Clamp(rotationY, -80f, 80f);
            distance = Mathf.Clamp(distance, minZoom, maxZoom);
        }

        UpdateCameraPosition();
    }

    void LateUpdate()
    {
        if (EventSystem.current != null &&
            EventSystem.current.IsPointerOverGameObject())
            return;

        if (Mouse.current == null)
            return;

        // Movimento do rato em píxeis desde o último frame (já independente do framerate)
        Vector2 mouseDelta = Mouse.current.delta.ReadValue();

        // Rotação com botão esquerdo
        if (Mouse.current.leftButton.isPressed)
        {
            rotationX += mouseDelta.x * (rotationSpeed * 0.04f);
            rotationY -= mouseDelta.y * (rotationSpeed * 0.04f);

            rotationY = Mathf.Clamp(rotationY, -80f, 80f);
        }

        // Zoom com a roda do rato (independente do framerate; normaliza ±120 vs ±1 no Input System)
        float scroll = Mouse.current.scroll.ReadValue().y;
        if (Mathf.Abs(scroll) > 0.0001f)
        {
            float scrollNormalizado = Mathf.Abs(scroll) > 10f ? scroll / 120f : scroll;
            distance -= scrollNormalizado * (zoomSpeed * 0.15f);
            distance = Mathf.Clamp(distance, minZoom, maxZoom);
        }

        // Translação (pan) com botão direito, escalada pela distância ao alvo para não disparar
        if (Mouse.current.rightButton.isPressed)
        {
            Vector3 right = transform.right;
            Vector3 up = transform.up;

            float escalaPan = panSpeed * 0.002f * Mathf.Max(1f, distance);
            Vector3 deslocacao = (-right * mouseDelta.x - up * mouseDelta.y) * escalaPan;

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
