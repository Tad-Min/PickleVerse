// Mục đích tệp: hiện mã xác thực thành sáu thẻ số, chữ gõ vào ô nhập ẩn bên trên.
// Nhóm chức năng: xây dựng giao diện, menu và điều hướng người chơi.
using TMPro;
using UnityEngine;

namespace PickleVerse.FrontEnd
{
    /// <summary>Six cards that show the code typed into the invisible field above them.</summary>
    public sealed class OtpCards : MonoBehaviour
    {
        public TMP_InputField field;
        public TMP_Text[] digits;
        [Tooltip("The line under the card that takes the next digit.")]
        public GameObject[] marks;
        string shown;
        bool typing;

        void OnEnable() => shown = null;
        void LateUpdate()
        {
            if (shown == field.text && typing == field.isFocused)
                return;
            shown = field.text;
            typing = field.isFocused;
            for (int i = 0; i < digits.Length; i++)
            {
                digits[i].text = i < shown.Length ? shown[i].ToString() : "";
                marks[i].SetActive(typing && i == Mathf.Min(shown.Length, digits.Length - 1));
            }
        }
    }
}
