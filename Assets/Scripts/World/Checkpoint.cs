using UnityEngine;

// Trigger de punto de control: al pasar, el jugador reaparecerá en la posición de este objeto.
[RequireComponent(typeof(Collider2D))]
public class Checkpoint : MonoBehaviour
{
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.TryGetComponent(out PlayerRespawn playerRespawn))
        {
            playerRespawn.SetRespawnPoint(transform.position);
        }
    }
}
