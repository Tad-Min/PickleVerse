// Mục đích tệp: đọc lệnh điều khiển và cập nhật chuyển động của người chơi.
// Nhóm chức năng: các thành phần dùng chung của game. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using UnityEngine;
using UnityEngine.InputSystem;
using Fusion;

public class PlayerController : MonoBehaviour
{
    [Tooltip("Player speed")]
    public float Speed = 1.0f;

    [Tooltip("Hit Box")]
    public Collider HitBox;

    private Rigidbody rb;

    /// <summary>Initialize the player controller when Unity loads the component and resolve its Unity component references.</summary>
    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        if (rb == null)
        {
            rb = gameObject.AddComponent<Rigidbody>();
            rb.constraints = RigidbodyConstraints.FreezeRotation;
        }
    }

    /// <summary>Advance the player controller on Unity's fixed timestep and resolve its Unity component references.</summary>
    private void FixedUpdate()
    {
        var keyboard = Keyboard.current;
        if (rb == null || keyboard == null)
            return;
        var networkObject = GetComponent<NetworkObject>();
        if (networkObject != null && networkObject.IsValid && !networkObject.HasStateAuthority)
            return;
        Vector2 moveInput = Vector2.zero;
        if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed)
            moveInput.y = 1.0f;
        if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed)
            moveInput.y = -1.0f;
        if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed)
            moveInput.x = 1.0f;
        if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed)
            moveInput.x = -1.0f;

        Vector3 direction = transform.forward * moveInput.y + transform.right * moveInput.x;
        direction = Vector3.ClampMagnitude(direction, 1f);
        Vector3 movement = direction * Speed * Time.fixedDeltaTime;
        rb.MovePosition(rb.position + movement);

    }
}
