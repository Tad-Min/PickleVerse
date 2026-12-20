// Mục đích tệp: nhận thao tác cảm ứng, hướng di chuyển và cử chỉ chọn kỹ thuật trên điện thoại.
// Nhóm chức năng: xử lý trận đấu cục bộ, bot, luyện tập, hướng dẫn và điều khiển. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using PickleVerse.Settings;

namespace PickleVerse.LocalMatch
{
    public struct MobileTouchLayout
    {
        public float unit;
        public Vector2 joystick, drive, dink, volley, run;
        /// <summary>Calculate the safe.</summary>
        public static MobileTouchLayout Calculate(Rect safe, float scale, bool leftHanded)
        {
            float u = Mathf.Min(safe.height / 390, safe.width / 700) * Mathf.Clamp(scale, .75f, 1.4f);
            // Even at maximum size, the entire cancel wave stays above the safe bottom edge.
            u = Mathf.Min(u, safe.height / 440, safe.width / 760);
            var r = new MobileTouchLayout { unit = u };
            r.joystick = new Vector2(safe.xMin + 98 * u, safe.yMin + 108 * u);
            r.drive = new Vector2(safe.xMax - 230 * u, safe.yMin + 126 * u);
            r.dink = new Vector2(safe.xMax - 242 * u, safe.yMin + 244 * u);
            r.volley = new Vector2(safe.xMax - 100 * u, safe.yMin + 320 * u);
            r.run = new Vector2(safe.xMax - 96 * u, safe.yMin + 108 * u);
            if (leftHanded)
            {
                r.joystick.x = safe.center.x * 2 - r.joystick.x;
                r.drive.x = safe.center.x * 2 - r.drive.x;
                r.dink.x = safe.center.x * 2 - r.dink.x;
                r.volley.x = safe.center.x * 2 - r.volley.x;
                r.run.x = safe.center.x * 2 - r.run.x;
            }
            return r;
        }
    }

    [DisallowMultipleComponent]
    public sealed class MobileTouchPad : MonoBehaviour
    {
        public readonly TouchShotGesture Gesture = new TouchShotGesture();
        public IMatchTouchShotReceiver Receiver { get; private set; }
        public TouchControl Joystick { get; private set; }
        public TouchControl Drive { get; private set; }
        public TouchControl Dink { get; private set; }
        public TouchControl Volley { get; private set; }
        public TouchControl Run { get; private set; }
        public Rect SafeRect { get; private set; }
        public float Unit { get; private set; } = 1;
        RectTransform root, waveRoot;
        TouchWaveGraphic wave;
        readonly TMP_Text[] waveLabels = new TMP_Text[4];
        readonly UnityEngine.UI.Image[] labelBackings = new UnityEngine.UI.Image[4];
        readonly TMP_Text[] comboHints = new TMP_Text[5];
        readonly CanvasGroup[] groups = new CanvasGroup[5];
        Canvas canvas;
        TouchControl activeControl;
        Vector2 pressPoint;
        int joyPointer = TouchShotGesture.NoPointer;
        int runPointer = TouchShotGesture.NoPointer;
        int screenWidth, screenHeight;
        Rect previousSafe, previousRoot;
        bool configured, serving, dirty = true;
        bool previousReady, previousServe;
        float previousAlpha = -1;

        /// <summary>Install the touch root.</summary>
        public static MobileTouchPad Install(GameObject touchRoot, IMatchTouchShotReceiver receiver)
        {
            if (!touchRoot)
                return null;
            var pad = touchRoot.GetComponent<MobileTouchPad>();
            if (!pad)
                pad = touchRoot.AddComponent<MobileTouchPad>();
            if (!pad.configured)
                pad.Configure(receiver);
            return pad;
        }
        /// <summary>Configure the receiver.</summary>
        void Configure(IMatchTouchShotReceiver receiver)
        {
            Receiver = receiver;
            root = (RectTransform)transform;
            canvas = GetComponentInParent<Canvas>(true);
            if (canvas && MobileRenderPolicy.Enabled)
            {
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.worldCamera = null;
            }
            var controls = GetComponentsInChildren<TouchControl>(true);
            foreach (var c in controls)
            {
                c.Input = receiver;
                if (c.joystick)
                    Joystick = c;
                else if (c.sprint)
                    Run = c;
                else if (c.shotMask == 1)
                    Drive = c;
                else if (c.shotMask == 2)
                    Dink = c;
                else if (c.shotMask == 4)
                    Volley = c;
                else c.gameObject.SetActive(false);
            }
            if (!Joystick || !Drive || !Dink || !Volley || !Run)
            {
                Debug.LogError("Touch pad needs a joystick, three technique controls and a run control.", this);
                return;
            }
            Prepare(Joystick, 0);
            Prepare(Drive, 1);
            Prepare(Dink, 2);
            Prepare(Volley, 3);
            Prepare(Run, 4);
            waveRoot = (RectTransform)root.Find("Swipe Waves");
            wave = waveRoot.GetComponent<TouchWaveGraphic>();
            wave.Initialize();
            for (int i = 0; i < 4; i++)
            {
                labelBackings[i] = waveRoot.Find("Direction " + (i + 1)).GetComponent<UnityEngine.UI.Image>();
                waveLabels[i] = labelBackings[i].GetComponentInChildren<TMP_Text>(true);
            }
            waveRoot.gameObject.SetActive(false);
            configured = true;
            dirty = true;
            Layout();
        }
        void Prepare(TouchControl control, int index)
        {
            control.Pad = this;
            control.modifier = false;
            control.gameObject.SetActive(true);
            control.transform.localScale = Vector3.one;
            groups[index] = control.GetComponent<CanvasGroup>();
            comboHints[index] = control.transform.Find("Hint Tape/Combo Hint")?.GetComponent<TMP_Text>();
        }
        /// <summary>Activate the mobile touch pad when Unity enables the component and update the changed.</summary>
        void OnEnable()
        {
            GameSettings.Changed += SettingsChanged;
            dirty = true;
        }
        /// <summary>Deactivate the mobile touch pad when Unity disables the component and update the changed.</summary>
        void OnDisable()
        {
            GameSettings.Changed -= SettingsChanged;
            CancelAll();
            StepAside(false);
        }
        /// <summary>Left-handed buttons lie under the pieces of the left edge, so those pieces move.</summary>
        void StepAside(bool away)
        {
            if (canvas)
                foreach (var piece in canvas.GetComponentsInChildren<TouchSidestep>(true))
                    piece.Step(away);
        }
        /// <summary>Handle application focus changes for the mobile touch pad.</summary>
        void OnApplicationFocus(bool focused)
        {
            if (!focused)
                CancelAll();
        }
        /// <summary>Handle application pause or resume for the mobile touch pad.</summary>
        void OnApplicationPause(bool paused)
        {
            if (paused)
                CancelAll();
        }
        /// <summary>Handle the settings changed event and update the dirty.</summary>
        void SettingsChanged()
        {
            CancelAll();
            dirty = true;
        }
        bool Blocked => SettingsOverlay.IsOpen || SettingsOverlay.Loading || SceneLoading.IsBlocking;
        /// <summary>Update the mobile touch pad once per rendered frame and refresh the opacity.</summary>
        void Update()
        {
            if (!configured)
                return;
            if (screenWidth != Screen.width || screenHeight != Screen.height || previousSafe != UiSafeArea.Area || previousRoot != root.rect)
                dirty = true;
            if (dirty)
                Layout();
            if (Blocked)
            {
                CancelAll();
                return;
            }
            if (Gesture.Active && (!Receiver.TouchShotsEnabled || serving != Receiver.TouchServing))
                CancelShot();
            float alpha = GameSettings.Current.touchOpacity;
            bool ready = Receiver.TouchShotsEnabled, serve = Receiver.TouchServing;
            if (alpha != previousAlpha || ready != previousReady || serve != previousServe)
            {
                previousAlpha = alpha;
                previousReady = ready;
                previousServe = serve;
                RefreshOpacity();
            }
        }
        /// <summary>Refresh the opacity for mobile touch pad.</summary>
        public void Layout(Rect? safeOverride = null)
        {
            if (!configured || root.rect.width <= 0 || Screen.width <= 0)
                return;
            CancelAll();
            dirty = false;
            screenWidth = Screen.width;
            screenHeight = Screen.height;
            previousSafe = UiSafeArea.Area;
            previousRoot = root.rect;
            Camera cam = canvas && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(root, UiSafeArea.Area.min, cam, out var min);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(root, UiSafeArea.Area.max, cam, out var max);
            SafeRect = safeOverride ?? UnityEngine.Rect.MinMaxRect(Mathf.Max(root.rect.xMin, min.x), Mathf.Max(root.rect.yMin, min.y), Mathf.Min(root.rect.xMax, max.x), Mathf.Min(root.rect.yMax, max.y));
            var settings = GameSettings.Current;
            var layout = MobileTouchLayout.Calculate(SafeRect, settings.touchScale, settings.leftHanded);
            Unit = layout.unit;
            var defaults = SettingsData.Defaults().touchPositions;
            layout.joystick = Customized(layout.joystick, 0, 78, settings, defaults);
            layout.drive = Customized(layout.drive, 1, 99, settings, defaults);
            layout.dink = Customized(layout.dink, 2, 99, settings, defaults);
            layout.volley = Customized(layout.volley, 3, 99, settings, defaults);
            layout.run = Customized(layout.run, 4, 56, settings, defaults);
            // Reject overlapping custom targets while retaining safe, responsive defaults.
            if (Vector2.Distance(layout.drive, layout.dink) < 100 * Unit || Vector2.Distance(layout.drive, layout.volley) < 100 * Unit || Vector2.Distance(layout.dink, layout.volley) < 94 * Unit ||
                Vector2.Distance(layout.joystick, layout.drive) < 160 * Unit || Vector2.Distance(layout.joystick, layout.dink) < 155 * Unit || Vector2.Distance(layout.joystick, layout.volley) < 155 * Unit ||
                Vector2.Distance(layout.run, layout.drive) < 110 * Unit || Vector2.Distance(layout.run, layout.dink) < 110 * Unit || Vector2.Distance(layout.run, layout.volley) < 110 * Unit || Vector2.Distance(layout.run, layout.joystick) < 160 * Unit)
                layout = MobileTouchLayout.Calculate(SafeRect, settings.touchScale, settings.leftHanded);
            Position(Joystick, layout.joystick, 146);
            Position(Drive, layout.drive, 84);
            Position(Dink, layout.dink, 84);
            Position(Volley, layout.volley, 84);
            Position(Run, layout.run, 112);
            if (isActiveAndEnabled)
                StepAside(settings.leftHanded);
            RefreshOpacity();
        }
        /// <summary>Return the customized for mobile touch pad.</summary>
        Vector2 Customized(Vector2 position, int index, float radius, SettingsData settings, Vector2[] defaults)
        {
            var offset = Vector2.Scale(settings.touchPositions[index] - defaults[index], SafeRect.size);
            if (settings.leftHanded)
                offset.x = -offset.x;
            position += offset;
            float r = radius * Unit;
            return new Vector2(Mathf.Clamp(position.x, SafeRect.xMin + r, SafeRect.xMax - r), Mathf.Clamp(position.y, SafeRect.yMin + r, SafeRect.yMax - r));
        }
        /// <summary>Position the control.</summary>
        void Position(TouchControl control, Vector2 position, float size)
        {
            var r = (RectTransform)control.transform;
            r.anchorMin = r.anchorMax = new Vector2(.5f, .5f);
            r.pivot = new Vector2(.5f, .5f);
            // Coordinates are in the root rect, whose pivot need not be centered.
            r.anchoredPosition = position - root.rect.center;
            r.sizeDelta = new Vector2(size, size);
            r.localScale = Vector3.one * Unit;
        }
        /// <summary>Return the point for mobile touch pad.</summary>
        Vector2 Point(PointerEventData e)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(root, e.position, e.pressEventCamera, out var p);
            return p;
        }
        /// <summary>Refresh the opacity for mobile touch pad.</summary>
        public void Down(TouchControl control, PointerEventData e)
        {
            if (!configured || Blocked)
                return;
            if (control.sprint)
            {
                if (runPointer != TouchShotGesture.NoPointer)
                    return;
                runPointer = e.pointerId;
                Receiver.TouchRun = true;
                RefreshOpacity();
                return;
            }
            if (control.joystick)
            {
                if (joyPointer != TouchShotGesture.NoPointer)
                    return;
                joyPointer = e.pointerId;
                Drag(control, e);
                return;
            }
            if (!Receiver.TouchShotsEnabled || (Receiver.TouchServing && control != Drive))
                return;
            if (!Gesture.Begin(e.pointerId, control.shotMask))
                return;
            activeControl = control;
            serving = Receiver.TouchServing;
            pressPoint = Point(e);
            ShowWave();
            RefreshOpacity();
        }
        /// <summary>Update the tracked pointer position and the touch movement gesture.</summary>
        public void Drag(TouchControl control, PointerEventData e)
        {
            if (Blocked)
            {
                CancelAll();
                return;
            }
            if (control.sprint)
                return;
            if (control.joystick)
            {
                if (joyPointer != e.pointerId)
                    return;
                var r = (RectTransform)control.transform;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(r, e.position, e.pressEventCamera, out var p);
                Vector2 value = (p - r.rect.center) / (r.rect.width * .32f);
                var s = GameSettings.Current;
                float length = value.magnitude;
                value = length <= s.deadzone ? Vector2.zero : value.normalized * Mathf.InverseLerp(s.deadzone, 1, length);
                Receiver.TouchMovement = Vector2.ClampMagnitude(value, 1);
                if (control.knob)
                    control.knob.anchoredPosition = Receiver.TouchMovement * (r.rect.width * .27f);
                return;
            }
            if (activeControl != control || Gesture.Pointer != e.pointerId)
                return;
            var before = Gesture.Direction;
            float progress = Gesture.Progress;
            Gesture.Move(e.pointerId, (Point(e) - pressPoint) / Unit, serving);
            if (before != Gesture.Direction || Mathf.Abs(progress - Gesture.Progress) > .015f)
                ShowWave();
        }
        /// <summary>Release the owned resource for mobile touch pad.</summary>
        public void Up(TouchControl control, PointerEventData e, bool cancelled = false)
        {
            if (control.sprint)
            {
                if (runPointer != e.pointerId)
                    return;
                runPointer = TouchShotGesture.NoPointer;
                Receiver.TouchRun = false;
                RefreshOpacity();
                return;
            }
            if (control.joystick)
            {
                if (joyPointer != e.pointerId)
                    return;
                joyPointer = TouchShotGesture.NoPointer;
                Receiver.TouchMovement = Vector2.zero;
                if (control.knob)
                    control.knob.anchoredPosition = Vector2.zero;
                return;
            }
            if (activeControl != control || Gesture.Pointer != e.pointerId)
                return;
            // Apply the final position even if the input module coalesced the last drag event.
            Drag(control, e);
            bool commit = Gesture.Release(e.pointerId, out int mask);
            bool valid = !cancelled && !Blocked && Receiver.TouchShotsEnabled && serving == Receiver.TouchServing;
            CancelShot();
            if (commit && valid)
                Receiver.CommitTouchShot(mask);
        }
        /// <summary>Show the wave.</summary>
        void ShowWave()
        {
            if (!activeControl)
                return;
            waveRoot.gameObject.SetActive(true);
            waveRoot.SetAsLastSibling();
            Vector2 center = ((RectTransform)activeControl.transform).anchoredPosition + root.rect.center;
            center.x = Mathf.Clamp(center.x, SafeRect.xMin + 145 * Unit, SafeRect.xMax - 145 * Unit);
            center.y = Mathf.Clamp(center.y, SafeRect.yMin + 118 * Unit, SafeRect.yMax - 118 * Unit);
            waveRoot.anchoredPosition = center - root.rect.center;
            waveRoot.localScale = Vector3.one * Unit;
            wave.Show(Gesture.Direction, Gesture.Progress, serving);
            waveLabels[0].text = Combo(Gesture.BaseMask);
            for (int i = 0; i < 4; i++)
            {
                bool selected = (int)Gesture.Direction == i + 1;
                float r = selected ? 66 + Gesture.Progress * 20 : i == 3 ? 78 : 64;
                Vector2 d = i == 0 ? Vector2.up : i == 1 ? Vector2.left : i == 2 ? Vector2.right : Vector2.down;
                labelBackings[i].rectTransform.anchoredPosition = d * (r + 18);
                labelBackings[i].color = selected ? ScreenUiTheme.Gold : ScreenUiTheme.Ink;
                waveLabels[i].fontSize = selected ? 17 : 15;
                waveLabels[i].color = selected ? ScreenUiTheme.Ink : ScreenUiTheme.Text;
                labelBackings[i].gameObject.SetActive(!(serving && i == 0));
            }
        }
        /// <summary>The shot an upward swipe adds to a button.</summary>
        static string Combo(int mask) => mask == 1 ? "SMASH" : mask == 2 ? "DROP" : "RESET";
        /// <summary>Refresh the opacity.</summary>
        void RefreshOpacity()
        {
            if (!configured)
                return;
            float alpha = GameSettings.Current.touchOpacity;
            bool ready = Receiver != null && Receiver.TouchShotsEnabled;
            bool serve = Receiver != null && Receiver.TouchServing;
            if (comboHints[1])
                comboHints[1].text = serve ? "GIAO BÓNG" : "↑ " + Combo(1);
            for (int i = 1; i < 4; i++)
                if (comboHints[i])
                    comboHints[i].transform.parent.gameObject.SetActive(!Gesture.Active || activeControl != (i == 1 ? Drive : i == 2 ? Dink : Volley));
            groups[0].alpha = alpha * .48f;
            groups[1].alpha = alpha * (!ready ? .45f : Gesture.Active && activeControl != Drive ? .24f : 1);
            groups[2].alpha = alpha * (!ready || serve ? .3f : Gesture.Active && activeControl != Dink ? .24f : 1);
            groups[3].alpha = alpha * (!ready || serve ? .3f : Gesture.Active && activeControl != Volley ? .24f : 1);
            groups[4].alpha = runPointer != TouchShotGesture.NoPointer ? 1 : alpha;
        }
        /// <summary>Cancel the shot.</summary>
        void CancelShot()
        {
            Gesture.Cancel();
            activeControl = null;
            if (waveRoot)
                waveRoot.gameObject.SetActive(false);
            RefreshOpacity();
        }
        /// <summary>Cancel the all.</summary>
        public void CancelAll()
        {
            CancelShot();
            joyPointer = runPointer = TouchShotGesture.NoPointer;
            if (Receiver != null)
            {
                Receiver.TouchMovement = Vector2.zero;
                Receiver.TouchRun = false;
                Receiver.TouchShotMask = 0;
            }
            if (Joystick && Joystick.knob)
                Joystick.knob.anchoredPosition = Vector2.zero;
            RefreshOpacity();
        }
        /// <summary>Check the hit condition for the control.</summary>
        public bool Hit(TouchControl control, Vector2 screenPoint, Camera eventCamera)
        {
            var r = (RectTransform)control.transform;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(r, screenPoint, eventCamera, out var p);
            // Circular, padded targets avoid the transparent square corners stealing other touches.
            return (p - r.rect.center).sqrMagnitude <= Mathf.Pow(r.rect.width * .54f, 2);
        }
    }
}
