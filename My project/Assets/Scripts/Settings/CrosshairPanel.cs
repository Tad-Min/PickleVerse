// Mục đích tệp: khung chỉnh tâm chuột (cỡ và màu dấu "+") trong trang Điều khiển của màn cài đặt.
// Nhóm chức năng: lưu và áp dụng cài đặt trải nghiệm, đồ họa, âm thanh và điều khiển.
using System;
using TMPro;
using UnityEngine;

namespace PickleVerse.Settings
{
    /// <summary>
    /// Size and colour of the "+" at the centre of the mouse aim. The controls are authored in the Settings scene; this binds them to the
    /// draft settings and draws the "+" on a patch of court at the size it has in the match.
    /// </summary>
    public sealed class CrosshairPanel : MonoBehaviour
    {
        public UnityEngine.UI.Slider size, hue, saturation, brightness;
        public TMP_Text sizeValue;
        // One-click colours in the order of Crosshair.Presets: the button's own image is the frame, swatchColors the colour inside it.
        public UnityEngine.UI.Button[] swatches;
        public UnityEngine.UI.Image[] swatchColors;
        public UnityEngine.UI.Image saturationTrack, brightnessTrack;
        // The preview: a square as large as the "+" quad of the match, with the coloured bars inside.
        public RectTransform cross;
        public UnityEngine.UI.Image[] bars;
        static readonly Color Frame = new Color(1, 1, 1, .16f);
        SettingsData draft;
        Action changed;

        /// <summary>Connect the controls; <paramref name="onChanged"/> runs after the player changes the draft.</summary>
        public void Bind(Action onChanged)
        {
            changed = onChanged;
            size.minValue = Crosshair.MinSize;
            size.maxValue = Crosshair.MaxSize;
            // steps of 5%
            size.onValueChanged.AddListener(v => Edit(d => d.crosshairSize = Mathf.Round(v * 20) / 20));
            hue.onValueChanged.AddListener(v => Edit(d => d.crosshairHue = v));
            saturation.onValueChanged.AddListener(v => Edit(d => d.crosshairSaturation = v));
            brightness.onValueChanged.AddListener(v => Edit(d => d.crosshairBrightness = v));
            for (int i = 0; i < swatches.Length; i++)
            {
                var preset = Crosshair.Presets[i];
                swatchColors[i].color = Color.HSVToRGB(preset.x, preset.y, preset.z);
                swatches[i].onClick.AddListener(() => Edit(d => Crosshair.SetColor(d, preset)));
            }
        }

        /// <summary>Show the draft settings.</summary>
        public void Refresh(SettingsData settings)
        {
            draft = settings;
            size.SetValueWithoutNotify(draft.crosshairSize);
            hue.SetValueWithoutNotify(draft.crosshairHue);
            saturation.SetValueWithoutNotify(draft.crosshairSaturation);
            brightness.SetValueWithoutNotify(draft.crosshairBrightness);
            sizeValue.text = (draft.crosshairSize * 100).ToString("0") + "%";
            int preset = Crosshair.PresetOf(draft);
            for (int i = 0; i < swatches.Length; i++)
                ((UnityEngine.UI.Image)swatches[i].targetGraphic).color = i == preset ? ScreenUiTheme.Gold : Frame;
            // each track ends in the colour its slider leads to
            saturationTrack.color = Color.HSVToRGB(draft.crosshairHue, 1, 1);
            brightnessTrack.color = Color.HSVToRGB(draft.crosshairHue, draft.crosshairSaturation, 1);
            var color = Crosshair.ColorOf(draft);
            foreach (var bar in bars)
                bar.color = color;
            Resize();
        }

        void OnEnable() => Resize();
        void OnRectTransformDimensionsChange() => Resize();

        /// <summary>Give the preview the size the "+" has on the screen.</summary>
        void Resize()
        {
            if (draft == null || !cross)
                return;
            var canvas = cross.GetComponentInParent<Canvas>(true);
            if (canvas)
                cross.sizeDelta = Vector2.one * (2 * Crosshair.HalfHeight(draft) * ((RectTransform)canvas.rootCanvas.transform).rect.height);
        }

        /// <summary>Change the draft and tell the settings screen.</summary>
        void Edit(Action<SettingsData> change)
        {
            if (draft == null)
                return;
            change(draft);
            changed?.Invoke();
        }
    }
}
