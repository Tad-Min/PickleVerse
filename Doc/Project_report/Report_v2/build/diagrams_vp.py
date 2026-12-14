"""Draws the Report 4 v2 architecture, deployment, ERD and sequence diagrams in the Visual Paradigm style.

Sequence diagrams are read from the PlantUML sources in Report_v2/diagrams/src (r4v2_seq_*.puml); the ERDs are
generated from src/Database.sql (schema.detail) with the entity positions and line routes given below; the
component and deployment diagrams are laid out here. Output: Report_v2/diagrams/png/r4v2_*.png.
"""
import glob
import json
import os
import sys

import schema
import vparch
import vpdraw
from vperd import ConceptualErd, LogicalErd
from v2lib import NEW_DIAGRAMS, V2_DIR

SRC = os.path.join(V2_DIR, "diagrams", "src")
T = schema.detail()


def out(name):
    os.makedirs(NEW_DIAGRAMS, exist_ok=True)
    return os.path.join(NEW_DIAGRAMS, name + ".png")


# ====================================================================== logical ERDs (Report 4 §2.2)
def lerd_account():
    e = LogicalErd(T, ["Roles", "Users", "RefreshTokens", "VerificationEmail", "PlayerProfiles",
                       "PlayerLoginDays", "PlayerActivityDays", "AdminProfiles"])
    e.place("Roles", 175, 10)
    u = e.place("Users", 170, 120, w=120)
    e.place("RefreshTokens", 8, 40)
    e.place("VerificationEmail", 8, 140)
    e.place("PlayerLoginDays", 180, 262)
    p = e.place("PlayerProfiles", 318, 10)
    e.place("PlayerActivityDays", 330, 345)
    e.routes[("RefreshTokens", "Users")] = dict(sa="right", sb="left", fb=0.18)
    e.routes[("VerificationEmail", "Users")] = dict(sa="right", fa=(u.y + u.h * 0.5 - 140) / e.boxes["VerificationEmail"].h, sb="left", fb=0.5)
    e.routes[("PlayerProfiles", "Users")] = dict(sa="left", fa=(u.y + u.h * 0.5 - p.y) / p.h, sb="right", fb=0.5)
    a = e.place("AdminProfiles", 8, 262)
    e.routes[("AdminProfiles", "Users")] = dict(sa="right", fa=0.3, sb="left", fb=0.85)
    return e.draw(out("r4v2_lerd_account"), 468, 395)


def lerd_social():
    e = LogicalErd(T, ["FriendRequests", "Friendships", "BlockedUsers"], ["Users"])
    u = e.place("Users", 175, 95, w=118)
    fr = e.place("FriendRequests", 8, 80)
    fs = e.place("Friendships", 183, 10)
    bu = e.place("BlockedUsers", 343, 91)
    y1, y2 = u.y + u.h * 0.3, u.y + u.h * 0.72
    e.routes[("FriendRequests", "Users", ("SenderId",))] = dict(sa="right", fa=(y1 - fr.y) / fr.h, sb="left", fb=0.3)
    e.routes[("FriendRequests", "Users", ("ReceiverId",))] = dict(sa="right", fa=(y2 - fr.y) / fr.h, sb="left", fb=0.72)
    x1, x2 = u.x + u.w * 0.35, u.x + u.w * 0.65
    e.routes[("Friendships", "Users", ("UserId1",))] = dict(sa="bottom", fa=(x1 - fs.x) / fs.w, sb="top", fb=0.35)
    e.routes[("Friendships", "Users", ("UserId2",))] = dict(sa="bottom", fa=(x2 - fs.x) / fs.w, sb="top", fb=0.65)
    e.routes[("BlockedUsers", "Users", ("UserId",))] = dict(sa="left", fa=(y1 - bu.y) / bu.h, sb="right", fb=0.3)
    e.routes[("BlockedUsers", "Users", ("BlockedUserId",))] = dict(sa="left", fa=(y2 - bu.y) / bu.h, sb="right", fb=0.72)
    return e.draw(out("r4v2_lerd_social"), 468, 170)


def _bottom_fx(box, x):
    return (x - box.x) / box.w


def lerd_match():
    e = LogicalErd(T, ["GameMatches", "GameMatchPlayers", "MatchScore", "ratingledger", "MatchHistoryReplay",
                       "MatchmakingSearches", "DedicatedOperations"], ["PlayerProfiles"])
    e.place("MatchmakingSearches", 8, 10)
    pp = e.place("PlayerProfiles", 322, 10, w=128)
    e.place("GameMatchPlayers", 322, 64, w=128)
    gm = e.place("GameMatches", 172, 112)
    rl = e.place("ratingledger", 322, 222, w=128)
    e.place("MatchScore", 8, 142)
    e.place("MatchHistoryReplay", 8, 226)
    e.place("DedicatedOperations", 8, 282)
    e.routes[("DedicatedOperations", "GameMatches")] = dict(sa="right", sb="bottom", fb=0.3)
    e.routes[("ratingledger", "PlayerProfiles")] = dict(sa="right", fa=0.5, sb="right", fb=0.5,
                                                         via=[(462, rl.y + rl.h * 0.5), (462, pp.y + pp.h * 0.5)])
    return e.draw(out("r4v2_lerd_match"), 468, 365)


def lerd_economy():
    e = LogicalErd(T, ["MembershipOrders", "Currencies", "PlayerCurrencies", "CurrencyTransactions", "Cosmetics",
                       "CosmeticPrices", "PlayerCosmetics", "Missions", "PlayerMissions", "Achievements",
                       "PlayerAchievements", "ProgressRewardGrants"], ["PlayerProfiles"])
    cur = e.place("Currencies", 8, 10, w=132)
    cp = e.place("CosmeticPrices", 172, 44)
    cos = e.place("Cosmetics", 322, 10)
    e.place("PlayerCurrencies", 8, 132)
    e.place("CurrencyTransactions", 104, 132)
    e.place("ProgressRewardGrants", 228, 132)
    e.place("PlayerCosmetics", 345, 132)
    e.place("PlayerProfiles", 8, 238, w=452)
    e.place("MembershipOrders", 8, 300)
    e.place("PlayerMissions", 150, 300)
    e.place("PlayerAchievements", 302, 300)
    e.place("Missions", 153, 404)
    e.place("Achievements", 300, 404)
    y_top = cur.y + 9
    e.routes[("Cosmetics", "Currencies")] = dict(sa="left", fa=(y_top - cos.y) / cos.h, sb="right", fb=(y_top - cur.y) / cur.h)
    y_cp = cp.y + 4
    e.routes[("CosmeticPrices", "Currencies")] = dict(sa="left", fa=(y_cp - cp.y) / cp.h, sb="right", fb=(y_cp - cur.y) / cur.h)
    return e.draw(out("r4v2_lerd_economy"), 468, 488)


def lerd_moderation():
    e = LogicalErd(T, ["ReportPlayerInMatch", "ReportPlayerInMatchCategories", "ReportCategories", "UserSanctions", "SanctionAppeals", "AdminAudits"],
                   ["Users", "PlayerProfiles", "GameMatches"])
    pp = e.place("PlayerProfiles", 8, 10, w=100)
    gm = e.place("GameMatches", 188, 10, w=100)
    e.place("AdminAudits", 365, 10)
    rp = e.place("ReportPlayerInMatch", 8, 104)
    rpc = e.place("ReportPlayerInMatchCategories", 8, 232)
    rc = e.place("ReportCategories", 8, 320)
    us = e.place("UserSanctions", 178, 104)
    sa = e.place("SanctionAppeals", 336, 104)
    u = e.place("Users", 178, 262, w=282)
    e.routes[("ReportPlayerInMatch", "PlayerProfiles", ("ReporterId",))] = dict(sa="top", fa=_bottom_fx(rp, 30), sb="bottom", fb=_bottom_fx(pp, 30))
    e.routes[("ReportPlayerInMatch", "PlayerProfiles", ("ReportedPlayerId",))] = dict(sa="top", fa=_bottom_fx(rp, 80), sb="bottom", fb=_bottom_fx(pp, 80))
    e.routes[("ReportPlayerInMatch", "GameMatches")] = dict(sa="top", fa=_bottom_fx(rp, 124), sb="left", fb=0.7)
    e.routes[("ReportPlayerInMatchCategories", "ReportPlayerInMatch")] = dict(sa="top", fa=_bottom_fx(rpc, 70), sb="bottom", fb=_bottom_fx(rp, 70))
    e.routes[("ReportPlayerInMatchCategories", "ReportCategories")] = dict(sa="bottom", fa=_bottom_fx(rpc, 70), sb="top", fb=_bottom_fx(rc, 70))
    e.routes[("UserSanctions", "GameMatches")] = dict(sa="top", fa=_bottom_fx(us, 238), sb="bottom", fb=_bottom_fx(gm, 238))
    e.routes[("ReportPlayerInMatch", "Users")] = dict(sa="right", fa=0.80, sb="left", fb=0.5)
    for k, (col, x) in enumerate((("UserId", 198), ("ActorId", 223), ("RevokedBy", 248), ("ReporterId", 273))):
        e.routes[("UserSanctions", "Users", (col,))] = dict(sa="bottom", fa=_bottom_fx(us, x), sb="top", fb=_bottom_fx(u, x))
    e.routes[("SanctionAppeals", "Users", ("UserId",))] = dict(sa="bottom", fa=_bottom_fx(sa, 370), sb="top", fb=_bottom_fx(u, 370))
    e.routes[("SanctionAppeals", "Users", ("ReviewerId",))] = dict(sa="bottom", fa=_bottom_fx(sa, 425), sb="top", fb=_bottom_fx(u, 425))
    return e.draw(out("r4v2_lerd_moderation"), 468, 396)


def lerd_feed():
    e = LogicalErd(T, ["SocialMedia", "SocialPosts", "SocialPostExclusions", "SocialPostLikes", "SocialPostComments",
                       "SocialConversations", "SocialConversationMembers", "SocialMessages"], ["PlayerProfiles", "GameMatches"])
    sm = e.place("SocialMedia", 8, 10)
    sp = e.place("SocialPosts", 172, 10)
    gm = e.place("GameMatches", 360, 10, w=96)
    spe = e.place("SocialPostExclusions", 40, 130)
    spl = e.place("SocialPostLikes", 150, 130)
    spc = e.place("SocialPostComments", 330, 130)
    pp = e.place("PlayerProfiles", 8, 222, w=452)
    sc = e.place("SocialConversations", 8, 290)
    scm = e.place("SocialConversationMembers", 172, 290)
    msg = e.place("SocialMessages", 330, 290)
    e.routes[("SocialPosts", "PlayerProfiles")] = dict(sa="bottom", fa=_bottom_fx(sp, 280), sb="top", fb=_bottom_fx(pp, 280))
    e.routes[("SocialMedia", "PlayerProfiles")] = dict(sa="bottom", fa=_bottom_fx(sm, 24), sb="top", fb=_bottom_fx(pp, 24))
    e.routes[("SocialPostExclusions", "SocialPosts")] = dict(sa="top", fa=_bottom_fx(spe, 114), sb="left", fb=0.82)
    e.routes[("SocialPostComments", "SocialPosts")] = dict(sa="top", fa=0.2, sb="right", fb=0.78)
    e.routes[("SocialConversations", "PlayerProfiles", ("FirstPlayerId",))] = dict(sa="top", fa=0.3, sb="top", fb=0,
                                                                                    via=[])
    e.routes[("SocialConversations", "PlayerProfiles", ("FirstPlayerId",))] = dict(sa="top", fa=0.3, sb="bottom", fb=_bottom_fx(pp, sc.x + sc.w * 0.3))
    e.routes[("SocialConversations", "PlayerProfiles", ("SecondPlayerId",))] = dict(sa="top", fa=0.7, sb="bottom", fb=_bottom_fx(pp, sc.x + sc.w * 0.7))
    ybot = msg.y + msg.h + 12
    e.routes[("SocialMessages", "SocialConversations")] = dict(sa="bottom", fa=0.3, sb="bottom", fb=0.5,
                                                               via=[(msg.x + msg.w * 0.3, ybot), (sc.x + sc.w * 0.5, ybot)])
    return e.draw(out("r4v2_lerd_feed"), 468, ybot + 8)


def lerd_coaching():
    e = LogicalErd(T, ["aitelemetrysessions", "aitelemetryparts", "aianalysisjobs", "aicoachingsessions",
                       "aicoachingprofiles"], ["PlayerProfiles"])
    e.place("aicoachingprofiles", 8, 10)
    e.place("PlayerProfiles", 180, 10, w=107)
    e.place("aicoachingsessions", 340, 10)
    e.place("aitelemetryparts", 8, 112)
    e.place("aitelemetrysessions", 180, 112)
    e.place("aianalysisjobs", 340, 112)
    return e.draw(out("r4v2_lerd_coaching"), 468, 230)


def lerd_content():
    e = LogicalErd(T, ["Techniques", "TechniqueReferences", "Lessons", "Drills", "LessonDrills", "ContentCatalogs"])
    e.place("TechniqueReferences", 8, 10)
    e.place("Techniques", 140, 10)
    e.place("ContentCatalogs", 300, 10)
    e.place("Drills", 145, 100)
    e.place("LessonDrills", 268, 100)
    e.place("Lessons", 355, 100)
    return e.draw(out("r4v2_lerd_content"), 468, 182)


def lerd_training():
    e = LogicalErd(T, ["PlayerLessonDrills", "TrainingSessions", "PlayerTechniqueMastery", "PlayerTechniquesErrors", "GameCommands"],
                   ["Techniques", "GameMatches", "Lessons", "Drills", "LessonDrills", "PlayerProfiles"])
    tech = e.place("Techniques", 36, 10)
    gm = e.place("GameMatches", 150, 10)
    les = e.place("Lessons", 248, 10)
    dr = e.place("Drills", 330, 10)
    ld = e.place("LessonDrills", 402, 10)
    ptm = e.place("PlayerTechniqueMastery", 8, 125)
    pte = e.place("PlayerTechniquesErrors", 133, 125)
    ts = e.place("TrainingSessions", 244, 125)
    pld = e.place("PlayerLessonDrills", 363, 125)
    e.place("GameCommands", 508, 125)
    pp = e.place("PlayerProfiles", 8, 290, w=617)
    e.routes[("PlayerTechniquesErrors", "Techniques")] = dict(sa="top", fa=_bottom_fx(pte, 140), sb="right", fb=0.6)
    e.routes[("PlayerTechniquesErrors", "GameMatches")] = dict(sa="top", fa=_bottom_fx(pte, 175), sb="bottom", fb=_bottom_fx(gm, 175))
    e.routes[("PlayerTechniquesErrors", "Lessons")] = dict(sa="top", fa=_bottom_fx(pte, 226), sb="left", fb=0.6)
    e.routes[("TrainingSessions", "Lessons")] = dict(sa="top", fa=_bottom_fx(ts, 270), sb="bottom", fb=_bottom_fx(les, 270))
    e.routes[("TrainingSessions", "Drills")] = dict(sa="top", fa=_bottom_fx(ts, 343), sb="bottom", fb=_bottom_fx(dr, 343))
    e.routes[("TrainingSessions", "LessonDrills")] = dict(sa="top", fa=_bottom_fx(ts, 310), sb="bottom", fb=_bottom_fx(ld, 418),
                                                         via=[(310, 92), (418, 92)])
    e.routes[("PlayerLessonDrills", "LessonDrills")] = dict(sa="top", fa=_bottom_fx(pld, 450), sb="bottom", fb=_bottom_fx(ld, 450))
    for name in ("PlayerTechniqueMastery", "PlayerTechniquesErrors", "TrainingSessions", "PlayerLessonDrills", "GameCommands"):
        b = e.boxes[name]
        x = b.x + b.w * 0.5
        e.routes[(name, "PlayerProfiles")] = dict(sa="bottom", fa=0.5, sb="top", fb=_bottom_fx(pp, x))
    return e.draw(out("r4v2_lerd_training"), 633, 332)


LERD = [lerd_account, lerd_social, lerd_content, lerd_training, lerd_match, lerd_economy, lerd_moderation, lerd_feed, lerd_coaching]


# ====================================================================== conceptual ERDs (Report 4 §2.1)
# Cardinality at each end: one (exactly one), zero_one, many (zero or many). Every entity carries the name of its table
# in src/Database.sql; a many-to-many relationship names its junction table in brackets, so the conceptual and the
# logical model use the same names.
ONE, ZO, MANY = "one", "zero_one", "many"


def cerd_account():
    e = ConceptualErd()
    e.place("Roles", 8, 80)
    u = e.place("Users", 100, 80, w=215)
    e.place("PlayerProfiles", 382, 80)
    ve = e.place("VerificationEmail", 8, 178)
    rt = e.place("RefreshTokens", 345, 178)
    e.rel("Roles", ONE, "Users", MANY, "has role")
    e.rel("Users", ONE, "PlayerProfiles", ZO, "owns profile")
    e.rel("Users", ONE, "VerificationEmail", MANY, "holds codes for\ne-mail and password", sa="bottom", fa=0.08, sb="top")
    e.rel("Users", ONE, "RefreshTokens", MANY, "signs in with", sa="bottom", fa=0.92, sb="top")
    e.rel("Users", MANY, "Users", MANY, "friend of\n(Friendships)", loop="top", fx=0.05, lw=30, depth=26)
    e.rel("Users", MANY, "Users", MANY, "blocks\n(BlockedUsers)", loop="top", fx=0.40, lw=30, depth=26)
    e.rel("Users", MANY, "Users", MANY, "requests friendship\n(FriendRequests)", loop="top", fx=0.75, lw=30, depth=26)
    return e.draw(out("r4v2_cerd_account"), 468, 205)


def cerd_training():
    e = ConceptualErd()
    e.place("Lessons", 8, 20)
    e.place("Drills", 205, 20)
    e.place("Techniques", 380, 20)
    e.place("TrainingSessions", 170, 120)
    e.place("PlayerProfiles", 370, 120)
    e.rel("Lessons", MANY, "Drills", MANY, "contains\n(LessonDrills)")
    e.rel("Drills", MANY, "Techniques", ONE, "practises")
    e.rel("PlayerProfiles", ONE, "TrainingSessions", MANY, "makes")
    e.rel("TrainingSessions", MANY, "Drills", ONE, "attempts")
    e.rel("PlayerProfiles", MANY, "Techniques", MANY, "masters\n(PlayerTechniqueMastery)", dir="left")
    return e.draw(out("r4v2_cerd_training"), 468, 150)


def cerd_match():
    e = ConceptualErd()
    e.place("MatchmakingSearches", 8, 10)
    pp = e.place("PlayerProfiles", 175, 10, w=86)
    e.place("ratingledger", 370, 10)
    gm = e.place("GameMatches", 175, 105, w=86)
    e.place("MatchScore", 95, 200)
    e.place("MatchHistoryReplay", 250, 200)
    e.rel("PlayerProfiles", ONE, "MatchmakingSearches", MANY, "starts")
    e.rel("PlayerProfiles", MANY, "GameMatches", MANY, "participates\n(GameMatchPlayers)")
    e.rel("PlayerProfiles", ONE, "ratingledger", MANY, "receives")
    e.rel("GameMatches", ONE, "ratingledger", MANY, "changes rating", sa="right", sb="bottom")
    e.rel("GameMatches", ONE, "MatchScore", MANY, "consists of", sa="bottom", fa=0.2, sb="top", dir="left", at=(192, 170))
    e.rel("GameMatches", ONE, "MatchHistoryReplay", ZO, "recorded as", sa="bottom", fa=0.8, sb="top", dir="right", at=(244, 170))
    return e.draw(out("r4v2_cerd_match"), 468, 230)


def cerd_economy():
    e = ConceptualErd()
    e.place("Currencies", 60, 10)
    e.place("Cosmetics", 330, 10)
    e.place("PlayerProfiles", 8, 110, w=452)
    e.place("MembershipOrders", 8, 210)
    e.place("Missions", 200, 210)
    e.place("Achievements", 350, 210)
    e.rel("PlayerProfiles", MANY, "Currencies", MANY, "holds\n(PlayerCurrencies)")
    e.rel("Cosmetics", MANY, "Currencies", MANY, "priced in\n(CosmeticPrices)")
    e.rel("PlayerProfiles", MANY, "Cosmetics", MANY, "owns\n(PlayerCosmetics)")
    e.rel("PlayerProfiles", MANY, "Missions", MANY, "progresses\n(PlayerMissions)")
    e.rel("PlayerProfiles", MANY, "Achievements", MANY, "earns\n(PlayerAchievements)")
    e.rel("PlayerProfiles", ONE, "MembershipOrders", MANY, "places")
    return e.draw(out("r4v2_cerd_economy"), 468, 240)


def cerd_moderation():
    e = ConceptualErd()
    u = e.place("Users", 8, 10, w=452)
    rp = e.place("ReportPlayerInMatch", 20, 115, w=150)
    s = e.place("UserSanctions", 300, 115, w=120)
    pp = e.place("PlayerProfiles", 8, 215, w=105)
    gm = e.place("GameMatches", 130, 215)
    e.place("SanctionAppeals", 315, 215)
    rc = e.place("ReportCategories", 212, 215)

    def v(box, x):
        return (x - box.x) / box.w
    e.rel("Users", ONE, "ReportPlayerInMatch", MANY, "reviews", sa="bottom", fa=v(u, 95), sb="top", fb=v(rp, 95))
    e.rel("PlayerProfiles", ONE, "ReportPlayerInMatch", MANY, "files", sa="top", fa=v(pp, 30), sb="bottom", fb=v(rp, 30))
    e.rel("PlayerProfiles", ONE, "ReportPlayerInMatch", MANY, "is reported in", sa="top", fa=v(pp, 75), sb="bottom", fb=v(rp, 75))
    e.rel("ReportPlayerInMatch", MANY, "GameMatches", ONE, "concerns", sa="bottom", fa=v(rp, 155), sb="top", fb=v(gm, 155))
    e.rel("ReportPlayerInMatch", MANY, "ReportCategories", MANY, "classified as\n(ReportPlayerInMatchCategories)", sa="right", fa=0.5, sb="top", fb=v(rc, 238), at=(238, 168), dir="right")
    e.rel("Users", ONE, "UserSanctions", MANY, "issues", sa="bottom", fa=v(u, 325), sb="top", fb=v(s, 325))
    e.rel("Users", ONE, "UserSanctions", MANY, "restricts", sa="bottom", fa=v(u, 395), sb="top", fb=v(s, 395))
    e.rel("UserSanctions", ONE, "SanctionAppeals", ZO, "contested by")
    return e.draw(out("r4v2_cerd_moderation"), 468, 245)


def cerd_coaching():
    e = ConceptualErd()
    e.place("PlayerProfiles", 8, 20)
    ts = e.place("aitelemetrysessions", 160, 20, w=115)
    e.place("aicoachingsessions", 350, 20)
    e.place("aitelemetryparts", 8, 115)
    e.place("aianalysisjobs", 150, 115)

    def v(box, x):
        return (x - box.x) / box.w
    e.rel("PlayerProfiles", ONE, "aitelemetrysessions", MANY, "uploads")
    e.rel("aitelemetrysessions", ONE, "aicoachingsessions", ZO, "analysed into")
    e.rel("aitelemetrysessions", ONE, "aitelemetryparts", MANY, "consists of", sa="bottom", fa=v(ts, 168), sb="top", dir="left", at=(115, 78))
    e.rel("aitelemetrysessions", ONE, "aianalysisjobs", ZO, "queued as", sa="bottom", fa=v(ts, 192), sb="top", fb=v(e.boxes["aianalysisjobs"], 192), at=(192, 92), dir="right")
    return e.draw(out("r4v2_cerd_coaching"), 468, 145)


def cerd_feed():
    e = ConceptualErd()
    sm = e.place("SocialMedia", 8, 20)
    post = e.place("SocialPosts", 110, 20, w=200)
    e.place("GameMatches", 360, 20)
    com = e.place("SocialPostComments", 352, 112)
    pp = e.place("PlayerProfiles", 8, 185, w=452)
    conv = e.place("SocialConversations", 30, 275)
    msg = e.place("SocialMessages", 340, 275)

    def v(box, x):
        return (x - box.x) / box.w
    e.rel("SocialPosts", ZO, "SocialMedia", ZO, "attaches")
    e.rel("PlayerProfiles", ONE, "SocialMedia", MANY, "uploads", sa="top", fa=v(pp, 40), sb="bottom", fb=v(sm, 40), at=(40, 112), dir="right")
    e.rel("SocialPosts", MANY, "GameMatches", ZO, "shares replay")
    e.rel("PlayerProfiles", ONE, "SocialPosts", MANY, "writes", sa="top", fa=v(pp, 125), sb="bottom", fb=v(post, 125), at=(125, 112), dir="left")
    e.rel("PlayerProfiles", MANY, "SocialPosts", MANY, "likes\n(SocialPostLikes)", sa="top", fa=v(pp, 160), sb="bottom", fb=v(post, 160), at=(160, 140), dir="right")
    e.rel("PlayerProfiles", MANY, "SocialPosts", MANY, "excludes\n(SocialPostExclusions)", sa="top", fa=v(pp, 245), sb="bottom", fb=v(post, 245), at=(245, 80), dir="left")
    e.rel("SocialPosts", ONE, "SocialPostComments", MANY, "has", sa="bottom", fa=v(post, 295), sb="left", fb=0.5, at=(295, 80), dir="right")
    e.rel("PlayerProfiles", ONE, "SocialPostComments", MANY, "comments", sa="top", fa=v(pp, com.x + com.w / 2), sb="bottom")
    e.rel("PlayerProfiles", MANY, "SocialConversations", MANY, "member of\n(SocialConversationMembers)", sa="bottom", fa=v(pp, conv.x + conv.w / 2), sb="top")
    e.rel("SocialConversations", ONE, "SocialMessages", MANY, "contains")
    e.rel("PlayerProfiles", ONE, "SocialMessages", MANY, "sends", sa="bottom", fa=v(pp, msg.x + msg.w / 2), sb="top")
    return e.draw(out("r4v2_cerd_feed"), 468, 305)


CERD = [cerd_account, cerd_training, cerd_match, cerd_economy, cerd_moderation, cerd_coaching, cerd_feed]


PORTRAIT = (468, 604)    # usable figure area in points: 16.5 x 21.3 cm portrait, 22.8 x 15 cm landscape
LANDSCAPE = (646, 425)
SEQ_LAYOUT = os.path.join(NEW_DIAGRAMS, "r4v2_seq_layout.json")


def sequences():
    """Draws each sequence source at the drawing width and page orientation that print its text largest."""
    done, layout = [], {}
    for src in sorted(glob.glob(os.path.join(SRC, "r4v2_seq_*.puml"))):
        name = os.path.splitext(os.path.basename(src))[0]
        with open(src, encoding="utf-8") as f:
            text = f.read()
        best = None
        for target in (440, 468, 500, 546, 600, 646):
            w, h = vpdraw.Seq(text, width=target).measure()
            for land, (pw, ph) in ((False, PORTRAIT), (True, LANDSCAPE)):
                scale = min(pw / w, ph / h)
                key = scale + (0 if land else 0.04)
                if best is None or key > best[0]:
                    best = (key, target, land)
        done.append(vpdraw.Seq(text, width=best[1]).render(out(name)))
        layout[name] = {"landscape": best[2]}
    with open(SEQ_LAYOUT, "w", encoding="utf-8") as f:
        json.dump(layout, f, indent=1)
    return done


def architecture():
    return vparch.architecture(out("r4v2_architecture"))


def deployment():
    return vparch.deployment(out("r4v2_deployment"))


def main(which=None):
    done = []
    for f in LERD + CERD + [architecture, deployment]:
        if which is None or f.__name__ in which:
            done.append(f())
    if which is None or "sequences" in which:
        done += sequences()
    return done


if __name__ == "__main__":
    for p in main(sys.argv[1:] or None):
        print(p)
