// Mục đích tệp: thành phần mạng người chơi.
// Nhóm chức năng: kết nối phòng, đồng bộ trận đấu và xử lý luồng nhiều người chơi. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using System;
using System.Collections.Generic;
using Fusion;
using Newtonsoft.Json.Linq;

using UnityEngine;
using UnityEngine.InputSystem;
using PickleVerse.LocalMatch;
using PickleVerse.Settings;
using LocalShotInput = PickleVerse.LocalMatch.ShotInput;

namespace PickleVerse.Multiplayer
{
    [Serializable]
    public struct PlayerFrame : INetworkStruct, IEquatable<PlayerFrame>
    {
        public Vector3 position, velocity;
        public uint sequence;
        public ushort motionEpoch;
        public Vector2 movement;
        public NetworkBool running;
        /// <summary>Compare this player frame with the supplied value for equality.</summary>
        public bool Equals(PlayerFrame other) => position == other.position && velocity == other.velocity &&
            sequence == other.sequence && motionEpoch == other.motionEpoch && movement == other.movement && (bool)running == (bool)other.running;
    }

    public sealed partial class NetworkPlayer : NetworkBehaviour, IPhotonMessageTarget
    {
        public static readonly List<NetworkPlayer> All = new List<NetworkPlayer>();
        [Networked]
        [Capacity(64)]
        public string Identity { get; set; }
        [Networked]
        public int Team { get; set; }
        [Networked]
        public int Index { get; set; }
        [Networked]
        public int CourtEnd { get; set; } = -1;
        [Networked]
        public bool Female { get; set; }
        [Networked]
        public bool Automated { get; set; }
        [Networked]
        [Capacity(64)]
        public string PaddleSkin { get; set; } = "paddle.default";
        [Networked]
        public PlayerFrame Frame { get; set; }
        [Networked]
        public PlayerRef ControllerPeer { get; set; }
        public bool IsServer => HasStateAuthority;
        public bool IsSpawned => Object && Object.IsValid;
        public bool IsOwner => IsSpawned && ControllerPeer == Runner.LocalPlayer;
        PlayerFrame renderedFrame;
        int renderedEnd;
        string renderedSkin;
        bool renderedOwner;
        public MatchActor Actor { get; private set; }
        public Transform RightHand => Actor ? Actor.hand : null;
        public Transform LeftHand => Actor ? Actor.leftHand : null;
        public Transform PaddleContact => Actor ? Actor.paddleFace : null;
        public Vector3 Velocity => IsServer && Actor ? Actor.Velocity : IsOwner ? predictedVelocity : Frame.velocity;
        public Vector3 ContactPosition => PaddleContact ? PaddleContact.position : transform.position + transform.forward * .7f + Vector3.up * .9f;
        public Vector3 WristPosition => RightHand ? RightHand.position : ContactPosition;
        public string Gender => Female ? "Female" : "Male";
        public bool Connected = true;
        public bool IsLocalHuman => IsOwner && !Automated;

        struct Move { public uint sequence; public Vector2 axes; public bool run, swinging; public float dt; }
        readonly List<Move> predicted = new List<Move>();
        LocalShotInput shotInput = new LocalShotInput();
        readonly ShotRequestHistory predictedShots = new ShotRequestHistory();
        readonly ShotRequestHistory receivedShots = new ShotRequestHistory();
        string authoritativeShotId = "";
        string inputFeedback = "";
        int activeShotMask;
        int pendingShotMask;
        PickleVerse.LocalMatch.ShotIntent pendingShot;
        public string Selection => MouseAim && mouse.Keys.Length > 0 ? mouse.Selection : shotInput.Selection;
        public string SelectionKeys => MouseAim && mouse.Keys.Length > 0 ? mouse.Keys : shotInput.SelectionMask == 0 ? "" : GameControls.ShotKeys(shotInput.SelectionMask);
        public string ActiveShotKeys => Actor && Actor.Swinging ? Actor.Intent.aimed ? MouseAimControl.ButtonName(Actor.Intent.family) : GameControls.ShotKeys(activeShotMask) : "";
        Vector3 predictedVelocity;
        Vector2 serverAxes;
        bool serverRun;
        uint sequence, lastReceived;
        readonly MovementInputPlayback inputPlayback = new MovementInputPlayback();
        PhotonCommandChannel playbackChannel;
        Func<uint, MovementInputFrame?> readPlaybackInput;
        double rateWindow;
        int receivedThisWindow;
        RoomMember initialMember;
        int initialIndex;

        /// <summary>Store the identity and roster metadata used to initialize the network player.</summary>
        public void Initialize(RoomMember member, int index, Vector3 position)
        {
            initialMember = member;
            initialIndex = index;
            transform.position = position;
        }

        /// <summary>Register the network actor, reset input playback, and build visuals for its current roster data.</summary>
        public override void Spawned()
        {
            if (IsServer && initialMember != null)
            {
                Identity = initialMember.id;
                PaddleSkin = initialMember.paddleId;
                Team = initialMember.team;
                Index = initialIndex;
                Female = initialMember.gender == "Female";
                Automated = initialMember.bot;
                CourtEnd = transform.position.z < 0 ? -1 : 1;
                Frame = new PlayerFrame { position = transform.position };
            }
            All.Add(this);
            sequence = Frame.sequence;
            inputPlayback.Reset(Frame.sequence);
            BuildVisual();



            ApplyPaddleSkin();
        }
        /// <summary>Remove the actor from the registry and clear its queued pose events.</summary>
        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            All.Remove(this);
            poseEvents.Clear();
            mouse.SetCursorLock(false);
        }
        /// <summary>
        /// Reconcile rendered network state and update the player's court end, paddle, input ownership, and
        /// animated pose.
        /// </summary>
        public override void Render()
        {
            if (!renderedFrame.Equals(Frame))
            {
                Reconcile(renderedFrame, Frame);
                renderedFrame = Frame;
            }
            if (renderedEnd != CourtEnd)
            {
                EndChanged(renderedEnd, CourtEnd);
                renderedEnd = CourtEnd;
            }
            if (renderedSkin != PaddleSkin)
            {
                renderedSkin = PaddleSkin;
                ApplyPaddleSkin();
            }
            if (renderedOwner != IsOwner)
            {
                renderedOwner = IsOwner;
                sequence = Frame.sequence;
                ResetInput();
                if (Actor)
                    Actor.LocalHitFeedback = IsLocalHuman;
            }
            RenderClientPose();
        }
        /// <summary>Apply the paddle skin.</summary>
        void ApplyPaddleSkin()
        {
#if !UNITY_SERVER
            if (Actor && Actor.paddle)
                PickleVerse.Shop.PaddleAppearance.Attach(Actor.paddle).Apply(PaddleSkin);
#endif
        }

        /// <summary>Build the visual.</summary>
        void BuildVisual()
        {
            var settings = MultiplayerApp.Instance.Settings;
            var prefab = Female ? settings.femaleActorPrefab : settings.maleActorPrefab;
            if (!prefab)
                throw new InvalidOperationException("Missing BotMatch actor prefab in MultiplayerSettings.");
            var instance = Instantiate(prefab, transform, false);
            instance.name = "CharacterVisual";
            instance.transform.localPosition = Vector3.zero;
            instance.transform.localRotation = Quaternion.identity;
            Actor = instance.GetComponent<MatchActor>();
            if (!Actor)
                throw new InvalidOperationException("The multiplayer actor prefab must contain MatchActor.");
            foreach (var collider in instance.GetComponentsInChildren<Collider>(true))
                collider.enabled = false;
            foreach (var body in instance.GetComponentsInChildren<Rigidbody>(true))
                Destroy(body);
            foreach (var animator in instance.GetComponentsInChildren<Animator>(true))
                animator.enabled = false;
            Actor.playerId = Female ? 0 : 1;
            Actor.Initialize();
            Actor.LocalHitFeedback = IsLocalHuman;
            ResetActor(transform.position, CourtEnd);
            Actor.RefreshPose();

        }
        /// <summary>Check whether the current state allows move.</summary>
        bool CanMove()
        {
            var match = NetworkMatch.Instance;
            return match && match.Started && !match.Paused && !match.Finished &&
                !match.BetweenGames && !match.BetweenPoints && Connected;
        }
        /// <summary>Read local movement and shot controls when the actor is eligible for input.</summary>
        void Update()
        {
            if (!IsSpawned || !Actor || !MultiplayerApp.Instance)
                return;
            var match = NetworkMatch.Instance;
            if (MultiplayerCourtUI.Instance && MultiplayerCourtUI.Instance.cinematic && MultiplayerCourtUI.Instance.cinematic.OwnsPose)
                return;
            if (IsLocalHuman && CanMove() && !InputBlocked())
            {
                var local = LocalAxes();
                var axes = local * -CourtEnd;
                bool run = LocalRun();
                if (IsServer)
                {
                    serverAxes = local;
                    serverRun = run;
                }
                Actor.ObserveMovement(axes, run);
            }
            if (!IsLocalHuman)
                return;
            UpdateMouseLock(match);
            var keyboard = Keyboard.current;
            if (!CanMove() || InputBlocked())
            {
                shotInput = new LocalShotInput();
                if (MouseAim)
                    TickMouse(match, false);
                return;
            }
            bool readKeys = keyboard != null && CanReadKeyboard();
            int mask = (readKeys ? GameControls.ShotMask : 0) | (MultiplayerCourtUI.Instance ? MultiplayerCourtUI.Instance.TouchShotMask : 0), tap = readKeys ? GameControls.TapMask : 0;
            bool serve = match.WaitingServe && match.ServerTeam == Team && match.ServerIndex == Index;
            bool cancel = readKeys && GameControls.Pressed(GameAction.CancelShot);
            if (tap != 0)
                TickShot(mask | tap, cancel, serve);
            TickShot(mask, cancel, serve);
            if (MouseAim)
                TickMouse(match, true);
        }
        public bool TouchShotsEnabled => IsSpawned && IsLocalHuman && Actor && !Actor.Swinging && CanMove() && !InputBlocked();
        public bool TouchServing => IsSpawned && NetworkMatch.Instance && NetworkMatch.Instance.IsSpawned && NetworkMatch.Instance.WaitingServe &&
            NetworkMatch.Instance.ServerTeam == Team && NetworkMatch.Instance.ServerIndex == Index;
        /// <summary>Commit the touch shot.</summary>
        public void CommitTouchShot(int mask)
        {
            if (!TouchShotsEnabled)
                return;
            shotInput.Cancel();
            shotInput.Tick(0, false, TouchServing, out _);
            TickShot(mask, false, TouchServing);
            TickShot(mask & 24, false, TouchServing);
        }
        /// <summary>Track the local shot selection and commit eligible releases while respecting the swing lock.</summary>
        void TickShot(int mask, bool cancel, bool serve)
        {
            if (shotInput.Tick(mask, cancel, serve, out var local, blocked: Actor.Swinging))
            {
                pendingShotMask = shotInput.CommittedMask;
                pendingShot = local;
                var intent = BotMatchGameplayService.FromLocal(local);
                string requestId = Guid.NewGuid().ToString("N");
                if (!IsServer)
                {
                    var match = NetworkMatch.Instance;
                    Vector3 ball = match.Body ? match.Body.position : match.Ball.position;
                    float delay = PickleVerse.LocalMatch.PaddleContact.Anticipation(Actor, local, ball, match.Ball.velocity, out var predictedBall);
                    predictedShots.Add(requestId);
                    Actor.RenderNetworkSwing(local, predictedBall, delay, 0);
                    SetActiveShotKeys();
                }
                ShotServerRpc((int)intent.kind, intent.attack, intent.crossCourt, LocalAxes(), LocalRun(), requestId, Frame.motionEpoch);
            }
            if (!string.IsNullOrEmpty(shotInput.Feedback) && shotInput.Feedback != inputFeedback)
            {
                inputFeedback = shotInput.Feedback;
                var ui = FindAnyObjectByType<MultiplayerCourtUI>();
                if (ui)
                    ui.ShowAnnouncement("TỔ HỢP KHÔNG HỢP LỆ", inputFeedback, 1.25f, AnnouncementTone.Fault);
            }
        }
        /// <summary>Check whether the current state allows read keyboard.</summary>
        static bool CanReadKeyboard() => Application.isFocused ||
            InputSystem.settings.backgroundBehavior == InputSettings.BackgroundBehavior.IgnoreFocus;
        /// <summary>Check the input blocked condition for the network player.</summary>
        static bool InputBlocked() => SettingsOverlay.IsOpen || SettingsOverlay.Loading || MultiplayerCourtUI.Instance && MultiplayerCourtUI.Instance.InputBlocked;
        /// <summary>Check the local run condition for the network player.</summary>
        static bool LocalRun()
        {
            var keyboard = Keyboard.current;
            return !InputBlocked() && (MultiplayerCourtUI.Instance && MultiplayerCourtUI.Instance.TouchRun || keyboard != null && CanReadKeyboard() &&
                (GameControls.Held(GameAction.Run) || keyboard.spaceKey.isPressed && !Array.Exists(GameSettings.Current.keys, k => k == (int)Key.Space)));
        }
        /// <summary>Return the local axes for network player.</summary>
        static Vector2 LocalAxes()
        {
            var keyboard = Keyboard.current;
            if (InputBlocked())
                return Vector2.zero;
            Vector2 touch = MultiplayerCourtUI.Instance ? MultiplayerCourtUI.Instance.TouchMovement : Vector2.zero;
            if (keyboard == null || !CanReadKeyboard())
                return touch;
            return Vector2.ClampMagnitude(touch + new Vector2(
                (GameControls.Held(GameAction.Right) ? 1 : 0) - (GameControls.Held(GameAction.Left) ? 1 : 0),
                (GameControls.Held(GameAction.Forward) ? 1 : 0) - (GameControls.Held(GameAction.Backward) ? 1 : 0)), 1);
        }
        /// <summary>Capture the local player's movement and shot commands for the network input path.</summary>
        internal void CollectLocalInput(float deltaTime)
        {
            if (!IsSpawned || !IsLocalHuman || !Actor)
                return;
            if (!CanMove())
            {
                predicted.Clear();
                predictedVelocity = Vector3.zero;
                return;
            }
            var move = new Move { sequence = ++sequence, axes = LocalAxes(), run = LocalRun(), swinging = Actor.Swinging, dt = deltaTime };
            if (!IsServer)
            {
                var position = transform.position;
                Predict(ref position, ref predictedVelocity, move);
                transform.position = position;
                predicted.Add(move);
                if (predicted.Count > 150)
                    predicted.RemoveAt(0);
            }
            NetworkQualityDiagnostics.RecordInput(move.sequence, Frame.sequence, predicted.Count);
            PhotonSession.Find(Runner)?.Channel?.Input(move.sequence, move.axes, move.run);
        }
        /// <summary>Build the input payload used by the Dedicated simulation.</summary>
        public DedicatedInput CaptureDedicatedInput()
        {
            CollectLocalInput(Runner.DeltaTime);
            return new DedicatedInput { Movement = CanMove() && !InputBlocked() ? LocalAxes() : Vector2.zero,
                Running = CanMove() && !InputBlocked() && LocalRun(), Sequence = sequence };
        }
        /// <summary>Predict the position.</summary>
        void Predict(ref Vector3 position, ref Vector3 velocity, Move move)
        {
            // Match the authority's 120 Hz movement integration, rather than one large render/network step.
            float remaining = move.dt;
            while (remaining > .000001f)
            {
                float step = Mathf.Min(1f / 120f, remaining);
                MatchMovement.Step(ref position, ref velocity, move.axes * -CourtEnd, move.run,
                    move.swinging, CourtEnd, step, Actor.walkSpeed, Actor.runSpeed);
                remaining -= step;
            }
        }
        /// <summary>Move the from.</summary>
        void MoveFrom(uint seq, Vector2 axes, bool run)
        {
            if (float.IsNaN(axes.x) || float.IsNaN(axes.y) || float.IsInfinity(axes.x) || float.IsInfinity(axes.y) || seq <= lastReceived)
                return;
            if (Time.realtimeSinceStartupAsDouble - rateWindow >= 1)
            {
                rateWindow = Time.realtimeSinceStartupAsDouble;
                receivedThisWindow = 0;
            }
            if (++receivedThisWindow > 65)
                return;
            lastReceived = seq;
            serverAxes = CanMove() ? Vector2.ClampMagnitude(axes, 1) : Vector2.zero;
            serverRun = CanMove() && run;
        }
        /// <summary>Simulate the can move.</summary>
        public void Simulate(float dt, bool canMove)
        {
            if (!IsServer || !Actor)
                return;
            var channel = PhotonCommandChannel.For(Runner, ControllerPeer);
            if (PhotonSession.Find(Runner)?.IsDedicated == true && !Automated && Runner.TryGetInputForPlayer<DedicatedInput>(ControllerPeer, out var input))
                MoveFrom(input.Sequence, input.Movement, input.Running);
            bool moving = canMove && Connected;
            if (channel && !Automated && PhotonSession.Find(Runner)?.IsDedicated != true)
            {
                if (playbackChannel != channel)
                {
                    playbackChannel = channel; readPlaybackInput = channel.ReadInput;
                    inputPlayback.Reset(lastReceived);
                }
                if (channel.InputSequence > inputPlayback.Acknowledged + PhotonCommandChannel.InputHistorySize)
                {
                    // A gap beyond retained history is an explicit discontinuity, never a false ACK.
                    inputPlayback.Reset(channel.InputSequence - PhotonCommandChannel.InputHistorySize);
                    Frame = new PlayerFrame { position = Frame.position, velocity = Frame.velocity,
                        sequence = inputPlayback.Acknowledged, motionEpoch = unchecked((ushort)(Frame.motionEpoch + 1)) };
                }
                float budget = dt;
                while (budget > .000001f)
                {
                    bool available = inputPlayback.Take(budget, Runner.DeltaTime, readPlaybackInput, out var bufferedInput, out float step);
                    serverAxes = available ? Vector2.ClampMagnitude(bufferedInput.axes, 1) : Vector2.zero;
                    serverRun = available && bufferedInput.running;
                    Actor.Step(moving ? serverAxes * -CourtEnd : Vector2.zero, moving && serverRun, step, moving);
                    budget -= step;
                }
                lastReceived = inputPlayback.Acknowledged;
            }
            else Actor.Step(moving ? serverAxes * -CourtEnd : Vector2.zero, moving && serverRun, dt, moving);
            // MatchActor owns its child root; publish its position on the NetworkObject root.
            var position = Actor.transform.position;
            transform.position = position;
            Actor.transform.localPosition = Vector3.zero;
            Frame = new PlayerFrame
            {
                motionEpoch = Frame.motionEpoch,
                position = position,
                velocity = Actor.Velocity,
                sequence = lastReceived,
                movement = moving ? serverAxes : Vector2.zero,
                running = moving && serverRun
            };
        }
        /// <summary>Set the automated input.</summary>
        public void SetAutomatedInput(Vector2 worldMovement, bool run)
        {
            if (!IsServer)
                return;
            serverAxes = Vector2.ClampMagnitude(worldMovement, 1) * -CourtEnd;
            serverRun = run;
        }
        /// <summary>Process shot from and update the server axes.</summary>
        void ShotFrom(int kind, bool attack, bool crossCourt, Vector2 axes, bool run, string requestId, int epoch) =>
            ShotFrom(new ShotIntent { kind = (ShotKind)kind, attack = attack, crossCourt = crossCourt }, axes, run, requestId, epoch);
        /// <summary>Validate a shot request from the controlling peer and ask the match to swing.</summary>
        void ShotFrom(ShotIntent intent, Vector2 axes, bool run, string requestId, int epoch)
        {
            if (epoch != Frame.motionEpoch || !receivedShots.Add(requestId)) return;
            int kind = (int)intent.kind;
            if (kind < 1 || kind > (int)ShotKind.Punch || !CanMove() || !Actor || float.IsNaN(axes.x) || float.IsNaN(axes.y) || float.IsInfinity(axes.x) || float.IsInfinity(axes.y))
            {
                RejectShotClientRpc(requestId, epoch);
                return;
            }
            // Select the contact pose against the same movement snapshot as the shot.
            // Later movement packets update locomotion without cancelling this strike.
            serverAxes = Vector2.ClampMagnitude(axes, 1);
            serverRun = run;
            Actor.ObserveMovement(serverAxes * -CourtEnd, run);
            if (NetworkMatch.Instance?.TrySwing(this, intent, requestId) != true)
                RejectShotClientRpc(requestId, epoch);
        }
        /// <summary>Adjust local prediction to the authoritative network state.</summary>
        void Reconcile(PlayerFrame old, PlayerFrame frame)
        {
            if (!IsOwner || IsServer || !Actor)
                return;
            if (old.motionEpoch != frame.motionEpoch)
            {
                ResetInput(); visualCorrection = Vector3.zero;
                sequence = Math.Max(sequence, frame.sequence);
                transform.position = frame.position; predictedVelocity = frame.velocity;
                return;
            }
            if (frame.sequence < old.sequence) return;
            predicted.RemoveAll(move => move.sequence <= frame.sequence);
            var position = frame.position;
            var velocity = frame.velocity;
            foreach (var move in predicted)
                Predict(ref position, ref velocity, move);
            var correction = transform.position - position;
            visualCorrection = Vector3.ClampMagnitude(visualCorrection + correction, 1.5f);
            NetworkQualityDiagnostics.RecordCorrection(correction.magnitude, predicted.Count, sequence, frame.sequence);
            transform.position = position;
            predictedVelocity = velocity;
        }
        /// <summary>Apply the new court end to the network actor and its local presentation.</summary>
        void EndChanged(int old, int end)
        {
            transform.rotation = Quaternion.Euler(0, end < 0 ? 0 : 180, 0);
            if (Actor)
            {
                Actor.end = end;
                Actor.transform.localRotation = Quaternion.identity;
            }
        }
        /// <summary>Reset the actor.</summary>
        void ResetActor(Vector3 position, int end)
        {
            poseEvents.Clear();
            predictedShots.Clear();
            transform.position = position;
            transform.rotation = Quaternion.Euler(0, end < 0 ? 0 : 180, 0);
            if (!Actor)
                return;
            Actor.ResetAt(position, end);
            Actor.transform.localPosition = Vector3.zero;
            Actor.transform.localRotation = Quaternion.identity;
        }
        /// <summary>Teleport the position.</summary>
        public void Teleport(Vector3 position)
        {
            if (!IsServer)
                return;
            int end = position.z < 0 ? -1 : 1;
            CourtEnd = end;
            ResetInput();
            inputPlayback.Reset(lastReceived);
            ResetActor(position, end);
            Actor.RefreshPose();
            Frame = new PlayerFrame { position = position, sequence = lastReceived, motionEpoch = unchecked((ushort)(Frame.motionEpoch + 1)) };
            TeleportClientRpc(position, lastReceived, end);
        }
        /// <summary>Teleport the effect.</summary>
        void TeleportEffect(Vector3 position, uint acknowledged, int end)
        {
            if (IsServer)
                return;
            ResetInput();
            sequence = Math.Max(sequence, acknowledged);
            ResetActor(position, end);
            Actor.RefreshPose();
        }
        /// <summary>
        /// Start the swing animation and store the active shot parameters. <paramref name="contactDelay"/> is the time
        /// from now to the contact; a positive <paramref name="lead"/> (<see cref="SwingLead"/>) starts the swing that far
        /// in, as the player began it on their screen, and the clients see it from that earlier start.
        /// </summary>
        public bool BeginSwing(ShotIntent intent, Vector3 predictedBall, float contactDelay = -1, string requestId = "", float lead = 0)
        {
            var local = BotMatchGameplayService.ToLocal(intent);
            float delay = contactDelay, elapsed = 0;
            if (lead > 0 && contactDelay >= 0 && local.kind != PickleVerse.LocalMatch.ShotKind.Serve)
                (delay, elapsed) = SwingLead.Schedule(contactDelay, lead, local.ContactDelay);
            if (!IsServer || !Actor || !Actor.Swing(local, predictedBall, delay, elapsed))
                return false;
            authoritativeShotId = requestId;
            SetActiveShotKeys();
            SwingClientRpc((int)intent.kind, intent.attack, intent.crossCourt, predictedBall, Actor.ContactDelay, Runner.SimulationTime - Actor.SwingTime, requestId, Frame.motionEpoch);
            return true;
        }
        /// <summary>The swing lead for this player's shots: their round trip plus the view allowance, 0 for bots.</summary>
        public float ShotLead() => IsServer && Runner.IsServer && !Automated && !IsLocalHuman && ControllerPeer != PlayerRef.None
            ? SwingLead.Lead(Runner.GetPlayerRtt(ControllerPeer)) : 0;
        /// <summary>Set the active shot keys.</summary>
        void SetActiveShotKeys()
        {
            var shot = Actor.Intent;
            if (IsLocalHuman && pendingShotMask != 0 && pendingShot.kind == shot.kind && pendingShot.power == shot.power && pendingShot.cross == shot.cross)
                activeShotMask = pendingShotMask;
            else activeShotMask = (shot.kind == PickleVerse.LocalMatch.ShotKind.Drop ? 3 : shot.kind == PickleVerse.LocalMatch.ShotKind.Smash ? 5 : shot.kind == PickleVerse.LocalMatch.ShotKind.Reset ? 6 : shot.kind == PickleVerse.LocalMatch.ShotKind.Dink ? 2 : shot.kind == PickleVerse.LocalMatch.ShotKind.Volley ? 4 : 1) | (shot.power ? 8 : 0) | (shot.cross ? 16 : 0);
            pendingShotMask = 0;
        }
        /// <summary>Close the current paddle contact window after the swing resolves.</summary>
        public void ConsumeContact(bool volley, Vector3? position = null, bool successful = true, Vector3 velocity = default)
        {
            if (!IsServer || !Actor)
                return;
            Vector3 contact = position ?? Actor.paddleFace.position;
            Actor.ConsumeContact(volley, contact, successful);
            ContactClientRpc(volley, contact, successful, velocity, Runner.SimulationTime, (byte)Actor.LastContactGrade, authoritativeShotId, Frame.motionEpoch);
        }
        /// <summary>Split the step.</summary>
        public void SplitStep()
        {
            if (!IsServer || !Actor)
                return;
            Actor.SplitStep();
            SplitStepClientRpc();
        }
        /// <summary>Play the authoritative player reaction locally and replicate it to the clients.</summary>
        public void React(bool won, bool matchOver = false)
        {
            if (!IsServer || !Actor)
                return;
            Actor.Reaction(won, matchOver);
            ReactClientRpc(won, matchOver);
        }
        /// <summary>Handle application focus changes for the network player and update the shot input.</summary>
        void OnApplicationFocus(bool focused)
        {
            if (!focused)
            {
                shotInput = new LocalShotInput();
                mouse.Cancel();
            }
        }
        /// <summary>Clear pending input when ownership, focus, or gameplay state changes.</summary>
        public void ResetInput()
        {
            visualCorrection = Vector3.zero;
            shotInput = new LocalShotInput();
            mouse.Cancel();
            serverAxes = Vector2.zero;
            serverRun = false;
            activeShotMask = pendingShotMask = 0;
            if (IsLocalHuman && MultiplayerCourtUI.Instance)
                MultiplayerCourtUI.Instance.ClearTouch();
            inputFeedback = "";
            predicted.Clear();
            predictedVelocity = Vector3.zero;
        }
    }
}
