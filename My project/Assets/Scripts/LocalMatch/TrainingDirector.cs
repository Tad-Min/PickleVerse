// Mục đích tệp: điều phối bài luyện tập, phát bóng, kiểm tra cú đánh, chấm kết quả và lưu lượt tập.
// Nhóm chức năng: xử lý trận đấu cục bộ, bot, luyện tập, hướng dẫn và điều khiển. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using System;
using System.Linq;
using System.Threading.Tasks;
using PickleVerse.Audio;
using PickleVerse.Progression;
using PickleVerse.Rules;
using PickleVerse.Settings;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace PickleVerse.LocalMatch
{
    public enum TrainingPhase { Catalogue, Briefing, Practice, Recovery, Finished }
    public static class TrainingLaunch
    {
        public static string LessonId;
        /// <summary>Continue the training launch.</summary>
        public static void Continue()
        {
            LessonId = TrainingEngine.Recommended(TrainingEngine.Ensure(ProgressionRuntime.Instance.Player));
            PickleVerse.Shop.LobbyNavigation.OpenTraining();
        }
        /// <summary>Open the training launch.</summary>
        public static void Open(string id)
        {
            LessonId = id;
            PickleVerse.Shop.LobbyNavigation.OpenTraining();
        }
        /// <summary>Reset the training launch state.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset()
        {
            LessonId = null;
        }
    }
    public sealed partial class TrainingDirector : MonoBehaviour, ISettingsHost, IMatchTouchShotReceiver, ISettingsLeaveConfirmation
    {
        public MatchActor player, coach, partner, opponent;
        public Transform ball;
        public TrailRenderer trail;
        public Camera view;
        public TrainingHud hud;
        public LineRenderer targetRing, receiveRing, recoveryRing, kitchenNear, kitchenFar, teamLink;
        public TouchControl[] touchControls;
        public GameObject touchRoot;
        // ShotAim disc shown as the mouse reticle when the settings select mouse shots.
        public Transform aimMarker;
        public TrainingPhase Phase { get; private set; }
        public TrainingDrill Lesson { get; private set; }
        public TrainingAttempt Session { get; private set; }
        public bool Paused { get; private set; }
        public string Feedback { get; private set; } = "Chọn một bài để bắt đầu.";
        public Vector3 ReceivePosition { get; private set; }
        public Vector3 RecoveryPosition { get; private set; }
        public Vector3 TargetPosition { get; private set; }
        public int ExpectedMask { get; private set; }
        public float ReleaseIn => incoming ? Mathf.Max(0, feed.duration - flightTime - expected.ContactDelay) : 0;
        public bool Receiving => incoming;
        public bool Returning => outgoing;
        public bool PartnerTurn { get; private set; }
        public bool IsGameplay => true;
        public bool IsPaused => Paused;
        public bool CanSignOut => false;
        public string LeaveConfirmation => "Tiến trình được lưu trực tuyến trước khi rời bài. Bạn có thể tiếp tục từ Tiến trình.";
        public int TouchShotMask { get; set; }
        public bool TouchServing => Lesson != null && Lesson.skill == TrainingSkill.Serve;
        public bool TouchShotsEnabled => Phase == TrainingPhase.Practice && !Paused && !PartnerTurn && !hit && !outgoing &&
            !SettingsOverlay.IsOpen && !SettingsOverlay.Loading && !SceneLoading.IsBlocking;
        /// <summary>Commit the touch shot.</summary>
        public void CommitTouchShot(int mask)
        {
            if (!TouchShotsEnabled)
                return;
            input.Cancel();
            input.Tick(0, false, TouchServing, out _);
            Input(mask, false);
            Input(mask & 24);
        }
        public Vector2 TouchMovement { get; set; }
        public bool TouchRun { get; set; }
        readonly ShotInput input = new ShotInput();
        SinglesRules rules;
        ShotIntent expected, chosen;
        TutorialFeed feed;
        Vector3 ballPosition, ballVelocity, serveOrigin;
        float elapsed, flightTime, wait, recoveryTime, serveTime, renderTime, partnerSide = -1;
        bool incoming, outgoing, bounced, coachLaunched, hit, releasedServe, candidate, recovering, needsRecovery, outcomeAnnounced, leaving;
        bool loadingAttempt, completing;
        CoachingSession coachingSession;
        ActorTelemetry telemetry;
        TrainingError lastError;
        Vector3 trialPlayerOrigin;
        MatchActor receiver, feeder;
        /// <summary>Configure the practice render budget, initialize the training actors, and wire touch controls.</summary>
        void Awake()
        {
            MatchRenderBudget.ConfigurePractice(gameObject);
            ActorCharacter.ApplyLocalChoice(player, opponent, coach, partner);
            player.Initialize();
            coach.Initialize();
            partner.Initialize();
            opponent.Initialize();
            player.LocalHitFeedback = true;
            PickleVerse.Shop.EquippedPaddle.Attach(player.paddle);
            BallPresentationRegistry.Register(ball, trail);
            foreach (var control in touchControls)
                if (control)
                    control.Input = this;
            MobileTouchPad.Install(touchRoot, this);
            hud.Bind(this);
            Catalogue();
        }
        /// <summary>Open the requested lesson at scene startup when a launch selection is available.</summary>
        void Start()
        {
            if (!string.IsNullOrEmpty(TrainingLaunch.LessonId))
            {
                string id = TrainingLaunch.LessonId;
                TrainingLaunch.LessonId = null;
                Select(id);
            }
        }
        /// <summary>Read training controls and advance practice using the current movement and shot input.</summary>
        void Update()
        {
            UpdateCursorLock();
            if (SettingsOverlay.IsOpen || SettingsOverlay.Loading || Paused || SceneLoading.IsBlocking)
                return;
            if (GameControls.Pressed(GameAction.Settings))
            {
                SettingsOverlay.Open(this);
                return;
            }
            Vector2 movement = TouchMovement;
            if (GameControls.Held(GameAction.Left))
                movement.x--;
            if (GameControls.Held(GameAction.Right))
                movement.x++;
            if (GameControls.Held(GameAction.Forward))
                movement.y++;
            if (GameControls.Held(GameAction.Backward))
                movement.y--;
            if (MouseAim)
                TickMouse();
            Advance(Mathf.Min(Time.deltaTime, .05f), GameControls.ShotMask | TouchShotMask, Vector2.ClampMagnitude(movement, 1), GameControls.Held(GameAction.Run) || TouchRun, GameControls.TapMask);
            UpdateAimReticle();
        }
        /// <summary>Return the training view to the list of available lessons.</summary>
        public void Catalogue()
        {
            MusicPlayer.SetTrainingExercise(false);
            SfxPlayer.StopAll();
            hud.announcements.Clear();
            SaveActive();
            Phase = TrainingPhase.Catalogue;
            Lesson = null;
            Session = null;
            ResetFlight();
            ShowDoubles(false);
            elapsed = lastSave = renderTime = 0;
            hud.ShowCatalogue();
            player.ResetAt(new Vector3(1.2f, 0, -5.2f), -1);
            coach.ResetAt(new Vector3(-1.2f, 0, 4.4f), 1);
            SetTouch(false);
        }
        /// <summary>Select a practice lesson and prepare its setup view.</summary>
        public void Select(string id)
        {
            if (loadingAttempt || completing)
                return;
            var lesson = TrainingCurriculum.Find(id);
            if (lesson == null)
                return;
            var data = TrainingEngine.Ensure(ProgressionRuntime.Instance.Player);
            if (!TrainingEngine.Unlocked(data, lesson))
            {
                Feedback = "Hoàn thành bài yêu cầu để mở khóa.";
                hud.ShowCatalogue();
                return;
            }
            MusicPlayer.SetTrainingExercise(false);
            SfxPlayer.StopAll();
            hud.announcements.Clear();
            SaveActive();
            Lesson = lesson;
            Session = null;
            Phase = TrainingPhase.Briefing;
            elapsed = lastSave = renderTime = 0;
            Feedback = lesson.coaching;
            ResetFlight();
            ShowDoubles(lesson.Doubles);
            SetTouch(false);
            player.ResetAt(new Vector3(1.2f, 0, -5.2f), -1);
            coach.ResetAt(new Vector3(-1.2f, 0, 4.4f), 1);
            partner.ResetAt(new Vector3(-1.3f, 0, -5.2f), -1);
            opponent.ResetAt(new Vector3(1.3f, 0, 4.4f), 1);
            TargetPosition = new Vector3(-1.35f, .035f, lesson.skill == TrainingSkill.Serve ? 4.75f : 1.45f);
            DrawRing(targetRing, TargetPosition, .9f);
            hud.ShowBriefing();
        }
        /// <summary>Start or resume the selected practice attempt and prepare its first trial.</summary>
        public async void StartLesson(bool retry = false)
        {
            if (Lesson == null || loadingAttempt || completing)
                return;
            loadingAttempt = true;
            Feedback = "Đang tải lượt tập từ máy chủ…";
            try
            {
                await saves;
                var state = await ProgressionRuntime.Instance.StartTrainingAsync(Lesson.id, retry);
                if (!this)
                    return;
                Session = Clone(state.player.training.active);
                if (Session.definition != null) Lesson = Session.definition;
                Debug.Log("[Training] Started " + Lesson.id + " catalog=" + Session.catalogVersion);
                coachingSession = CoachingRuntime.Instance.Begin(Session.id, "training");
                telemetry = ActorTelemetry.Bind(player, coachingSession);
                completionRequest = null;
                MusicPlayer.SetTrainingExercise(true);
                SfxPlayer.StopAll();
                hud.announcements.Clear();
                Phase = TrainingPhase.Practice;
                elapsed = lastSave = renderTime = 0;
                PartnerTurn = false;
                Feedback = "Theo vùng sáng và chỉ báo thời điểm.";
                PrepareTrial(true);
                SetTouch(Application.isMobilePlatform);
                hud.ShowPractice();
            }
            catch (Exception error)
            {
                if (this)
                    Feedback = "Chưa bắt đầu được bài: " + error.Message;
            }
            finally
            {
                loadingAttempt = false;
            }
        }
        /// <summary>Start the current lesson again using the retry path.</summary>
        public void Retry()
        {
            if (Phase == TrainingPhase.Finished && Session != null && !Session.completed)
                Finish();
            else StartLesson(true);
        }
        /// <summary>Select the next lesson when one is available.</summary>
        public void NextLesson()
        {
            if (Session != null && Phase == TrainingPhase.Finished && !Session.completed)
            {
                Feedback = "Hãy gửi lại kết quả trước khi chuyển bài.";
                return;
            }
            var id = TrainingEngine.Recommended(TrainingEngine.Ensure(ProgressionRuntime.Instance.Player));
            Select(id);
        }
        /// <summary>Advance the active training phase with the elapsed time and current player inputs.</summary>
        public void Advance(float dt, int mask = 0, Vector2 movement = default, bool run = false, int tap = 0)
        {
            if (Paused || dt <= 0)
                return;
            elapsed += dt;
            hud.announcements.Advance(dt);
            // Bound acceleration, pose blending and contact steps on a slow frame.
            // The camera and HUD still update only once per displayed frame.
            int steps = Mathf.Max(1, Mathf.CeilToInt(dt * 60));
            float step = dt / steps;
            for (int i = 0; i < steps; i++)
            {
                if (Phase == TrainingPhase.Practice || Phase == TrainingPhase.Recovery)
                {
                    Session.seconds += step;
                    player.Step(movement, run, step, true, MatchMovement.PracticeBounds(player.end));
                    coach.Step(Vector2.zero, false, step, false);
                    if (opponent.gameObject.activeSelf)
                        opponent.Step(Vector2.zero, false, step, false);
                    MovePartner(step);
                    if (Phase == TrainingPhase.Practice)
                    {
                        if (i == 0 && tap != 0)
                            Input(mask | tap);
                        Input(mask);
                        Simulation(step);
                    }
                    else Recovery(step);
                }
                else
                {
                    player.Step(Vector2.zero, false, step, false);
                    coach.Step(Vector2.zero, false, step, false);
                    if (partner.gameObject.activeSelf)
                        partner.Step(Vector2.zero, false, step, false);
                    if (opponent.gameObject.activeSelf)
                        opponent.Step(Vector2.zero, false, step, false);
                }
            }
            if ((Phase == TrainingPhase.Practice || Phase == TrainingPhase.Recovery) && elapsed - lastSave > 30)
            {
                lastSave = elapsed;
                SaveActive();
            }
            CameraStep(dt);
            if (elapsed - renderTime > .08f)
            {
                renderTime = elapsed;
                hud.Refresh();
            }
            if (teamLink.gameObject.activeSelf)
            {
                teamLink.SetPosition(0, player.transform.position + Vector3.up * .06f);
                teamLink.SetPosition(1, partner.transform.position + Vector3.up * .06f);
            }
        }
        /// <summary>Build the shot intent associated with a control mask and serve state.</summary>
        static ShotIntent Intent(int mask, bool serve)
        {
            var resolver = new ShotInput();
            resolver.Tick(mask, false, serve, out _);
            resolver.Tick(mask & 24, false, serve, out var shot);
            return shot;
        }
        /// <summary>Reset the ball, controls, actors, and timing for the next practice trial.</summary>
        void PrepareTrial(bool initial = false)
        {
            ResetFlight();
            Phase = TrainingPhase.Practice;
            wait = .7f;
            serveTime = 0;
            outcomeAnnounced = false;
            input.Cancel();
            input.Tick(0, false, false, out _);
            ExpectedMask = Lesson.Mask(Session.trials);
            expected = Intent(ExpectedMask, Lesson.skill == TrainingSkill.Serve);
            chosen = expected;
            bool soft = expected.kind == ShotKind.Dink || expected.kind == ShotKind.Reset || expected.kind == ShotKind.Volley;
            float depth = Lesson.skill == TrainingSkill.Serve ? -7.3f : soft ? -2.95f : -5.05f;
            if (Lesson.skill == TrainingSkill.DoublesTransition && expected.kind != ShotKind.Drop)
                depth = -2.95f;
            bool side = Lesson.skill == TrainingSkill.Footwork || Lesson.skill == TrainingSkill.DoublesCover || Lesson.alternateTargets || Lesson.requireRecovery;
            float x = side ? (Session.trials % 2 == 0 ? 1.35f : -1.35f) : 1.15f;
            ReceivePosition = new Vector3(x, 0, depth);
            RecoveryPosition = new Vector3(Lesson.Doubles ? x : side ? 0 : 1.15f, 0, Lesson.skill == TrainingSkill.Approach || Lesson.skill == TrainingSkill.DoublesTransition ? -2.8f : depth);
            if (initial || !side || Lesson.alternateTargets)
                player.ResetAt(ReceivePosition, -1);
            else player.ResetAt(new Vector3(0, 0, depth), -1);
            coach.ResetAt(new Vector3(-1.2f, 0, 4.5f), 1);
            opponent.ResetAt(new Vector3(1.4f, 0, 4.2f), 1);
            if (initial)
            {
                partnerSide = -1;
                partner.ResetAt(new Vector3(-1.3f, 0, depth), -1);
            }
            player.RefreshPose();
            coach.RefreshPose();
            receiver = PartnerTurn ? partner : player;
            feeder = Lesson.Doubles && Session.trials % 2 == 1 ? opponent : coach;
            var idealContact = ReceivePosition + Quaternion.Euler(0, 0, 0) * player.ContactOffset(expected);
            if (PartnerTurn)
                idealContact = partner.transform.TransformPoint(partner.ContactOffset(expected));
            if (Lesson.skill == TrainingSkill.Serve)
                idealContact = player.transform.position + new Vector3(.3f, .7f, .3f);
            TargetPosition = DrillTarget(PartnerTurn ? partner : player, expected, idealContact);
            TargetPosition = new Vector3(TargetPosition.x, .035f, TargetPosition.z);
            trialPlayerOrigin = player.transform.position;
            DrawRing(receiveRing, ReceivePosition + Vector3.up * .035f, .6f);
            DrawRing(targetRing, TargetPosition, Lesson.targetRadius);
            DrawRing(recoveryRing, RecoveryPosition + Vector3.up * .035f, Lesson.reference?.recoveryRadius ?? .6f);
            recoveryRing.gameObject.SetActive(false);
            rules = Lesson.skill == TrainingSkill.Serve ? new SinglesRules(0) : Lesson.skill == TrainingSkill.Drop || Lesson.skill == TrainingSkill.Approach || Lesson.skill == TrainingSkill.DoublesTransition && expected.kind == ShotKind.Drop ? ThirdShot() : TutorialCurriculum.RallyReady();
            if (Lesson.skill == TrainingSkill.Serve)
            {
                rules.Points[0] = Lesson.alternateTargets ? Session.trials % 2 : 0;
                rules.PrepareServe(-1);
            }
            ballPosition = Lesson.skill == TrainingSkill.Serve ? player.HeldBallPosition : feeder.HeldBallPosition;
            ball.position = ballPosition;
            ball.gameObject.SetActive(true);
            Feedback = PartnerTurn ? "Bóng của đồng đội AI • giữ cùng hàng, không tranh bóng." : "Bóng " + (Session.trials + 1) + " / " + Lesson.trials + " • " + (Application.isMobilePlatform || touchRoot && touchRoot.activeSelf ? TouchShotGesture.Hint(ExpectedMask) : MouseAim ? MouseDrill.Hint(expected, ExpectedMask) : GameControls.ShotKeys(ExpectedMask));
            ResetMouseAim();
            if (!PartnerTurn) telemetry?.Trial(expected.kind.ToString(), Lesson.skill.ToString(), Lesson.referenceId);
        }
        /// <summary>Prepare a singles rules state suitable for practicing the third-shot drop.</summary>
        static SinglesRules ThirdShot()
        {
            var r = new SinglesRules(0);
            r.PrepareServe(-1);
            r.Serve(0, new CourtPoint(1.2f, 0, -7.3f), new CourtPoint(1.4f, 0, -7.3f), new CourtPoint(1.3f, .7f, -7.1f), 1);
            r.Bounce(new CourtPoint(-1.3f, Court.BallRadius, 4));
            r.Hit(1, new CourtPoint(-1.3f, .9f, 4), false);
            return r;
        }
        /// <summary>Process the training shot input and capture timing evidence for the current trial.</summary>
        void Input(int mask, bool observedTime = true)
        {
            if (Phase != TrainingPhase.Practice || PartnerTurn || hit || outgoing)
                return;
            if (!input.Tick(mask, GameControls.Pressed(GameAction.CancelShot), Lesson.skill == TrainingSkill.Serve, out var shot, observedTime ? Time.unscaledTimeAsDouble : (double?)null))
            {
                if ((mask & 7) != 0 && input.SelectionMask == 0 && !string.IsNullOrEmpty(input.Feedback))
                {
                    telemetry?.RawInput(input, null, null);
                    Fail(TrainingError.WrongInput);
                }
                return;
            }
            float? rawTiming = incoming && Lesson.skill != TrainingSkill.Serve && input.CommittedMask == ExpectedMask
                ? flightTime + shot.ContactDelay - feed.duration : (float?)null;
            telemetry?.RawInput(input, shot, rawTiming);
            if (input.CommittedMask != ExpectedMask)
            {
                Fail(TrainingError.WrongInput);
                return;
            }
            Commit(shot);
        }
        /// <summary>Start the swing of a correct technique, or fail the trial when it is released too early or too late.</summary>
        void Commit(ShotIntent shot)
        {
            if (Lesson.skill == TrainingSkill.Serve)
            {
                if (!player.Swinging)
                {
                    chosen = shot;
                    player.Swing(shot, player.HeldBallPosition);
                    serveTime = 0;
                }
                return;
            }
            if (!incoming)
            {
                Fail(TrainingError.Early);
                return;
            }
            float remaining = feed.duration - flightTime;
            if (remaining > shot.ContactDelay + (Lesson.reference?.earlyBufferSeconds ?? .23f))
            {
                Fail(TrainingError.Early);
                return;
            }
            if (remaining < .10f)
            {
                Fail(TrainingError.Late);
                return;
            }
            chosen = shot;
            player.Swing(shot, feed.At(feed.duration), remaining);
        }
        /// <summary>Advance the ball feed and evaluate the player's shot against the current trial rules.</summary>
        void Simulation(float dt)
        {
            if (Phase != TrainingPhase.Practice)
                return;
            if (Lesson.skill == TrainingSkill.Serve && !outgoing)
            {
                Vector3 previousServePosition = ballPosition;
                serveTime += dt;
                ServeBallMotion.Step(player, ref releasedServe, ref serveOrigin, ref ballPosition, ref ballVelocity, dt);
                if (player.Swinging && player.SwingTime >= .8f && player.CanContact(previousServePosition, ballPosition, .45f, out _))
                {
                    ballPosition = new Vector3(serveOrigin.x, ballPosition.y, serveOrigin.z);
                    var fault = rules.Serve(0, player.Feet(true), player.Feet(false), Point(ballPosition), serveTime, player.PaddleVelocity.y > 0, player.PaddleHeadTop <= player.hand.position.y + .015f);
                    if (fault != Fault.None)
                    {
                        Fail(fault == Fault.ServeFoot ? TrainingError.ServeFeet : TrainingError.Early, true);
                        return;
                    }
                    Session.contacts++;
                    Session.timingTotal += Math.Abs(player.SwingTime - player.ContactDelay);
                    player.ConsumeContact(false, ballPosition);
                    LaunchReturn(player, chosen);
                }
                else if (serveTime > 10)
                {
                    Fail(TrainingError.Late);
                    return;
                }
            }
            else if (!incoming && !outgoing)
            {
                wait -= dt;
                if (wait <= 0 && !coachLaunched && !feeder.Swinging)
                    feeder.Swing(new ShotIntent(ShotKind.Drive), ReceivePosition);
                if (!coachLaunched && feeder.ContactActive && feeder.SwingTime >= feeder.ContactDelay)
                {
                    feeder.ConsumeContact(false);
                    coachLaunched = true;
                    Vector3 contact = PartnerTurn ? partner.transform.TransformPoint(partner.ContactOffset(expected)) : ReceivePosition + player.ContactOffset(expected);
                    feed = TutorialFeed.Create(feeder.paddleFace.position, contact, expected.AfterBounce);
                    incoming = true;
                    flightTime = 0;
                    Trail(true);
                }
            }
            if (incoming)
            {
                Vector3 previousBall = ballPosition;
                flightTime += dt;
                ballPosition = feed.At(flightTime);
                if (feed.hasBounce && !bounced && flightTime >= feed.bounceTime)
                {
                    bounced = true;
                    rules.Bounce(Point(feed.bouncePoint));
                }
                if (PartnerTurn && !partner.Swinging && feed.duration - flightTime <= expected.ContactDelay + .01f)
                    partner.Swing(expected, feed.At(feed.duration));
                receiver = PartnerTurn ? partner : player;
                if (!hit && receiver.CanContact(previousBall, ballPosition, PaddleContact.MaxAssist, out _) && Mathf.Abs(flightTime - feed.duration) < (Lesson.reference?.contactWindowSeconds ?? .17f))
                {
                    // Consume every physical contact once, using the shared BotMatch sound selector.
                    ballPosition = receiver.ContactPoint;
                    if (expected.AfterBounce && !bounced)
                    {
                        receiver.ConsumeContact(!bounced, ballPosition, false);
                        Fail(TrainingError.Early);
                        return;
                    }
                    if ((expected.BeforeBounce || expected.kind == ShotKind.Smash) && bounced)
                    {
                        receiver.ConsumeContact(!bounced, ballPosition, false);
                        Fail(TrainingError.Late);
                        return;
                    }
                    var fault = rules.Hit(0, Point(ballPosition), receiver.InKitchen);
                    receiver.ConsumeContact(!bounced, ballPosition, fault == Fault.None);
                    if (fault != Fault.None)
                    {
                        Fail(fault == Fault.KitchenVolley ? TrainingError.Kitchen : TrainingError.Early, true);
                        return;
                    }
                    if (!PartnerTurn)
                    {
                        Session.contacts++;
                        Session.timingTotal += Math.Abs(flightTime - feed.duration);
                    }
                    LaunchReturn(receiver, PartnerTurn ? expected : chosen);
                }
                else if (flightTime > feed.duration + (Lesson.reference?.earlyBufferSeconds ?? .23f))
                {
                    Fail(TrainingError.Late);
                    return;
                }
            }
            if (outgoing)
            {
                Vector3 old = ballPosition;
                BallFlight.Integrate(ref ballPosition, ref ballVelocity, dt);
                if (player.VolleyMomentum && player.InKitchen)
                {
                    Fail(TrainingError.Momentum);
                    return;
                }
                if (old.z < 0 && ballPosition.z >= 0)
                {
                    float t = -old.z / (ballPosition.z - old.z);
                    Vector3 cross = Vector3.Lerp(old, ballPosition, t);
                    if (!PartnerTurn && Mathf.Abs(cross.x) < Court.NetHalfSpan)
                        telemetry?.NetClearance(cross.y - Court.BallRadius - Court.NetHeight(cross.x));
                    if (Mathf.Abs(cross.x) < Court.NetHalfSpan && cross.y - Court.BallRadius < Court.NetHeight(cross.x))
                    {
                        Fail(TrainingError.Net);
                        return;
                    }
                }
                if (ballPosition.y <= Court.BallRadius)
                {
                    ballPosition.y = Court.BallRadius;
                    if (!PartnerTurn) telemetry?.Landing(ballPosition);
                    var fault = rules.Bounce(Point(ballPosition));
                    outgoing = false;
                    Trail(false);
                    if (fault != Fault.None)
                    {
                        Fail(fault == Fault.Out ? TrainingError.Out : TrainingError.Target, true);
                        return;
                    }
                    bool aim = Vector2.Distance(new Vector2(ballPosition.x, ballPosition.z), new Vector2(TargetPosition.x, TargetPosition.z)) < Lesson.targetRadius + .05f;
                    if (!aim)
                    {
                        Fail(TrainingError.Target);
                        return;
                    }
                    Candidate();
                }
            }
            ball.position = ballPosition;
        }
        /// <summary>Calculate the lesson-specific target position for a shot.</summary>
        Vector3 DrillTarget(MatchActor actor, ShotIntent shot, Vector3 contact)
        {
            var target = ShotTrajectory.Target(actor, shot, contact, actor.transform.position.x);
            if (Lesson.targetDepth > 0) target.z = -actor.end * Lesson.targetDepth;
            return target;
        }
        /// <summary>Launch the return shot using the direction and target required by the drill.</summary>
        void LaunchReturn(MatchActor actor, ShotIntent shot)
        {
            hit = true;
            incoming = false;
            outgoing = true;
            if (shot.aimed)
                ballVelocity = LaunchAimed(actor, shot);
            else
            {
                Vector3 target = DrillTarget(actor, shot, ballPosition);
                ballVelocity = ShotTrajectory.Launch(shot, ballPosition, target);
            }
            Trail(true);
        }
        /// <summary>Enter the post-shot phase to evaluate the candidate result and any required recovery.</summary>
        void Candidate()
        {
            candidate = true;
            Phase = TrainingPhase.Recovery;
            recoveryTime = 0;
            needsRecovery = Lesson.skill == TrainingSkill.Footwork || Lesson.skill == TrainingSkill.Approach || Lesson.Doubles || Lesson.requireRecovery;
            recoveryRing.gameObject.SetActive(needsRecovery);
            Feedback = needsRecovery ? "Cú đánh đạt • di chuyển vào vòng hồi vị và giữ đội hình." : "Đúng kỹ thuật và vùng đích.";
            if (!needsRecovery)
                AnnounceOutcome();
        }
        /// <summary>Record a failed trial and show the corresponding practice feedback.</summary>
        void Fail(TrainingError error, bool refereeFault = false)
        {
            if (Phase != TrainingPhase.Practice)
                return;
            candidate = false;
            lastError = error;
            Session.Error(error);
            telemetry?.Outcome(error == TrainingError.Late && Lesson.skill == TrainingSkill.Serve ? "LateServe" : error.ToString());
            Phase = TrainingPhase.Recovery;
            recoveryTime = 0;
            needsRecovery = false;
            incoming = outgoing = false;
            Trail(false);
            // Coaching errors (input, timing, aim, positioning) are not referee faults.
            if (refereeFault || error == TrainingError.Kitchen || error == TrainingError.Momentum || error == TrainingError.Net || error == TrainingError.Out || error == TrainingError.ServeFeet)
                SfxPlayer.Play(GameSfx.FaultWhistle);
            Feedback = TrainingCurriculum.ErrorName(error) + " • " + TrainingCurriculum.Tip(error);
            string quickTip = QuickCoachingRules.Tip(coachingSession?.shots, Math.Max(0, (coachingSession?.shots.Count ?? 0) - 1));
            if (!string.IsNullOrEmpty(quickTip)) Feedback = "HLV • " + quickTip;
            AnnounceOutcome();
        }
        /// <summary>Display the evaluated result of the current practice trial.</summary>
        void AnnounceOutcome()
        {
            if (outcomeAnnounced)
                return;
            outcomeAnnounced = true;
            if (PartnerTurn)
                return;
            hud.announcements.Enqueue(candidate ? "THÀNH CÔNG" : "CHƯA ĐÚNG • THỬ LẠI",
                candidate ? "Tôi biết bạn làm được mà!" : TrainingCurriculum.ErrorName(lastError) + "\nKhông sao bạn ơi, rồi bạn cũng quen thôi.",
                candidate ? AnnouncementTone.Success : AnnouncementTone.Fault, candidate ? 2.1f : 2.8f);
        }
        /// <summary>Evaluate the player's return toward the recovery position and finish the trial.</summary>
        void Recovery(float dt)
        {
            recoveryTime += dt;
            bool recovered = Vector3.Distance(player.transform.position, RecoveryPosition) < (Lesson.reference?.recoveryRadius ?? .6f);
            if (Lesson.Doubles)
            {
                float gap = Vector3.Distance(player.transform.position, partner.transform.position);
                recovered &= Mathf.Abs(player.transform.position.z - partner.transform.position.z) < .75f && gap > .9f && gap < 3.5f;
            }
            if (!outcomeAnnounced && candidate && needsRecovery && !recovered && recoveryTime < (Lesson.reference?.recoveryTimeoutSeconds ?? 4))
                return;
            if (recoveryTime < 1.3f)
                return;
            if (!outcomeAnnounced && candidate && needsRecovery && !recovered)
            {
                candidate = false;
                lastError = Lesson.Doubles ? TrainingError.Spacing : TrainingError.Movement;
                Session.Error(lastError);
                telemetry?.Outcome(lastError.ToString());
                Feedback = TrainingCurriculum.Tip(lastError);
            }
            AnnounceOutcome();
            if (hud.announcements.Busy)
                return;
            if (PartnerTurn)
            {
                PartnerTurn = false;
                PrepareTrial();
                return;
            }
            if (needsRecovery) telemetry?.Recovery(recovered);
            telemetry?.Checkpoint();
            Session.trials++;
            if (candidate)
                Session.successes++;
            SaveActive(false);
            if (Session.trials >= Lesson.trials)
            {
                Finish();
                return;
            }
            PartnerTurn = Lesson.skill == TrainingSkill.DoublesTransition && Session.trials % 3 == 0;
            PrepareTrial();
        }
        /// <summary>Update the doubles training partner's position relative to the local player.</summary>
        void MovePartner(float dt)
        {
            if (!partner.gameObject.activeSelf)
                return;
            float playerX = player.transform.position.x;
            float x = Mathf.Clamp(playerX + partnerSide * 2.4f, -2.8f, 2.8f);
            // Keep the current lane until the sideline leaves too little room.
            // Switching only at the edge avoids oscillation around centre court.
            if (Mathf.Abs(x - playerX) < 1.1f)
            {
                partnerSide = -partnerSide;
                x = Mathf.Clamp(playerX + partnerSide * 2.4f, -2.8f, 2.8f);
            }
            Vector3 goal = new Vector3(x, 0, Mathf.Min(-2.7f, player.transform.position.z));
            Vector3 d = goal - partner.transform.position;
            partner.Step(new Vector2(d.x, d.z).normalized * Mathf.Clamp01(d.magnitude * 2), false, dt, true, MatchMovement.PracticeBounds(partner.end));
        }
        /// <summary>Show the doubles.</summary>
        void ShowDoubles(bool show)
        {
            partner.gameObject.SetActive(show);
            opponent.gameObject.SetActive(show);
            teamLink.gameObject.SetActive(show);
        }
        /// <summary>Clear the current feed and ball movement state.</summary>
        void ResetFlight()
        {
            incoming = outgoing = coachLaunched = hit = bounced = releasedServe = false;
            input.Cancel();
            mouse.Cancel();
            Trail(false);
            ball.gameObject.SetActive(false);
            targetRing.gameObject.SetActive(false);
            receiveRing.gameObject.SetActive(false);
            recoveryRing.gameObject.SetActive(false);
        }
        /// <summary>Enable or disable emission of the ball's practice trail.</summary>
        void Trail(bool emitting)
        {
            if (trail)
            {
                trail.emitting = emitting;
                if (!emitting)
                    trail.Clear();
            }
        }
        /// <summary>Create the court point for training director.</summary>
        static CourtPoint Point(Vector3 p) => new CourtPoint(p.x, p.y, p.z);
        /// <summary>Draw a circular ground marker using the supplied line renderer.</summary>
        public static void DrawRing(LineRenderer ring, Vector3 center, float radius)
        {
            ring.gameObject.SetActive(true);
            ring.positionCount = 49;
            for (int i = 0; i < 49; i++)
            {
                float a = i * Mathf.PI * 2 / 48;
                ring.SetPosition(i, center + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * radius);
            }
        }
        /// <summary>Move the practice camera toward the view for the current training phase.</summary>
        void CameraStep(float dt)
        {
            Vector3 goal, look;
            float fov = 56;
            if (Phase == TrainingPhase.Catalogue)
            {
                goal = new Vector3(-6, 11, -12);
                look = new Vector3(0, .2f, 0);
            }
            else if (Phase == TrainingPhase.Briefing)
            {
                goal = elapsed < 1.7f ? new Vector3(-6, 11, -10) : elapsed < 3.4f ? new Vector3(-4.2f, 6, -3.8f) : new Vector3(1.1f, 5.3f, -9.5f);
                look = elapsed < 3.4f ? new Vector3(0, .3f, 0) : new Vector3(0, .65f, -.4f);
            }
            else if (Phase == TrainingPhase.Finished)
            {
                goal = player.transform.position + new Vector3(0, 2.3f, -4.5f);
                look = player.transform.position + Vector3.up * .85f;
            }
            else
            {
                CourtFollowView.Apply(view, player.transform.position, player.end, Lesson.Doubles, dt);
                return;
            }
            float weight = 1 - Mathf.Exp(-dt * 3);
            view.transform.position = Vector3.Lerp(view.transform.position, goal, weight);
            view.transform.rotation = Quaternion.Slerp(view.transform.rotation, Quaternion.LookRotation(look - view.transform.position), weight);
            view.fieldOfView = Mathf.Lerp(view.fieldOfView, fov, weight);
        }
        /// <summary>Show or hide touch controls and clear the previous touch input.</summary>
        void SetTouch(bool show)
        {
            if (touchRoot)
                touchRoot.SetActive(show);
            TouchShotMask = 0;
            TouchMovement = Vector2.zero;
            TouchRun = false;
        }
        /// <summary>Set whether the training director is paused.</summary>
        public void SetPaused(bool value)
        {
            Paused = value;
            TouchShotMask = 0;
            TouchMovement = Vector2.zero;
            TouchRun = false;
            input.Cancel();
            mouse.Cancel();
            hud.announcements.Suspended = value;
            if (value)
            {
                SaveActive();
                SfxPlayer.StopAll();
                hud.announcements.panel.gameObject.SetActive(false);
            }
            else hud.announcements.Advance(0);
        }
        /// <summary>Return to menu.</summary>
        public async void LeaveToMenu()
        {
            await LeaveAsync(false);
        }
        /// <summary>Save the current training state and leave the scene for mode selection.</summary>
        public async void BackToModes()
        {
            await LeaveAsync(true);
        }
        /// <summary>Leave the modes.</summary>
        async Task LeaveAsync(bool modes)
        {
            if (leaving || completing || loadingAttempt || PickleVerse.Shop.LobbyNavigation.IsBusy)
                return;
            leaving = true;
            SetPaused(true);
            try
            {
                await SaveActiveAsync();
                if (!this)
                    return;
                if (modes && ProgressionRuntime.Instance?.IsOffline != true)
                    PickleVerse.Shop.LobbyNavigation.OpenModes();
                else PickleVerse.Shop.LobbyNavigation.ReturnToLobby();
            }
            catch (Exception error)
            {
                if (this)
                {
                    leaving = false;
                    Feedback = "Chưa lưu được tiến trình: " + error.Message;
                }
            }
        }
        /// <summary>Complete the settings host callback. Account sign-out is handled outside the training scene.</summary>
        public System.Threading.Tasks.Task SignOutAsync() => System.Threading.Tasks.Task.CompletedTask;
        /// <summary>Handle application focus changes for the training director.</summary>
        void OnApplicationFocus(bool focused)
        {
            if (!focused)
                ReleaseBackgroundInput();
        }
        /// <summary>Handle application pause or resume for the training director.</summary>
        void OnApplicationPause(bool paused)
        {
            if (paused)
                ReleaseBackgroundInput();
        }
        /// <summary>Clear held movement and shot input when the application loses focus or pauses.</summary>
        void ReleaseBackgroundInput()
        {
            TouchShotMask = 0;
            TouchMovement = Vector2.zero;
            TouchRun = false;
            input.Cancel();
            mouse.Cancel();
            SaveActive();
        }
        /// <summary>Request a checkpoint for the active attempt before the training component is destroyed.</summary>
        void OnDestroy()
        {
            if (!leaving)
                SaveActive();
        }
    }
}
