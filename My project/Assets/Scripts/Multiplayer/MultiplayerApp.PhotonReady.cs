// Mục đích tệp: thành phần nhiều người chơi App Photon Ready.
// Nhóm chức năng: kết nối phòng, đồng bộ trận đấu và xử lý luồng nhiều người chơi. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using PickleVerse.Multiplayer.Services;
using PickleVerse.Progression;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PickleVerse.Multiplayer
{
    public sealed partial class MultiplayerApp
    {
        public bool ReadyCheckActive => stagingRequest != null && State == FlowState.Connecting && readyTicket?.phase == "PREPARING";
        public bool ReadyCheckAccepted => readyTicket?.accepted == true;
        /// <summary>Everyone accepted and the court is being prepared: the ready check plays its finale and stays until the loading screen.</summary>
        public bool ReadyCheckApproved => stagingRequest != null && State == FlowState.Connecting && readyTicket?.allAccepted == true;

        public bool ReadyCheckBusy => savingReady;
        public int ReadyConfirmationSeconds => ProgressionRuntime.Instance.Snapshot.catalog.matchmaking.readyConfirmationSeconds;
        public float ReadySeconds => ReadyCheckActive ? Mathf.Max(0, (float)(serverReadyUntil - Time.realtimeSinceStartupAsDouble)) : 0;
        public bool CanAcceptMatch => ReadyCheckActive && ReadySeconds > 0 && !savingReady && !ReadyCheckAccepted;
        public int ReadyCount => readyTicket?.roster?.members.Count(member => member.ready) ?? 0;

        /// <summary>Record the player's acceptance of the current online match offer.</summary>
        public async Task AcceptMatchAsync()
        {
            if (!CanAcceptMatch)
                return;
            savingReady = true;
            Changed?.Invoke();
            try
            {
                await ReadReadyAsync(true);
            }
            catch (Exception error)
            {
                if (error is not OperationCanceledException)
                    SetNotice(error.Message);
            }
            finally
            {
                savingReady = false;
                Changed?.Invoke();
            }
        }
        /// <summary>Decline the current match offer and leave the associated staging flow.</summary>
        public async Task DeclineMatchAsync()
        {
            if (savingReady || ReadyCheckAccepted) return;
            declineRequested = true;
            await Safe(CancelSearchAsync());
        }
        /// <summary>Handle a failed ready check and leave the rejected match staging flow.</summary>
        async Task RejectedMatchAsync(string message)
        {
            bool partyRetries = !declineRequested && !Custom && partyConfirmed;
            bool retry = partyRetries && IsCaptain;
            await CancelSearchAsync(notifyParty: !partyRetries);
            if (!retry)
                SetNotice(message);
            else
            {
                await FindAsync();
                SetNotice("Trận trước đã hủy. Đang tìm trận khác…");
            }
        }

        /// <summary>Poll the ready check and open the court once the accepted match is ready.</summary>
        async Task AdvanceOfferAsync()
        {
            working = true;
            int generation = operation;
            try
            {
                var ticket = await ReadReadyAsync(false);
                bool stagingLost = Match == null || !Match.Runner || !Match.Runner.IsRunning || Match.Data.phase == "rejected";
                if (ticket.phase == "CANCELLED" || stagingLost && !ticket.allAccepted && ticket.phase != "PLAYING")
                {
                    await RejectedMatchAsync("Lượt xác nhận đã kết thúc. Bạn có thể tìm trận lại.");
                    return;
                }
                if (ticket.phase == "WAITING_CAPACITY")
                {
                    connectingUntil = Time.realtimeSinceStartupAsDouble + 30;
                    SetNotice("Máy chủ đang bận • Đang chờ chỗ thi đấu…");
                    return;
                }
                if (!ticket.allAccepted && ticket.phase != "PLAYING")
                {
                    connectingUntil = Time.realtimeSinceStartupAsDouble + ReadySeconds + 10;
                    SetNotice("Đã tìm thấy trận • Xác nhận để tham gia.");
                    return;
                }
                if (ticket.phase != "PLAYING")
                    await StartOnlineMatchAsync();
                await LoadAcceptedCourtAsync(generation);
            }
            catch (OperationCanceledException) when (generation != operation) { }
            catch (Exception error)
            {
                if (generation != operation) return;
                if (courtLoading || Time.realtimeSinceStartupAsDouble > connectingUntil)
                    await Safe(ReturnToRoomAsync(error.Message));
                else if (error is PickleVerse.Services.Api.ApiException api && api.StatusCode == 409)
                    await Safe(RejectedMatchAsync(error.Message));
                else
                    SetNotice(error.Message);
            }
            finally
            {
                nextReadyPoll = Time.realtimeSinceStartupAsDouble + .6;
                working = false;
            }
        }

        /// <summary>Load the court scene for the ready match and synchronize the local transition.</summary>
        async Task LoadAcceptedCourtAsync(int generation)
        {
            await StopBrowser();
            await ProgressionRuntime.Instance.ReloadAsync();
            if (generation != operation) return;
            connectingUntil = Time.realtimeSinceStartupAsDouble + 120;
            courtLoading = true;
            SetNotice("Mọi người đã xác nhận • Đang tải sân…");
            if (onlineAuthorityMode == "dedicated")
            {
                using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(120));
                await ConnectDedicatedAsync(Roster.matchId, cancellation: timeout.Token);
                return;
            }
            if (Match == null || !Match.Runner || !Match.Runner.IsRunning || Match.Data.phase == "rejected")
                throw new InvalidOperationException("Mất kết nối phòng đấu trước khi tải sân.");
            PickleVerse.Settings.SceneLoading.BeginExternal("MultiplayerCourt");
            if (Match.IsHost)
            {
                Match.Lobby.Command("load", "");
                await Match.Runner.LoadScene(Fusion.SceneRef.FromPath(MultiplayerSceneConfiguration.CourtPath), LoadSceneMode.Single);
            }
        }
    }
}
