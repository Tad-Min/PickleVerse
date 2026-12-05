# End-to-end run EV-32 (01/12/2026)

Windows build `PickleVerse-main-2d3c2b9` (main @ 2d3c2b9, Unity 6000.6.4f1) against staging `https://tad-min.io.vn`, on the team PC
(Windows 11). Accounts were signed in by their owner (Nguyễn Gia Huy); the tester never typed a password. Game windows were captured with
PrintWindow by a PowerShell/Win32 script; images 01–09 are the top-left 768 × 432 part of the 960 × 540 window (the script was not yet
DPI-aware), images from 10 on are full windows. E-mail addresses are hidden.

| File | Test case / scenario | What it shows |
|---|---|---|
| 01_login_new_ui.png | TC-F01-01 | Login screen of the new user interface |
| 02_new_account_onboarding.png | TC-F01-01, TC-W01 | First sign-in of the new account: experience question (Người mới / Đã thành thạo) |
| 03_menu_after_relogin_no_tutorial.png | TC-F02-02 | Menu after signing in again; the tutorial is not offered again |
| 04_online_drill_serve_result.png | TC-W01 | Serve drill online: 3 stars, 8/8, +150 Tokenpad, +5 XP |
| 05_after_offline_sync_300_tokenpad.png | TC-F14-02, TC-W01, DS-01a | Sync message after offline practice, Tokenpad 300 |
| 06_balance_unchanged_after_sync.png | TC-F14-02 | Balance still 300 later (reward applied once) |
| 07_password_reset_done_masked.png | TC-F01-04 | "Đã đặt lại mật khẩu" (e-mail hidden) |
| 08_device_A_after_replacement.png | TC-F01-10 | First window back at Login with MSG84 |
| 09_device_B_signed_in.png | TC-F01-10 | Second window signed in to the same account |
| 10_ranked_doubles_end_A.png | DS-03a (part), TC-F10-E1 | End of the ranked 2v2 match (Thua) |
| 11/12_ranked_doubles_summary_*.png, 12b_leaderboard_after_doubles.json | TC-F10-E1 | Summaries 100 → 100 and 131 → 120 Elo; leaderboard read afterwards |
| 13_doubles_surrender_refused_and_cooldown.png | TC-F09-09 | Request, partner box, refusal, 15-second wait |
| 14_doubles_surrender_both_confirm_end.png | TC-F09-09 | Second request confirmed by both; match ended |
| 15_singles_surrender_confirm.png | TC-F09-06 | Confirmation box, TIẾP TỤC ĐẤU, surrender, end banner |
| 16_doubles_surrender_summary_B.png | TC-F09-09 | Summary "Đội bạn đã đầu hàng", 120 → 109 Elo |
| 17_singles_surrender_summary_A_B.png, 17b_leaderboard_after_surrenders.json | TC-F09-06, TC-F10-E2 | Loser 100 → 100, winner 109 → 125; leaderboard afterwards |
| 18_ranked_offer_ready_check_accepted.png | TC-S08-04 (TR-06, TR-07) | Match offer with ready check, both accept, server prepares the match |
| 19_admin_web_refuses_player_masked.png | TC-F15-E1, DS-04b | Admin web refuses a player account (e-mail hidden) |
| 20_history_report_signout_replay_viewer.png | TC-F17-05, D-50 | Match history with the report button; game signed out by the admin-web sign-in (D-50); Replay Viewer opened from the admin web |
| 21_old_password_rejected_then_new_password_masked.png | TC-F01-04 | Old password refused with MSG12; new password signs in (e-mail hidden) |
| 22_new_account_menu_and_academy_stars.png | TC-F14-02 | Học viện: 2/15 passed, both drills 3/3 stars |
| 23_membership_locks_non_member.png | TC-F20-02 | Locked mode card and Tự động; GÓI THÀNH VIÊN with MSG79 |
| 24_bot_match_kitchen_fault.png | DS-02b | Bot match: non-volley-zone fault after a volley, bot scores (screenshot by the owner) |
| four_clients_out_of_memory_20261201.txt | – | Four game clients on one PC ran out of GPU/RAM memory (test-environment limit) |
