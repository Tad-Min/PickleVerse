// Mục đích tệp: hỏi và trả lời việc đổi vị trí trong phòng riêng, hiện trên bảng "Đổi vị trí" của màn phòng.
// Nhóm chức năng: kết nối phòng, đồng bộ trận đấu và xử lý luồng nhiều người chơi. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using System;
using System.Collections.Generic;
using System.Linq;
using PickleVerse.Settings;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace PickleVerse.Multiplayer.UI
{
    public sealed partial class PlayMultiplayerPresenter
    {
        enum PositionDialogKind { None, Confirm, Incoming, Feedback }

        PhotonSession positionRoom;
        RoomMember positionDraft;
        int positionDraftEpoch;
        string positionRequestId, positionTargetName, positionResponseId, positionFeedback;
        double positionAckDeadline, positionShownAt;
        bool positionDialogDeferred;
        GameObject previousSelection;
        UiParts positionActions;
        PositionDialogKind positionDialogKind;
        string positionDialogId;
        UiParts PositionBoard => Panel.Part("Swap Board");

        string PositionSwapNotice => positionRequestId != null ? "Đang chờ phản hồi đổi vị trí…" :
            state.IsCaptain && positionRoom?.Data.positionSwap != null ? "Đang có yêu cầu đổi vị trí trong phòng." : null;

        bool CanAskForPosition => positionRoom != null && positionRoom.Data.positionSwap == null && positionRequestId == null;
        /// <summary>Start a request from the button on another player's card; the player confirms it first.</summary>
        void AskForPosition(string player)
        {
            if (!CanAskForPosition || !CanShowPositionDialog)
                return;
            positionDraft = state.Members().FirstOrDefault(member => member.id == player && member.id != state.PlayerId);
            positionDraftEpoch = positionRoom.Data.positionEpoch;
            Refresh();
        }

        bool CanShowPositionDialog => state != null && !state.Busy &&
            !SettingsOverlay.IsOpen && !SettingsOverlay.Loading && !SceneLoading.IsBlocking &&
            RoomInvitationsRuntime.Instance?.Responding != true &&
            (!FrontEndModalInput.IsOpen || FrontEndModalInput.IsOwnedBy(this));

        /// <summary>Refresh the position dialog.</summary>
        void RefreshPositionDialog(List<RoomMember> members)
        {
            var room = MultiplayerApp.Instance?.Room;
            if (!isActiveAndEnabled || initializing || returningToModes || !state.Custom || state.State != FlowState.WaitingRoom ||
                room == null || room.Closing || !room.Runner || !room.Runner.IsRunning || room.Data.phase != "idle" || SceneLoading.IsBlocking)
            {
                ResetPositionDialog();
                return;
            }
            if (positionRoom != room)
            {
                ResetPositionDialog();
                positionRoom = room;
            }

            var data = room.Data;
            var offer = data.positionSwap;
            if (positionRequestId != null)
            {
                if (data.positionSwapResults?.TryGetValue(state.PlayerId, out var result) == true && result.id == positionRequestId)
                {
                    positionFeedback = result.status switch
                    {
                        RoomPositionSwapStatus.Accepted => null,
                        RoomPositionSwapStatus.Declined => $"{positionTargetName} không đồng ý đổi vị trí.",
                        RoomPositionSwapStatus.Expired => "Yêu cầu đổi vị trí đã hết hạn.",
                        RoomPositionSwapStatus.Busy => "Đang có yêu cầu đổi vị trí khác trong phòng.",
                        RoomPositionSwapStatus.Unavailable => "Người chơi được chọn đã rời phòng.",
                        _ => "Yêu cầu đổi vị trí đã hủy vì phòng có thay đổi."
                    };
                    positionRequestId = null;
                    positionAckDeadline = 0;
                }
                else if (offer?.id == positionRequestId && offer.requesterId == state.PlayerId)
                    positionAckDeadline = 0;
                else if (positionAckDeadline == 0 || positionDraftEpoch != data.positionEpoch ||
                    Time.realtimeSinceStartupAsDouble >= positionAckDeadline)
                {
                    positionFeedback = positionAckDeadline == 0 || positionDraftEpoch != data.positionEpoch
                        ? "Yêu cầu đổi vị trí đã hủy vì phòng có thay đổi."
                        : "Phòng chưa nhận được yêu cầu đổi vị trí. Vui lòng thử lại.";
                    positionRequestId = null;
                    positionAckDeadline = 0;
                }
            }

            if (positionDraft != null && (offer != null || positionDraftEpoch != data.positionEpoch ||
                members.All(member => member.id != positionDraft.id)))
                positionDraft = null;
            if (positionResponseId != offer?.id)
                positionResponseId = null;

            if (offer != null && offer.targetId == state.PlayerId)
            {
                string sender = members.FirstOrDefault(member => member.id == offer.requesterId)?.name ?? "Người chơi";
                ShowPositionDialog(PositionDialogKind.Incoming, offer.id,
                    $"{sender} muốn đổi vị trí với bạn.", "Đồng ý", "Không");
            }
            else if (positionDraft != null)
                ShowPositionDialog(PositionDialogKind.Confirm, positionDraft.id,
                    $"Gửi yêu cầu đổi vị trí tới {positionDraft.name}?", "Gửi", "Hủy");
            else if (positionFeedback != null)
                ShowPositionDialog(PositionDialogKind.Feedback, null, positionFeedback, "Đóng", null);
            else
            {
                positionDialogDeferred = false;
                HidePositionDialog();
            }
        }

        /// <summary>Update the position dialog.</summary>
        void UpdatePositionDialog()
        {
            bool visible = PositionBoard.gameObject.activeSelf;
            if (visible && positionDialogKind == PositionDialogKind.Incoming)
                PositionBoard.Fill("Swap Time", 1 - (float)((Time.realtimeSinceStartupAsDouble - positionShownAt) / PhotonRoomState.PositionResponseSeconds));
            if ((positionRoom != null && positionRoom != MultiplayerApp.Instance?.Room) ||
                (positionDialogDeferred && CanShowPositionDialog) || (visible && !CanShowPositionDialog) ||
                (positionAckDeadline > 0 && Time.realtimeSinceStartupAsDouble >= positionAckDeadline))
            {
                Refresh();
                return;
            }
            if (visible && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                ActOnPositionDialog(false);
        }

        /// <summary>Process act on position dialog and refresh the displayed state.</summary>
        void ActOnPositionDialog(bool primary)
        {
            if (!FrontEndModalInput.IsOwnedBy(this) || !CanShowPositionDialog || positionRoom == null || positionRoom != MultiplayerApp.Instance?.Room)
                return;
            if (positionDialogKind == PositionDialogKind.Confirm)
            {
                var target = positionDraft;
                positionDraft = null;
                if (primary && target != null)
                {
                    positionRequestId = Guid.NewGuid().ToString("N");
                    positionTargetName = target.name;
                    positionAckDeadline = Time.realtimeSinceStartupAsDouble + PhotonRoomState.PositionRequestArrivalSeconds + 2;
                    try { rooms.RequestPositionSwap(positionRequestId, target.id, positionDraftEpoch); }
                    catch (InvalidOperationException error)
                    {
                        positionRequestId = null;
                        positionAckDeadline = 0;
                        positionFeedback = error.Message;
                    }
                }
            }
            else if (positionDialogKind == PositionDialogKind.Incoming)
            {
                if (positionResponseId != null)
                    return;
                positionResponseId = positionDialogId;
                try { rooms.RespondToPositionSwap(positionResponseId, primary); }
                catch (InvalidOperationException error)
                {
                    positionResponseId = null;
                    MultiplayerApp.Instance.SetNotice(error.Message);
                }
            }
            else if (positionDialogKind == PositionDialogKind.Feedback)
                positionFeedback = null;
            Refresh();
        }

        void ShowPositionDialog(PositionDialogKind kind, string id, string message, string primary, string secondary)
        {
            positionDialogDeferred = !CanShowPositionDialog || !FrontEndModalInput.TryAcquire(this);
            if (positionDialogDeferred)
            {
                HidePositionDialog();
                return;
            }
            var board = PositionBoard;
            bool opening = !board.gameObject.activeSelf;
            bool changed = opening || kind != positionDialogKind || id != positionDialogId;
            if (opening && EventSystem.current)
                previousSelection = EventSystem.current.currentSelectedGameObject;
            positionDialogKind = kind;
            positionDialogId = id;
            Panel.Show("Swap Board", true);
            board.Text("Swap Message", message);
            board.Show("Swap Time Groove", kind == PositionDialogKind.Incoming);
            if (changed)
            {
                positionShownAt = Time.realtimeSinceStartupAsDouble;
                RenewPositionActions(primary, secondary);
            }
            positionActions.Press("Swap Yes").interactable = positionActions.Press("Swap No").interactable = positionResponseId == null;
            if (changed && EventSystem.current)
                EventSystem.current.SetSelectedGameObject(positionActions.Press(secondary != null ? "Swap No" : "Swap Yes").gameObject);
        }
        /// <summary>
        /// Every question gets its own copy of the two authored buttons: a pointer still held on the previous question
        /// must not answer the one that just arrived.
        /// </summary>
        void RenewPositionActions(string primary, string secondary)
        {
            if (positionActions)
            {
                positionActions.gameObject.SetActive(false);
                Destroy(positionActions.gameObject);
            }
            var pattern = PositionBoard.Part("Swap Actions");
            pattern.gameObject.SetActive(false);
            positionActions = Instantiate(pattern, pattern.transform.parent, false);
            positionActions.name = "Swap Answer";
            positionActions.gameObject.SetActive(true);
            Label(positionActions.Click("Swap Yes", () => ActOnPositionDialog(true)), primary);
            positionActions.Show("Swap No", secondary != null);
            if (secondary != null)
                Label(positionActions.Click("Swap No", () => ActOnPositionDialog(false)), secondary);
        }

        /// <summary>Hide the position dialog.</summary>
        void HidePositionDialog()
        {
            FrontEndModalInput.Release(this);
            if (safeArea && PositionBoard.gameObject.activeSelf)
            {
                Panel.Show("Swap Board", false);
                if (EventSystem.current)
                    EventSystem.current.SetSelectedGameObject(previousSelection && previousSelection.activeInHierarchy ? previousSelection : null);
            }
            previousSelection = null;
            positionDialogKind = PositionDialogKind.None;
            positionDialogId = null;
        }

        /// <summary>Reset the position dialog.</summary>
        void ResetPositionDialog()
        {
            HidePositionDialog();
            positionRoom = null;
            positionDraft = null;
            positionRequestId = positionTargetName = positionResponseId = positionFeedback = null;
            positionAckDeadline = 0;
            positionDialogDeferred = false;
        }
    }
}
