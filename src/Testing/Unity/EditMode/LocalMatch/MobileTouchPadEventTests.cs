using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;

namespace PickleVerse.LocalMatch.Tests
{
    public sealed class MobileTouchPadEventTests
    {
        sealed class Receiver : IMatchTouchShotReceiver
        {
            public int TouchShotMask {get;set;}
            public Vector2 TouchMovement {get;set;}
            public bool TouchRun {get;set;}
            public bool TouchShotsEnabled {get;set;}=true;
            public bool TouchServing {get;set;}
            public int count,mask;
            /// <summary>Commit the touch shot.</summary>
            public void CommitTouchShot(int value){mask=value;count++;}
        }
        GameObject canvasObject,eventObject;
        Receiver receiver;
        MobileTouchPad pad;
        /// <summary>Prepare the scene objects and state for the mobile touch pad event test fixture.</summary>
        [SetUp] public void Create()
        {
            eventObject=new GameObject("Touch test event system",typeof(EventSystem));
            canvasObject=new GameObject("Touch test canvas",typeof(Canvas),typeof(UnityEngine.UI.GraphicRaycaster));
            canvasObject.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;
            var root=new GameObject("TouchControls",typeof(RectTransform));root.transform.SetParent(canvasObject.transform,false);
            var r=(RectTransform)root.transform;r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=r.offsetMax=Vector2.zero;
            foreach(int mask in new[]{0,1,2,4,3,5,6,8,16})
            {
                var go=new GameObject("Control "+mask,typeof(RectTransform),typeof(UnityEngine.UI.Image));go.transform.SetParent(root.transform,false);
                var c=go.AddComponent<TouchControl>();c.joystick=mask==0;c.shotMask=mask;c.modifier=mask>=8;
            }
            receiver=new Receiver();pad=MobileTouchPad.Install(root,receiver);
            Canvas.ForceUpdateCanvases();pad.Layout();
        }
        /// <summary>Release the scene objects and state created by the mobile touch pad event test fixture.</summary>
        [TearDown] public void Dispose(){Object.DestroyImmediate(canvasObject);Object.DestroyImmediate(eventObject);}
        /// <summary>Return the event for mobile touch pad event test fixture.</summary>
        PointerEventData Event(TouchControl c,int pointer,Vector2 delta=default)
        {return new PointerEventData(eventObject.GetComponent<EventSystem>()){pointerId=pointer,position=RectTransformUtility.WorldToScreenPoint(null,c.transform.position)+delta*pad.Unit};}
        /// <summary>Verify that quick tap is synchronous and cannot be dispatched twice.</summary>
        [Test] public void QuickTapIsSynchronousAndCannotBeDispatchedTwice()
        {
            var e=Event(pad.Drive,1);pad.Drive.OnPointerDown(e);
            Assert.AreEqual(0,receiver.count);Assert.AreEqual(0,receiver.TouchShotMask);
            pad.Drive.OnPointerUp(e);Assert.AreEqual(1,receiver.count);Assert.AreEqual(1,receiver.mask);
            pad.Drive.OnEndDrag(e);pad.Drive.OnPointerUp(e);Assert.AreEqual(1,receiver.count);
        }
        /// <summary>Verify that joystick and shot use independent fingers.</summary>
        [Test] public void JoystickAndShotUseIndependentFingers()
        {
            var shot=Event(pad.Dink,1);pad.Dink.OnPointerDown(shot);
            var movement=Event(pad.Joystick,2,new Vector2(40,0));pad.Joystick.OnPointerDown(movement);
            Assert.Greater(receiver.TouchMovement.x,0);
            var foreign=Event(pad.Volley,3);pad.Volley.OnPointerDown(foreign);pad.Volley.OnPointerUp(foreign);
            Assert.AreEqual(0,receiver.count);Assert.IsTrue(pad.Gesture.Active);
            shot.position+=Vector2.up*65*pad.Unit;pad.Dink.OnDrag(shot);pad.Dink.OnPointerUp(shot);
            Assert.AreEqual(3,receiver.mask);Assert.Greater(receiver.TouchMovement.x,0);
            pad.Joystick.OnPointerUp(movement);Assert.AreEqual(Vector2.zero,receiver.TouchMovement);
        }
        /// <summary>Verify that drag cancel and disable cannot fire stale shot.</summary>
        [Test] public void DragCancelAndDisableCannotFireStaleShot()
        {
            var e=Event(pad.Drive,1);pad.Drive.OnPointerDown(e);e.position+=Vector2.down*70*pad.Unit;
            pad.Drive.OnDrag(e);pad.Drive.OnPointerUp(e);Assert.AreEqual(0,receiver.count);
            e=Event(pad.Drive,1);pad.Drive.OnPointerDown(e);pad.CancelAll();pad.Drive.OnPointerUp(e);Assert.AreEqual(0,receiver.count);
            pad.Drive.OnPointerDown(e);receiver.TouchShotsEnabled=false;pad.Drive.OnPointerUp(e);Assert.AreEqual(0,receiver.count);
        }
        /// <summary>Verify that five controls remain and joystick is recessed.</summary>
        [Test] public void FiveControlsRemainAndJoystickIsRecessed()
        {
            int count=0;foreach(var c in pad.GetComponentsInChildren<TouchControl>(true))if(c.gameObject.activeSelf)count++;
            Assert.AreEqual(5,count);Assert.Less(pad.Joystick.GetComponent<CanvasGroup>().alpha,.5f);
        }
        /// <summary>Verify that joystick edge never starts sprint and run uses its own finger.</summary>
        [Test] public void JoystickEdgeNeverStartsSprintAndRunUsesItsOwnFinger()
        {
            var move=Event(pad.Joystick,1,Vector2.up*140);pad.Joystick.OnPointerDown(move);
            Assert.Greater(receiver.TouchMovement.y,.95f);Assert.IsFalse(receiver.TouchRun);
            var run=Event(pad.Run,2);pad.Run.OnPointerDown(run);Assert.IsTrue(receiver.TouchRun);
            pad.Joystick.OnDrag(move);Assert.IsTrue(receiver.TouchRun);
            var shot=Event(pad.Drive,3);pad.Drive.OnPointerDown(shot);pad.Drive.OnPointerUp(shot);
            Assert.AreEqual(1,receiver.count);Assert.IsTrue(receiver.TouchRun);
            pad.Run.OnPointerUp(Event(pad.Run,4));Assert.IsTrue(receiver.TouchRun);
            pad.Run.OnPointerUp(run);Assert.IsFalse(receiver.TouchRun);Assert.Greater(receiver.TouchMovement.y,.95f);
        }
        /// <summary>Verify that cancel clears held sprint and movement without firing.</summary>
        [Test] public void CancelClearsHeldSprintAndMovementWithoutFiring()
        {
            pad.Run.OnPointerDown(Event(pad.Run,1));pad.Joystick.OnPointerDown(Event(pad.Joystick,2,Vector2.right*100));
            pad.Dink.OnPointerDown(Event(pad.Dink,3));pad.CancelAll();
            Assert.IsFalse(receiver.TouchRun);Assert.AreEqual(Vector2.zero,receiver.TouchMovement);Assert.AreEqual(0,receiver.count);
        }
        /// <summary>Verify that active wave label has a contrasting opaque backing.</summary>
        [TestCase(1,0,70,"SMASH")][TestCase(2,0,70,"DROP")][TestCase(4,0,70,"RESET")]
        [TestCase(2,-70,0,"CHÉO")][TestCase(1,70,0,"LỰC")][TestCase(1,0,-70,"HỦY")]
        public void ActiveWaveLabelHasAContrastingOpaqueBacking(int mask,float x,float y,string expected)
        {
            var c=mask==1?pad.Drive:mask==2?pad.Dink:pad.Volley;
            var e=Event(c,1);pad.Down(c,e);e.position+=new Vector2(x,y)*pad.Unit;pad.Drag(c,e);
            var wave=pad.GetComponentInChildren<TouchWaveGraphic>();
            bool found=false;
            foreach(var label in wave.GetComponentsInChildren<TMPro.TMP_Text>())if(label.text==expected&&label.fontSize>=17)
            {
                found=true;var backing=label.transform.parent.GetComponent<UnityEngine.UI.Image>();
                Assert.IsNotNull(backing);Assert.Greater(backing.color.a,.95f);Assert.Less(label.color.r,.1f);Assert.Greater(backing.color.r,.9f);
            }
            Assert.IsTrue(found,"Selected combo label must stay visible");
        }
        /// <summary>Verify that release position is used even without last drag callback.</summary>
        [Test] public void ReleasePositionIsUsedEvenWithoutLastDragCallback()
        {
            var e=Event(pad.Volley,1);pad.Volley.OnPointerDown(e);
            e.position+=Vector2.left*60*pad.Unit;pad.Volley.OnPointerUp(e);
            Assert.AreEqual(20,receiver.mask);
        }
        /// <summary>Verify that wave has renderer and visible geometry.</summary>
        [Test] public void WaveShowsItsFocusedAndEchoSprites()
        {
            var e=Event(pad.Drive,1);pad.Drive.OnPointerDown(e);e.position+=Vector2.down*70*pad.Unit;pad.Drive.OnDrag(e);
            Canvas.ForceUpdateCanvases();
            var wave = pad.GetComponentInChildren<TouchWaveGraphic>();
            var activeArc = wave.transform.GetChild((int)wave.direction - 1).GetComponent<UnityEngine.UI.Image>();
            var echo = wave.transform.Find("Focused Arc Echo").GetComponent<UnityEngine.UI.Image>();
            Assert.IsTrue(activeArc.enabled);
            Assert.IsTrue(echo.enabled);
            Assert.IsNotNull(activeArc.sprite);
            Assert.IsNotNull(echo.sprite);
        }
        /// <summary>
        /// Verify behavior for round targets accept centers and ignore transparent corners in the mobile touch
        /// pad event.
        /// </summary>
        [Test] public void RoundTargetsAcceptCentersAndIgnoreTransparentCorners()
        {
            foreach(var c in new[]{pad.Joystick,pad.Drive,pad.Dink,pad.Volley})
            {
                var e=Event(c,1);
                Assert.IsTrue(c.GetComponent<UnityEngine.UI.Image>().Raycast(e.position,null));
                float half=((RectTransform)c.transform).rect.width*.5f;
                Vector2 corner=RectTransformUtility.WorldToScreenPoint(null,c.transform.TransformPoint(new Vector3(half,half,0)));
                Assert.IsFalse(c.IsRaycastLocationValid(corner,null));
            }
            var down=Event(pad.Drive,1);pad.Drive.OnPointerDown(down);down.position+=Vector2.up*60*pad.Unit;pad.Drive.OnDrag(down);
            foreach (var image in pad.GetComponentInChildren<TouchWaveGraphic>().GetComponentsInChildren<UnityEngine.UI.Image>())
            {
                if (image.transform.name.StartsWith("Arc ") || image.transform.name == "Focused Arc Echo")
                    Assert.IsFalse(image.raycastTarget);
            }
        }
        /// <summary>Verify that drag starts without input modules default pixel delay.</summary>
        [Test] public void DragStartsWithoutInputModulesDefaultPixelDelay()
        {
            var e=Event(pad.Drive,1);e.useDragThreshold=true;pad.Drive.OnInitializePotentialDrag(e);Assert.IsFalse(e.useDragThreshold);
        }
    }
}
