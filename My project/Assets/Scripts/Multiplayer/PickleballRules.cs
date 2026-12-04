// Mục đích tệp: thành phần Pickleball luật chơi.
// Nhóm chức năng: kết nối phòng, đồng bộ trận đấu và xử lý luồng nhiều người chơi. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using System;
using UnityEngine;
using PickleVerse.Rules;

namespace PickleVerse.Multiplayer
{
    /// <summary>Pure host-side rally/scoring state. World court: X width, Z length, net at Z=0.</summary>
    [Serializable]
    public sealed class PickleballRules
    {
        public const float HalfWidth = 3.048f, HalfLength = 6.7056f, Kitchen = 2.1336f, BallRadius = .037f;
        public PlayMode mode;
        public int[] score = new int[2];
        public int[] games = new int[2], ends = { -1, 1 };
        public bool gameFinished, endChangeDue;
        public int GameNumber => games[0] + games[1] + (gameFinished ? 0 : 1);
        int gameFirstServer;
        bool decidingEndsChanged;
        public int servingTeam, serverIndex, serverNumber = 2, receiverIndex;
        public bool waitingServe = true, live, complete, serveFlight, awaitingServeReturn;
        public int winner = -1, lastHitTeam = -1, lastHitPlayer = -1, bounceCount, strokeCount;
        public bool[] openingBounce = new bool[2];
        // courtRight[t] identifies the teammate occupying the right service court before a serve.
        public int[] courtRight = new int[2];
        public int[] teamSizes = new int[2];
        public bool[] volleyMomentum = new bool[4];
        public string reason = "Sẵn sàng giao bóng";
        public float serverWorldX;
        public int pendingFault = -1;

        /// <summary>Create the pickleball rules from the supplied mode, team a, team b.</summary>
        public PickleballRules(PlayMode mode, int teamA = 0, int teamB = 0, int firstServer = 0)
        {
            this.mode = mode;
            servingTeam = gameFirstServer = firstServer == 1 ? 1 : 0;
            teamSizes[0] = teamA > 0 ? teamA : (int)mode;
            teamSizes[1] = teamB > 0 ? teamB : (int)mode;
            NewRally();
        }
        /// <summary>Return the side for pickleball rules.</summary>
        public static int Side(float z) => z < 0 ? 0 : 1;
        /// <summary>Return the direction in which a player faces from the selected end of the court.</summary>
        public static float Facing(int team) => team == 0 ? 1 : -1;
        /// <summary>Return the team facing for pickleball rules.</summary>
        public float TeamFacing(int team) => -ends[team];
        /// <summary>Compute the team for the supplied pickleball rules.</summary>
        int TeamAt(float z) => z * ends[0] >= 0 ? 0 : 1;
        /// <summary>Check the in kitchen condition for the feet.</summary>
        public static bool InKitchen(Vector3 feet, float radius = .13f) => Mathf.Abs(feet.z) <= Kitchen + radius && Mathf.Abs(feet.x) <= HalfWidth + radius;
        public bool RightServe => teamSizes[servingTeam] == 2 ? serverIndex == courtRight[servingTeam] : score[servingTeam] % 2 == 0;
        public string ScoreCall => mode == PlayMode.Doubles ? $"{score[servingTeam]}–{score[1 - servingTeam]}–{serverNumber}" : $"{score[servingTeam]}–{score[1 - servingTeam]}";
        /// <summary>Process new rally and update the waiting serve.</summary>
        public void NewRally()
        {
            if (complete || gameFinished)
                return;
            waitingServe = true;
            live = serveFlight = awaitingServeReturn = false;
            pendingFault = -1;
            lastHitTeam = lastHitPlayer = -1;
            bounceCount = strokeCount = 0;
            openingBounce[0] = openingBounce[1] = false;
            Array.Clear(volleyMomentum, 0, volleyMomentum.Length);
            if (mode == PlayMode.Doubles)
            {
                // Teammates switch courts only after scoring. The second server stays
                // on their existing court; after side-out the player on the right serves first.
                receiverIndex = teamSizes[1 - servingTeam] == 1 ? 0 : RightServe ? courtRight[1 - servingTeam] : 1 - courtRight[1 - servingTeam];
                if (teamSizes[servingTeam] == 1)
                    serverIndex = 0;
            }
            else receiverIndex = serverIndex = 0;
            serverWorldX = (RightServe ? 1 : -1) * TeamFacing(servingTeam) * HalfWidth * .5f;
            reason = "Giao bóng: " + ScoreCall;
        }
        /// <summary>Check the serve condition for the team.</summary>
        public bool Serve(int team, int index, Vector3 feet, Vector3 contact, Vector3 paddleHead, Vector3 wrist, Vector3 paddleVelocity, bool? legalFeet = null)
        {
            if (!waitingServe || complete || team != servingTeam || index != serverIndex)
                return false;
            bool right = feet.x * TeamFacing(team) > 0;
            bool approximateFeet = TeamAt(feet.z) == team && Mathf.Abs(feet.z) >= HalfLength + .13f && Mathf.Abs(feet.x) <= HalfWidth - .13f && Mathf.Abs(feet.x) >= .13f && right == RightServe;
            if (!(legalFeet ?? approximateFeet))
            {
                Fault(team, "Lỗi chân giao bóng");
                return false;
            }
            if (contact.y > 1.05f || contact.y < .15f || paddleHead.y > wrist.y + .015f || paddleVelocity.y <= 0)
            {
                Fault(team, "Giao bóng phải đánh từ thấp lên, dưới eo");
                return false;
            }
            waitingServe = false;
            live = serveFlight = awaitingServeReturn = true;
            lastHitTeam = team;
            lastHitPlayer = team * 2 + index;
            strokeCount = 1;
            bounceCount = 0;
            reason = "Bóng đang chơi";
            return true;
        }
        /// <summary>Check the hit condition for the team.</summary>
        public bool Hit(int team, int index, Vector3 feet, Vector3 ball, ShotKind kind, bool? feetInKitchen = null)
        {
            if (!live || complete)
                return false;
            bool volley = bounceCount == 0;
            if (team == lastHitTeam)
            {
                Fault(team, "Đồng đội chạm bóng liên tiếp");
                return false;
            }
            bool returningAcrossNet = bounceCount > 0 && team == 1 - lastHitTeam;
            if (ball.z * TeamFacing(team) > -BallRadius && !returningAcrossNet)
            {
                Fault(team, "Chạm bóng trước khi qua lưới hoàn toàn");
                return false;
            }
            if (awaitingServeReturn && index != receiverIndex)
            {
                Fault(team, "Sai người nhận giao bóng");
                return false;
            }
            if (volley && !openingBounce[team])
            {
                Fault(team, "Phải để bóng nảy lần đầu mỗi bên sân");
                return false;
            }
            if (volley && (feetInKitchen ?? InKitchen(feet)))
            {
                Fault(team, "Vô lê trong vùng cấm vô lê hoặc chạm vạch");
                return false;
            }
            // A requested technique never silently changes into a different legal shot.
            if ((kind == ShotKind.Volley || kind == ShotKind.Punch || kind == ShotKind.ResetVolley) && !volley)
                return false;
            if ((kind == ShotKind.Groundstroke || kind == ShotKind.Dink || kind == ShotKind.Drop || kind == ShotKind.SpeedUp) && volley)
                return false;
            volleyMomentum[team * 2 + index] = volley;
            lastHitTeam = team;
            lastHitPlayer = team * 2 + index;
            bounceCount = 0;
            strokeCount++;
            serveFlight = awaitingServeReturn = false;
            return true;
        }
        /// <summary>Process the contact.</summary>
        public void Bounce(Vector3 contact)
        {
            if (!live || complete)
                return;
            // After a legal first bounce, any second bounce loses the rally for the receiver,
            // including a bounce outside the court. The physics contact point decides line calls.
            if (bounceCount >= 1)
            {
                Fault(1 - lastHitTeam, "Bóng nảy hai lần");
                return;
            }
            bool outside = !Court.InBounds(new CourtPoint(contact.x, contact.y, contact.z));
            if (outside)
            {
                Fault(lastHitTeam, "Bóng ngoài sân");
                return;
            }
            int side = TeamAt(contact.z);
            if (side == lastHitTeam)
            {
                Fault(lastHitTeam, "Bóng không qua sân đối phương");
                return;
            }
            if (serveFlight)
            {
                if (Mathf.Abs(contact.z) <= Kitchen || contact.x * Mathf.Sign(serverWorldX) > Court.LineWidth / 2f)
                {
                    Fault(servingTeam, "Giao bóng sai ô hoặc chạm vùng cấm vô lê");
                    return;
                }
                serveFlight = false;
            }
            bounceCount++;
            openingBounce[side] = true;
            if (bounceCount >= 2)
                Fault(side, "Bóng nảy hai lần");
        }
        /// <summary>Check the momentum.</summary>
        public void CheckMomentum(int team, int index, Vector3 feet, Vector3 velocity)
        {
            int slot = team * 2 + index;
            if (!volleyMomentum[slot] || complete)
                return;
            if (InKitchen(feet))
            {
                // Momentum faults can override the provisional dead-ball outcome before scoring.
                live = waitingServe = false;
                pendingFault = team;
                reason = "Đà vô lê đưa người vào vùng cấm vô lê";
                volleyMomentum[slot] = false;
                return;
            }
            // Balance is restored only once motion towards the NVZ has stopped.
            if (velocity.z * TeamFacing(team) <= .05f)
                volleyMomentum[slot] = false;
        }
        /// <summary>Record a body-contact fault for the specified team while a rally is live.</summary>
        public void BodyContact(int team)
        {
            if (live)
                Fault(team, "Bóng chạm người");
        }
        /// <summary>Check the actor momentum.</summary>
        public void CheckActorMomentum(int team, int index, bool momentum, bool inKitchen)
        {
            volleyMomentum[team * 2 + index] = momentum;
            if (momentum && inKitchen && !complete)
            {
                live = waitingServe = false;
                pendingFault = team;
                reason = "Đà vô lê đưa người vào vùng cấm vô lê";
                volleyMomentum[team * 2 + index] = false;
            }
        }
        /// <summary>Update the waiting serve for pickleball rules.</summary>
        public void Fault(int losingTeam, string message)
        {
            if (complete || pendingFault >= 0 || losingTeam < 0 || losingTeam > 1 || (!live && !waitingServe))
                return;
            live = waitingServe = false;
            pendingFault = losingTeam;
            reason = message;
        }
        /// <summary>Settle the rally.</summary>
        public void SettleRally()
        {
            if (pendingFault < 0 || HasMomentum() || complete || gameFinished)
                return;
            endChangeDue = false;
            int losingTeam = pendingFault;
            pendingFault = -1;
            int winningTeam = 1 - losingTeam;
            if (winningTeam == servingTeam)
            {
                score[servingTeam]++;
                if (teamSizes[servingTeam] == 2)
                    courtRight[servingTeam] = 1 - courtRight[servingTeam];
                if (score[servingTeam] >= 11 && score[servingTeam] - score[1 - servingTeam] >= 2)
                {
                    gameFinished = true;
                    games[servingTeam]++;
                    if (games[servingTeam] == 2)
                    {
                        complete = true;
                        winner = servingTeam;
                    }
                }
            }
            else if (teamSizes[servingTeam] == 2 && serverNumber == 1)
            {
                serverNumber = 2;
                serverIndex = 1 - serverIndex;
            }
            else
            {
                servingTeam = winningTeam;
                serverNumber = mode == PlayMode.Doubles ? 1 : 2;
                serverIndex = teamSizes[servingTeam] == 2 ? courtRight[servingTeam] : 0;
            }
            if (!gameFinished && GameNumber == 3 && !decidingEndsChanged && Math.Max(score[0], score[1]) >= 6)
            {
                decidingEndsChanged = true;
                endChangeDue = true;
            }
        }
        /// <summary>Swap the ends.</summary>
        public void SwapEnds()
        {
            ends[0] *= -1;
            ends[1] *= -1;
            endChangeDue = false;
        }
        /// <summary>Process next game and update the game first server.</summary>
        public void NextGame()
        {
            if (!gameFinished || complete)
                return;
            SwapEnds();
            gameFirstServer = 1 - gameFirstServer;
            servingTeam = gameFirstServer;
            score[0] = score[1] = 0;
            courtRight[0] = courtRight[1] = 0;
            serverIndex = receiverIndex = 0;
            serverNumber = 2;
            gameFinished = false;
            NewRally();
        }
        /// <summary>Check whether the pickleball rules has the momentum.</summary>
        bool HasMomentum() => Array.Exists(volleyMomentum, m => m);
        /// <summary>Forfeit the team.</summary>
        public void Forfeit(int team, string message)
        {
            if (!complete)
            {
                complete = true;
                live = waitingServe = false;
                winner = 1 - team;
                reason = message;
            }
        }
    }
}
