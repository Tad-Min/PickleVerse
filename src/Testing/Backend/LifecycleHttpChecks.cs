using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Entities.Enums;
using Entities.Models;
using Microsoft.EntityFrameworkCore;
using PickleVerse.Multiplayer;
using PickleVerse.Progression;
using Repositories.Context;

sealed class LifecycleHttpChecks(DbContextOptions<PickleVerseContext> options, HttpClient http, TestClock clock,
    string workerKey, Func<Guid, Task<string>> login, Action<bool, string> check)
{
    readonly FunctionalFixture fixture = new(options);
    readonly int protocol = TestSettings.Load().Dedicated.Protocol;

    public async Task Run(Guid player, string playerToken, Guid other, string otherToken)
    {
        await CompletePassingAttempt(player, playerToken);
        await CompleteFailedAttempt(other, otherToken);
        await CheckMatchStarts();
        await CheckMatchCancellation();
    }

    async Task<TrainingAttempt> StartDrill(string token, bool pass)
    {
        var started = await PostData<GameSnapshot>("api/Game/training/start", new StartTrainingRequest
        {
            RequestId = NewId(),
            LessonCode = "serve"
        }, token);
        var attempt = started.player.training.active;
        var drill = started.catalog.lessons.Single(d => d.id == attempt.lessonId);
        attempt.trials = drill.trials;
        attempt.contacts = drill.trials;
        attempt.successes = pass ? drill.trials : 0;
        attempt.seconds = 1;
        attempt.timingTotal = .1;
        return attempt;
    }

    async Task CompletePassingAttempt(Guid player, string token)
    {
        var attempt = await StartDrill(token, pass: true);
        var request = new TrainingSyncRequest { Attempts = [attempt] };
        var first = await PostData<TrainingSyncResult>("api/Game/training/sync", request, token);
        var retry = await PostData<TrainingSyncResult>("api/Game/training/sync", request, token);
        var stored = await StoredAttempt(player, attempt.id);
        check(!attempt.completed && stored.Completed && GameJson.Read<TrainingAttempt>(stored.Data).passed
            && first.Receipts.Single() is { Status: SyncItemStatus.Applied, Result: { passed: true, stars: 3, rewardTokenpad: > 0 } }
            && first.Snapshot.player.coins == first.Receipts.Single().Result!.rewardTokenpad
            && retry.Receipts.Single().Status == SyncItemStatus.Duplicate
            && retry.Snapshot.player.coins == first.Snapshot.player.coins
            && retry.Snapshot.player.levelXp == first.Snapshot.player.levelXp,
            "TC-S03-07 TR-04: the HTTP sync completes the active attempt, awards it once and reports DUPLICATE on retry");
    }

    async Task CompleteFailedAttempt(Guid player, string token)
    {
        var attempt = await StartDrill(token, pass: false);
        var result = await PostData<GameSnapshot>("api/Game/training/complete", new TrainingUpdateRequest
        {
            RequestId = NewId(),
            Attempt = attempt
        }, token);
        var stored = await StoredAttempt(player, attempt.id);
        check(!attempt.completed && stored.Completed && !GameJson.Read<TrainingAttempt>(stored.Data).passed
            && result.player.training.active is { completed: true, passed: false, rewardTokenpad: 0 }
            && result.player.coins == 0,
            "TC-S03-08 TR-05: the HTTP completion records a failed attempt without granting currency");
    }

    async Task<TrainingSessionRecord> StoredAttempt(Guid player, string attempt)
    {
        using var db = new PickleVerseContext(options);
        return await db.TrainingSessionRecords.SingleAsync(r => r.PlayerId == player && r.AttemptId == Guid.Parse(attempt));
    }

    async Task CheckMatchStarts()
    {
        var players = await Members();
        var offer = await Offer(players, verifySearchTransition: true);
        check(offer.Ticket.phase == "PREPARING" && offer.Ticket.authorityMode == "dedicated" && !offer.Ticket.allAccepted
            && offer.Ticket.readyRemainingSeconds > 0 && await Status(offer.MatchId) == MatchStatus.Preparing,
            "TC-S08-05 TR-06: a new ranked offer is PREPARING in HTTP and PostgreSQL");

        await Prepare(offer, offer.Host);
        using var early = await Post("api/Game/match/online/start", offer.HostRequest, offer.HostToken);
        check(early.StatusCode == HttpStatusCode.Conflict && await Status(offer.MatchId) == MatchStatus.Preparing,
            "TC-S08-06 TR-07: the host cannot start before the other player accepts");
        await Prepare(offer, 1 - offer.Host);
        var started = await PostData<OnlineMatchTicket>("api/Game/match/online/start", offer.HostRequest, offer.HostToken);
        check(started.phase == "PLAYING" && started.allAccepted && Guid.Parse(started.roster.matchId) == offer.MatchId
            && await Status(offer.MatchId) == MatchStatus.Playing,
            "TC-S08-06 TR-07: after both accept the same ranked offer enters PLAYING");
        await ReleaseWorker(offer);
    }

    async Task CheckMatchCancellation()
    {
        var players = await Members();
        var declined = await Offer(players);
        await Prepare(declined, 0);
        await PostData<RankedSearchTicket>("api/Game/ranked/cancel", declined.Searches[1], players[1].Token);
        await AssertCancelled(declined, "decline");

        var expired = await Offer(players);
        await Prepare(expired, 0);
        clock.Now = clock.Now.AddSeconds(Math.Ceiling(expired.Ticket.readyRemainingSeconds) + 1);
        var afterDeadline = await PostData<OnlineMatchTicket>("api/Game/match/online/offer", expired.HostRequest, expired.HostToken);
        check(afterDeadline.phase == "CANCELLED",
            $"TC-S08-07 TR-08: reading an expired offer returns CANCELLED (actual {afterDeadline.phase}, remaining {afterDeadline.readyRemainingSeconds}s)");
        await AssertCancelled(expired, "ready timeout");

        var failedStart = await Offer(players);
        await Prepare(failedStart, 0);
        await Prepare(failedStart, 1);
        await ReleaseWorker(failedStart);
        await AssertCancelled(failedStart, "worker release before start");
    }

    async Task ReleaseWorker(MatchOffer offer)
    {
        var leases = new DedicatedLeaseRepository(TestRedis.Connection, TestRedis.Settings);
        var allocation = await leases.ReadMatch(offer.MatchId.ToString("N"))
            ?? throw new InvalidOperationException("The fixture did not reserve a worker.");
        using var release = await Post("api/Server/release", new DedicatedCommand { LeaseId = allocation.LeaseId }, worker: allocation.WorkerId);
        release.EnsureSuccessStatusCode();
    }

    async Task AssertCancelled(MatchOffer offer, string reason)
    {
        using var rejected = await Post("api/Game/match/online/start", offer.HostRequest, offer.HostToken);
        using var db = new PickleVerseContext(options);
        var match = await db.Gamematches.SingleAsync(m => m.Matchid == offer.MatchId);
        var hasRating = await db.Ratingledgers.AnyAsync(r => r.Matchid == offer.MatchId);
        check(rejected.StatusCode == HttpStatusCode.Conflict && match.Status == MatchStatus.Cancelled && match.Endedat == null && !hasRating,
            $"TC-S08-07 TR-08: {reason} cancels the match, without results or Elo, and prevents a late start " +
            $"(HTTP {(int)rejected.StatusCode}, state {match.Status}, result {match.Endedat.HasValue}, rating {hasRating})");
    }

    async Task<TestPlayer[]> Members()
    {
        Guid first = await fixture.Player();
        Guid second = await fixture.Player();
        using var db = new PickleVerseContext(options);
        long orderCode = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() * 1000;
        foreach (Guid player in new[] { first, second })
            db.MembershipOrders.Add(new MembershipOrder
            {
                OrderCode = orderCode++, PlayerId = player, PaymentLinkId = player.ToString("N"), CheckoutUrl = "https://example.invalid/fixture",
                AmountVnd = 1, Status = MembershipOrder.Paid, CreatedAt = clock.Now.UtcDateTime,
                PaidAt = clock.Now.UtcDateTime, ExpiresAt = clock.Now.UtcDateTime.AddHours(1)
            });
        await db.SaveChangesAsync();
        return [new(first, await login(first)), new(second, await login(second))];
    }

    async Task<MatchOffer> Offer(TestPlayer[] players, bool verifySearchTransition = false)
    {
        string region = "test-" + NewId()[..12];
        using var registered = await Post("api/Server/poll", worker: NewId());
        registered.EnsureSuccessStatusCode();
        var searches = players.Select(_ => new RankedSearchRequest { SearchId = Guid.NewGuid(), Region = region, Protocol = protocol }).ToArray();
        var initial = await PostData<RankedSearchTicket>("api/Game/ranked/search", searches[0], players[0].Token);
        await PostData<RankedSearchTicket>("api/Game/ranked/search", searches[1], players[1].Token);
        var tickets = new RankedSearchTicket[players.Length];
        for (int i = 0; i < players.Length; i++)
            tickets[i] = await PostData<RankedSearchTicket>("api/Game/ranked/poll", searches[i], players[i].Token);
        if (tickets[0].roster is not { HumanCount: 2 } roster || roster.matchId != tickets[1].roster?.matchId)
            throw new InvalidOperationException("The fixture did not match the two ranked players.");
        if (verifySearchTransition)
            check(initial.state == MatchmakingSearchStatus.Searching && initial.roster == null
                && tickets.All(t => t.state == MatchmakingSearchStatus.Matched)
                && players.All(p => roster.Find(p.Id.ToString("N")) != null),
                "TC-S06-01: the queued player enters MATCHED and both human players receive the same roster");
        int host = Array.FindIndex(players, p => p.Id == Guid.Parse(tickets[0].hostPlayerId));
        var requests = searches.Select(s => new OnlineMatchRequest
        {
            Roster = roster, SearchId = s.SearchId.ToString("N"), Session = tickets[0].session, HostPlayerId = tickets[0].hostPlayerId
        }).ToArray();
        var ticket = await PostData<OnlineMatchTicket>("api/Game/match/online/offer", requests[host], players[host].Token);
        if (ticket.phase != "PREPARING")
            throw new InvalidOperationException($"The fixture did not open a ready check: {ticket.phase}.");
        return new(Guid.Parse(roster.matchId), ticket, players, searches, requests, host);
    }

    Task<OnlineMatchTicket> Prepare(MatchOffer offer, int seat) =>
        PostData<OnlineMatchTicket>("api/Game/match/online/prepare", offer.Requests[seat], offer.Players[seat].Token);

    async Task<MatchStatus> Status(Guid matchId)
    {
        using var db = new PickleVerseContext(options);
        return await db.Gamematches.Where(m => m.Matchid == matchId).Select(m => m.Status).SingleAsync();
    }

    async Task<T> PostData<T>(string route, object payload, string token)
    {
        using var response = await Post(route, payload, token);
        string body = await response.Content.ReadAsStringAsync();
        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException($"POST {route} returned {(int)response.StatusCode}: {body}");
        using var json = JsonDocument.Parse(body);
        return GameJson.Read<T>(json.RootElement.GetProperty("data").GetRawText());
    }

    async Task<HttpResponseMessage> Post(string route, object? payload = null, string? token = null, string? worker = null)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, route);
        if (payload != null) request.Content = JsonContent.Create(payload, options: GameJson.Options);
        if (token != null) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        if (worker != null)
        {
            request.Headers.Add("X-Game-Server-Key", workerKey);
            request.Headers.Add("X-Game-Worker", worker);
            request.Headers.Add("X-Game-Protocol", protocol.ToString(System.Globalization.CultureInfo.InvariantCulture));
        }
        return await http.SendAsync(request);
    }

    static string NewId() => Guid.NewGuid().ToString("N");

    sealed record TestPlayer(Guid Id, string Token);

    sealed record MatchOffer(Guid MatchId, OnlineMatchTicket Ticket, TestPlayer[] Players, RankedSearchRequest[] Searches,
        OnlineMatchRequest[] Requests, int Host)
    {
        public OnlineMatchRequest HostRequest => Requests[Host];
        public string HostToken => Players[Host].Token;
    }
}
