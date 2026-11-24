using UnityEngine;

// Pasa al Animator el estado del jugador para que elija la animación (quieta, correr, saltar o caer).
[RequireComponent(typeof(Animator), typeof(PlayerController))]
public class PlayerAnimation : MonoBehaviour
{
    private static readonly int SpeedHash = Animator.StringToHash("Speed");
    private static readonly int IsGroundedHash = Animator.StringToHash("IsGrounded");
    private static readonly int VerticalSpeedHash = Animator.StringToHash("VerticalSpeed");

    private Animator _animator;
    private PlayerController _player;

    private void Awake()
    {
        _animator = GetComponent<Animator>();
        _player = GetComponent<PlayerController>();
    }

    private void Update()
    {
        _animator.SetFloat(SpeedHash, Mathf.Abs(_player.HorizontalSpeed));
        _animator.SetBool(IsGroundedHash, _player.IsGrounded);
        _animator.SetFloat(VerticalSpeedHash, _player.VerticalSpeed);
    }
}
