using UnityEngine;

public class PlayerInput : MonoBehaviour, IMoveInput
{
    [SerializeField] private float jumpBufferTime = 0.15f;
    [HideInInspector] public bool IsMoving { get; private set; }
    private float lastJumpPressTime = float.NegativeInfinity;

    public Vector2 Move { get; private set; }

    private void Update()
    {
        Move = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
        IsMoving = Move != Vector2.zero;

        if (Input.GetButtonDown("Jump"))
            lastJumpPressTime = Time.time;
    }

    public bool ConsumeJump()
    {
        if (Time.time - lastJumpPressTime > jumpBufferTime) return false;
        lastJumpPressTime = float.NegativeInfinity;
        return true;
    }
    private void OnDisable()
    {
        Move = Vector2.zero;
        lastJumpPressTime = float.NegativeInfinity;
    }
}