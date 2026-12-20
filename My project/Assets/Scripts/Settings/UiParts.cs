// Mục đích tệp: tra cứu các mảnh đã đặt tên trong một bảng hoặc một hàng dựng sẵn.
// Nhóm chức năng: nối dữ liệu với giao diện dựng trong Unity Editor; không tạo mảnh giao diện nào.
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace PickleVerse.Settings
{
    /// <summary>
    /// The named pieces of an authored panel or list row. Code asks for "Title" or "Claim" and fills it in;
    /// the look and the position stay in the prefab. A nested UiParts keeps its own names.
    /// </summary>
    public sealed class UiParts : MonoBehaviour
    {
        Dictionary<string, Transform> parts;

        /// <summary>The piece with this name, or null.</summary>
        public Transform Find(string key)
        {
            if (parts == null)
            {
                parts = new Dictionary<string, Transform>();
                Collect(transform);
            }
            return parts.TryGetValue(key, out var part) ? part : null;
        }
        void Collect(Transform parent)
        {
            foreach (Transform child in parent)
            {
                if (!parts.ContainsKey(child.name))
                    parts.Add(child.name, child);
                if (!child.GetComponent<UiParts>())
                    Collect(child);
            }
        }
        /// <summary>The component on a piece. A missing piece is an authoring mistake, so it is reported by name.</summary>
        public T Get<T>(string key) where T : Component
        {
            var part = Find(key);
            var found = part ? part.GetComponent<T>() : null;
            if (!found)
                throw new MissingReferenceException($"{name}: no {typeof(T).Name} named \"{key}\".");
            return found;
        }
        public UiParts Part(string key) => Get<UiParts>(key);
        public TMP_Text Label(string key) => Get<TMP_Text>(key);
        public Image Picture(string key) => Get<Image>(key);
        public Button Press(string key) => Get<Button>(key);

        public void Text(string key, string value) => Label(key).text = value;
        public void Text(string key, string value, Color color)
        {
            var label = Label(key);
            label.text = value;
            label.color = color;
        }
        public void Show(string key, bool visible)
        {
            var part = Find(key);
            if (!part)
                throw new MissingReferenceException($"{name}: no piece named \"{key}\".");
            if (part.gameObject.activeSelf == visible)
                return;
            part.gameObject.SetActive(visible);
            // Turning to another page sounds like a card even when nothing on the page moves.
            if (visible && (key.EndsWith(" Page", System.StringComparison.Ordinal) || key.StartsWith("Page ", System.StringComparison.Ordinal)))
                UiCues.Appear(part);
        }
        /// <summary>Length of a bar, from 0 to 1. The piece is the coloured part inside its groove.</summary>
        public void Fill(string key, float amount)
        {
            var bar = (RectTransform)Find(key);
            bar.anchorMax = new Vector2(Mathf.Clamp01(amount), bar.anchorMax.y);
            // A sliver narrower than its own margin would turn inside out.
            bar.gameObject.SetActive(amount > .02f);
        }
        /// <summary>Give a button its command; a reused row drops the command it had before.</summary>
        public Button Click(string key, UnityAction command)
        {
            var button = Press(key);
            button.onClick.RemoveAllListeners();
            if (command != null)
                button.onClick.AddListener(command);
            return button;
        }
    }

    /// <summary>A list drawn from one authored row. The row itself stays hidden in the prefab and is copied as often as needed.</summary>
    public sealed class UiRows
    {
        readonly UiParts template;
        readonly List<UiParts> rows = new List<UiParts>();
        public int Count { get; private set; }

        public UiRows(UiParts template)
        {
            this.template = template;
            template.gameObject.SetActive(false);
        }
        public UiParts this[int index] => rows[index];

        /// <summary>Show the next row, below every row already in the list.</summary>
        public UiParts Add(string name = null)
        {
            if (Count == rows.Count)
                rows.Add(Object.Instantiate(template, template.transform.parent, false));
            var row = rows[Count++];
            row.name = name ?? template.name + " " + Count;
            row.transform.SetAsLastSibling();
            row.gameObject.SetActive(true);
            return row;
        }
        public void Clear()
        {
            for (int i = 0; i < Count; i++)
                rows[i].gameObject.SetActive(false);
            Count = 0;
        }
    }
}
