// Mục đích tệp: thành phần Surrender Panel.
// Nhóm chức năng: kết nối phòng, đồng bộ trận đấu và xử lý luồng nhiều người chơi. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using System;
using PickleVerse.Audio;
using PickleVerse.Settings;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PickleVerse.Multiplayer
{
    /// <summary>What the box needs to know about the running match.</summary>
    public interface ISurrenderCourt
    {
        bool CanSurrender { get; }
        string LocalPlayer { get; }
        MatchRoster Roster { get; }
        /// <summary>The human who has to agree as well, or null when the local player decides alone.</summary>
        RoomMember SurrenderPartner { get; }
        SurrenderRequest Surrender { get; }
        /// <summary>Request a surrender vote when the local participant may surrender.</summary>
        void AskToSurrender();
        /// <summary>Agree the to surrender.</summary>
        void AgreeToSurrender();
        /// <summary>Decline the to surrender.</summary>
        void RefuseToSurrender();
    }

    /// <summary>
    /// The confirmation box of "Đầu hàng". The player who pressed the button gets it in the middle of the court; the
    /// doubles partner gets it as a card on the right, because the rally goes on while they decide. Nothing here locks
    /// the controls or takes the keyboard focus, so a shot key can never answer the question.
    /// </summary>
    public sealed class SurrenderPanel : MonoBehaviour
    {
        public enum View { Hidden, Ask, Partner, Waiting, Notice, Leave }

        /// <summary>Seconds without an answer of the server before the box says so.</summary>
        public const float AnswerSeconds = 6, NoticeSeconds = 3.5f;

        public View Current { get; private set; }
        /// <summary>Opened by this player and not answered yet: Esc closes it instead of opening the settings.</summary>
        public bool CanCancel => Current == View.Ask || Current == View.Leave;
        /// <summary>A box with buttons to answer is open, so mouse controls give the cursor back for it.</summary>
        public bool NeedsPointer => Current == View.Ask || Current == View.Partner || Current == View.Leave;

        static readonly string[] Boxes = { "Question", "Card", "Notice" };
        UiParts parts, box;
        ISurrenderCourt match;
        Action leave;
        bool answered;
        int seen;
        double sentAt = -1, noticeUntil, dismissedUntil;
        int shownSecond = -1;
        /// <summary>The clock of <see cref="SurrenderRequest.ClosesAt"/>; tests replace it.</summary>
        public Func<double> Clock = () => Time.realtimeSinceStartupAsDouble;

        public Button AcceptButton => Box.Press("Accept");
        public Button RefuseButton => Box.Press("Refuse");
        public string TitleText => Box.Find("Title") ? Box.Label("Title").text : "";
        public string BodyText => Box.Label("Body").text;
        public string CountdownText => Box.Find("Countdown") && Box.Find("Time").gameObject.activeSelf ? Box.Label("Countdown").text : "";
        public RectTransform Card => (RectTransform)Box.transform;
        UiParts Parts
        {
            get
            {
                if (!parts)
                {
                    parts = GetComponent<UiParts>();
                    BindAnswers();
                }
                return parts;
            }
        }
        /// <summary>The paper in the middle, the card of the partner on the right, or the short note there.</summary>
        UiParts Box => box ? box : box = Parts.Part(Boxes[0]);

        void Awake() => Hide();
        void BindAnswers()
        {
            foreach (string name in new[] { "Question", "Card" })
            {
                var answers = parts.Part(name);
                answers.Click("Accept", Accept);
                answers.Click("Refuse", Refuse);
                // A shot key must never answer the question.
                answers.Press("Accept").navigation = answers.Press("Refuse").navigation = new Navigation { mode = Navigation.Mode.None };
            }
        }

        // ------------------------------------------------------------------------------------------ actions
        /// <summary>The player pressed "Đầu hàng".</summary>
        public void Ask(ISurrenderCourt current)
        {
            if (current == null || !current.CanSurrender || Current != View.Hidden && Current != View.Notice)
                return;
            match = current;
            answered = false;
            sentAt = -1;
            dismissedUntil = 0;
            seen = current.Surrender.Revision;
            Show(View.Ask);
            if (current.SurrenderPartner != null)
                current.AskToSurrender();
        }

        /// <summary>The match server cannot be asked (reconnecting): leaving still needs a confirmation.</summary>
        public void AskLeave(Action confirmed)
        {
            if (Current != View.Hidden && Current != View.Notice)
                return;
            leave = confirmed;
            Show(View.Leave);
        }

        /// <summary>Cancel the surrender panel.</summary>
        public void Cancel()
        {
            if (Current == View.Leave)
                Hide();
            else if (Current != View.Hidden && Current != View.Notice)
                Refuse();
        }

        /// <summary>Accept the surrender panel.</summary>
        void Accept()
        {
            ReleaseFocus();
            if (Current == View.Leave)
            {
                var action = leave;
                Hide();
                action?.Invoke();
                return;
            }
            if (Current != View.Ask && Current != View.Partner || match == null || !match.CanSurrender)
                return;
            answered = true;
            sentAt = Clock();
            match.AgreeToSurrender();
            Show(View.Waiting);
        }

        /// <summary>Decline the surrender panel.</summary>
        void Refuse()
        {
            ReleaseFocus();
            bool tell = Current != View.Leave && match != null && match.CanSurrender && match.SurrenderPartner != null;
            Hide();
            if (!tell)
                return;
            // Messages already on the way must not bring the box back before the server confirms.
            dismissedUntil = Clock() + 2;
            match.RefuseToSurrender();
        }

        /// <summary>Release the focus.</summary>
        static void ReleaseFocus()
        {
            // A button that keeps the selection would be pressed again by Enter or Space during the rally.
            if (EventSystem.current)
                EventSystem.current.SetSelectedGameObject(null);
        }

        // ------------------------------------------------------------------------------------------ state
        /// <summary>Called every frame by the court UI.</summary>
        public void Refresh(ISurrenderCourt current, bool hidden)
        {
            if (Current == View.Leave)
            {
                var app = MultiplayerApp.Instance;
                if (!app || app.State != FlowState.Reconnecting)
                    Hide();
            }
            else if (current == null || !current.CanSurrender)
            {
                if (Current != View.Hidden)
                    Hide();
                seen = 0;
                match = null;
            }
            else
            {
                if (match != current)
                {
                    match = current;
                    seen = 0;
                    answered = false;
                    dismissedUntil = 0;
                }
                ReadRequest(current.Surrender);
                Step(current.Surrender);
            }
            bool visible = Current != View.Hidden && !hidden;
            if (Box.gameObject.activeSelf != visible)
                Box.gameObject.SetActive(visible);
        }

        /// <summary>Read the request.</summary>
        void ReadRequest(SurrenderRequest request)
        {
            if (request.Revision == seen)
                return;
            seen = request.Revision;
            string self = match.LocalPlayer;
            if (request.Open)
            {
                if (Clock() < dismissedUntil)
                    return;
                sentAt = -1;
                answered |= request.HasAgreed(self);
                if (answered)
                    Show(View.Waiting);
                else if (Current != View.Ask && Current != View.Partner)
                {
                    Show(request.Proposer == self ? View.Ask : View.Partner);
                    if (request.Proposer != self && Application.isPlaying)
                        SfxPlayer.Play(GameSfx.Countdown);
                }
                return;
            }
            answered = false;
            sentAt = -1;
            dismissedUntil = 0;
            var notice = SurrenderText.EndNotice(request.End, request.EndActor == self, Name(request.EndActor), request.EndSeconds);
            if (notice == null)
                Hide();
            else
                ShowNotice(notice);
        }

        /// <summary>Advance the surrender panel state.</summary>
        void Step(SurrenderRequest request)
        {
            double now = Clock(), left = request.ClosesAt - now;
            if (Current == View.Notice && now >= noticeUntil)
                Hide();
            bool lost = request.Open && left < -3 && Current != View.Hidden && Current != View.Notice;
            if (lost || Current == View.Waiting && sentAt >= 0 && now >= sentAt + AnswerSeconds)
            {
                answered = false;
                ShowNotice(SurrenderText.NoAnswer);
            }
            bool counting = request.Open && Current != View.Hidden && Current != View.Notice;
            if (Box.Find("Time"))
                Box.Show("Time", counting);
            if (!counting)
            {
                shownSecond = -1;
                return;
            }
            Box.Fill("Time Bar", (float)(left / SurrenderDesk.Seconds));
            int second = Mathf.Max(0, Mathf.CeilToInt((float)left));
            if (second != shownSecond)
            {
                shownSecond = second;
                Box.Text("Countdown", SurrenderText.Countdown(left));
            }
        }

        /// <summary>Return the name for surrender panel.</summary>
        string Name(string id)
        {
            string name = match?.Roster?.Find(id)?.name;
            return string.IsNullOrEmpty(name) ? "Đồng đội" : name;
        }

        // ------------------------------------------------------------------------------------------ view
        void Hide()
        {
            Current = View.Hidden;
            leave = null;
            foreach (string name in Boxes)
                Parts.Show(name, false);
        }

        void ShowNotice(string text)
        {
            noticeUntil = Clock() + NoticeSeconds;
            Show(View.Notice);
            Box.Text("Body", text);
        }

        void Show(View view)
        {
            Current = view;
            var partner = match?.SurrenderPartner;
            string partnerName = partner == null ? null : Name(partner.id);
            bool rated = match?.Roster != null && !match.Roster.custom;
            bool team = match?.Roster != null && match.Roster.mode == PlayMode.Doubles;
            bool centred = view == View.Ask || view == View.Leave || view == View.Waiting && partner == null;
            string name = view == View.Notice ? "Notice" : centred ? "Question" : "Card";
            foreach (string other in Boxes)
                Parts.Show(other, other == name);
            box = Parts.Part(name);
            shownSecond = -1;
            switch (view)
            {
                case View.Ask:
                    Set(SurrenderText.AskTitle, SurrenderText.AskBody(partnerName, team, rated), SurrenderText.Accept, SurrenderText.KeepPlaying);
                    break;
                case View.Partner:
                    Set(SurrenderText.PartnerTitle, SurrenderText.PartnerBody(Name(match.Surrender.Proposer), rated), SurrenderText.Accept, SurrenderText.Refuse);
                    break;
                case View.Waiting:
                    Set(partner == null ? SurrenderText.AskTitle : SurrenderText.WaitTitle,
                        partner == null ? SurrenderText.Sending : SurrenderText.WaitBody(partnerName), null, partner == null ? null : SurrenderText.Withdraw);
                    break;
                case View.Leave:
                    Set(SurrenderText.LeaveTitle, SurrenderText.LeaveBody, "RỜI TRẬN", "Ở LẠI");
                    break;
            }
        }

        void Set(string heading, string text, string yes, string no)
        {
            Box.Text("Title", heading);
            Box.Text("Body", text);
            Answer("Accept", yes);
            Answer("Refuse", no);
        }
        void Answer(string button, string text)
        {
            Box.Show(button, text != null);
            if (text != null)
                Box.Press(button).GetComponentInChildren<TMP_Text>(true).text = text;
        }
    }
}
