using UnityEngine;

// Oculta un objeto de la interfaz (por ejemplo, el texto de controles) pasados unos segundos.
public class HideAfterDelay : MonoBehaviour
{
    [SerializeField, Min(0f)]
    private float _delaySeconds = 8f;

    private void Start()
    {
        Destroy(gameObject, _delaySeconds);
    }
}
