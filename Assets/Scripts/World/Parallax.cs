using UnityEngine;

// Desplaza un plano de fondo una fracción del movimiento de la cámara.
// Factor 0: se mueve con el mundo. Factor 0,5: va a la mitad de velocidad y parece más lejano.
// Se ejecuta después de CameraFollow para leer ya la posición final de la cámara en cada fotograma.
[DefaultExecutionOrder(50)]
public class Parallax : MonoBehaviour
{
    private const float PixelsPerUnit = 16f;

    [SerializeField, Range(0f, 1f)]
    private float _factor = 0.5f;

    [SerializeField]
    [Tooltip("Posición de cámara en la que el plano está en su sitio original (centro del nivel).")]
    private Vector2 _referencePoint = new Vector2(30f, 12.5f);

    [SerializeField]
    private Transform _cameraTransform;

    private Vector3 _startPosition;

    private void Start()
    {
        _startPosition = transform.position;

        if (_cameraTransform == null && Camera.main != null)
        {
            _cameraTransform = Camera.main.transform;
        }
    }

    private void LateUpdate()
    {
        if (_cameraTransform == null)
        {
            return;
        }

        Vector2 cameraOffset = (Vector2)_cameraTransform.position - _referencePoint;
        Vector3 newPosition = _startPosition + (Vector3)(cameraOffset * _factor);

        // Redondeo a píxeles enteros para que el pixel art no tiemble.
        newPosition.x = Mathf.Round(newPosition.x * PixelsPerUnit) / PixelsPerUnit;
        newPosition.y = Mathf.Round(newPosition.y * PixelsPerUnit) / PixelsPerUnit;
        transform.position = newPosition;
    }
}
