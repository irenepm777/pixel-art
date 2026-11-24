using UnityEngine;
using UnityEngine.SceneManagement;

// Meta del nivel (la glorieta): al llegar, muestra el mensaje final y R reinicia la partida.
[RequireComponent(typeof(Collider2D))]
public class Goal : MonoBehaviour
{
    [SerializeField]
    [Tooltip("Objeto de la interfaz que se activa al llegar a la meta.")]
    private GameObject _goalMessage;

    [SerializeField]
    [Tooltip("Tecla para volver a empezar una vez alcanzada la meta.")]
    private KeyCode _restartKey = KeyCode.R;

    private bool _isReached;

    private void Awake()
    {
        if (_goalMessage != null)
        {
            _goalMessage.SetActive(false);
        }
    }

    private void Update()
    {
        if (_isReached && Input.GetKeyDown(_restartKey))
        {
            RestartLevel();
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        bool isPlayer = other.GetComponent<PlayerController>() != null;
        if (!isPlayer)
        {
            return;
        }

        _isReached = true;

        if (_goalMessage != null)
        {
            _goalMessage.SetActive(true);
        }
    }

    // Recargar la escena deja todo como al principio: jugador, puntos de control y mensajes.
    private void RestartLevel()
    {
        Scene currentScene = SceneManager.GetActiveScene();
        SceneManager.LoadScene(currentScene.buildIndex);
    }
}