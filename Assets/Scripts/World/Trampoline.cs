using UnityEngine;

// Flor trampolín: si el jugador cae encima, lo impulsa hacia arriba y la flor se hunde un instante.
[RequireComponent(typeof(Collider2D))]
public class Trampoline : MonoBehaviour
{
    private const float PixelsPerUnit = 16f;

    [SerializeField, Min(0f)]
    [Tooltip("Velocidad vertical que recibe el jugador. Con 21 sube unos 5,5 tiles.")]
    private float _bounceSpeed = 21f;

    [Header("Respuesta visual")]
    [SerializeField]
    [Tooltip("Dibujo de la flor que se hunde al rebotar.")]
    private Transform _flowerSprite;

    [SerializeField, Min(0f)]
    private float _dipPixels = 2f;

    [SerializeField, Min(0f)]
    private float _dipSeconds = 0.12f;

    private Collider2D _collider;
    private Vector3 _spriteRestPosition;
    private float _dipEndTime;

    private void Awake()
    {
        _collider = GetComponent<Collider2D>();

        if (_flowerSprite != null)
        {
            _spriteRestPosition = _flowerSprite.position;
        }
    }

    private void Update()
    {
        if (_flowerSprite == null)
        {
            return;
        }

        bool isDipping = Time.time < _dipEndTime;
        Vector3 dipOffset = isDipping ? Vector3.down * (_dipPixels / PixelsPerUnit) : Vector3.zero;
        _flowerSprite.position = _spriteRestPosition + dipOffset;
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (!collision.collider.TryGetComponent(out PlayerController player))
        {
            return;
        }

        // Solo rebota si llega desde arriba (los pies por encima de la superficie de la flor).
        bool isAbove = player.transform.position.y >= _collider.bounds.max.y - 0.2f;
        if (isAbove && player.VerticalSpeed <= 0.5f)
        {
            player.Bounce(_bounceSpeed);
            _dipEndTime = Time.time + _dipSeconds;
        }
    }
}
