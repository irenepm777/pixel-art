using UnityEngine;

// Cámara que sigue al jugador con suavidad sin salirse de los límites del nivel.
// Se ejecuta antes que Parallax para que los fondos usen la posición ya actualizada.
[DefaultExecutionOrder(-50)]
[RequireComponent(typeof(Camera))]
public class CameraFollow : MonoBehaviour
{
    private const float PixelsPerUnit = 16f;

    [SerializeField]
    private Transform _target;

    [SerializeField]
    [Tooltip("Desplazamiento respecto al jugador (un poco por encima para ver lo que viene).")]
    private Vector2 _offset = new Vector2(0f, 1.5f);

    [SerializeField, Min(0f)]
    private float _smoothTime = 0.15f;

    [SerializeField]
    [Tooltip("Límites del nivel en unidades: la cámara nunca enseña lo que hay fuera.")]
    private Rect _levelBounds = new Rect(0f, 0f, 60f, 25f);

    private Camera _camera;
    private Vector3 _smoothPosition;
    private Vector3 _velocity;

    private void Awake()
    {
        _camera = GetComponent<Camera>();
        _smoothPosition = transform.position;
    }

    private void LateUpdate()
    {
        if (_target == null)
        {
            return;
        }

        Vector3 desiredPosition = ClampToLevel(_target.position + (Vector3)_offset);
        _smoothPosition = Vector3.SmoothDamp(_smoothPosition, desiredPosition, ref _velocity, _smoothTime);

        // Redondeo a píxeles enteros para que el pixel art no tiemble.
        Vector3 pixelPosition = _smoothPosition;
        pixelPosition.x = Mathf.Round(pixelPosition.x * PixelsPerUnit) / PixelsPerUnit;
        pixelPosition.y = Mathf.Round(pixelPosition.y * PixelsPerUnit) / PixelsPerUnit;
        pixelPosition.z = transform.position.z;
        transform.position = pixelPosition;
    }

    private Vector3 ClampToLevel(Vector3 position)
    {
        float halfHeight = _camera.orthographicSize;
        float halfWidth = halfHeight * _camera.aspect;

        position.x = Mathf.Clamp(position.x, _levelBounds.xMin + halfWidth, _levelBounds.xMax - halfWidth);
        position.y = Mathf.Clamp(position.y, _levelBounds.yMin + halfHeight, _levelBounds.yMax - halfHeight);
        return position;
    }
}
