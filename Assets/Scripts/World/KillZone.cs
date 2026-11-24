using UnityEngine;

// Trigger de agua o vacío: devuelve al jugador al último punto de control.
[RequireComponent(typeof(Collider2D))]
public class KillZone : MonoBehaviour
{
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.TryGetComponent(out PlayerRespawn playerRespawn))
        {
            playerRespawn.Respawn();
        }
    }
}
