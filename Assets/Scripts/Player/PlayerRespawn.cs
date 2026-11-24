using UnityEngine;

// Guarda el último punto de control del jugador y lo devuelve allí al caer o al pulsar R.
[RequireComponent(typeof(Rigidbody2D))]
public class PlayerRespawn : MonoBehaviour
{
    [SerializeField]
    [Tooltip("Tecla para volver al último punto de control.")]
    private KeyCode _respawnKey = KeyCode.R;

    private Rigidbody2D _rigidbody;
    private Vector2 _respawnPoint;

    private void Awake()
    {
        _rigidbody = GetComponent<Rigidbody2D>();
        _respawnPoint = transform.position;
    }

    private void Update()
    {
        if (Input.GetKeyDown(_respawnKey))
        {
            Respawn();
        }
    }

    public void SetRespawnPoint(Vector2 point)
    {
        _respawnPoint = point;
    }

    public void Respawn()
    {
        _rigidbody.linearVelocity = Vector2.zero;
        _rigidbody.position = _respawnPoint;
        transform.position = _respawnPoint;
    }
}
