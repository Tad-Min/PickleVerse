"""Writes and renders the PlantUML sources added for the SEP490 v2 reports.

* r3v2_act_wf01..wf04b – the activity diagrams of Report 4 v1.7 (r4_act_*) with the business rule at every
  decision point, as the v2 template asks (Report 3 §4.1). The flow itself is unchanged.
* r3v2_overall_flow – the overall business flow that links the four core workflows.
Run: python diagrams_v2.py   (needs Java 17 and the PlantUML jar used for the v1.x diagrams)
"""
import os
import shutil
import subprocess

from v2lib import OLD_DIR, REPO, V2_DIR

SRC = os.path.join(V2_DIR, "diagrams", "src")
PNG = os.path.join(V2_DIR, "diagrams", "png")
OLD_SRC = os.path.join(OLD_DIR, "diagrams", "src")
JAR = os.path.join(REPO, "artifacts", "tools", "plantuml", "plantuml-1.2026.10.jar")
JAVA = os.environ.get("JAVA_EXE", r"D:/Microsoft/jdk-17.0.20.8-hotspot/bin/java.exe")

ANNOTATE = {
    "r3v2_act_wf01": ("r4_act_w01", [
        ("([first sign-in])", "([first sign-in, BR-07])"),
        ("([beginner])", "([beginner, BR-07])"),
        ("([network available])", "([network available; else cached profile, BR-21])"),
        (":Check lesson is published and unlocked;", ":Check lesson is published and unlocked\\n(BR-19, BR-47);"),
        (":Recompute stars and grant reward once;", ":Recompute stars and grant reward once\\n(BR-18, BR-20);"),
        ("([attempt already applied])", "([attempt already applied, BR-21])"),
    ]),
    "r3v2_act_wf02": ("r4_act_w02", [
        (":Bot decides movement and shot;", ":Bot decides movement and shot (BR-31);"),
        ("([fault])", "([fault, BR-14])"),
        ("([no player has won two games])", "([no player has won two games, BR-10])"),
        (":Save bot result and rewards;", ":Save bot result and rewards (BR-29, BR-32);"),
        ("([analysis ready within 90 s])", "([analysis ready within 90 s, BR-50])"),
        (':Offer "THỬ LẠI";', ':Offer the Retry button;'),
    ]),
    "r3v2_act_wf03": ("r4_act_w03", [
        ("([every human player is a member])", "([every human player is a member, BR-58])"),
        ("([two sides of humans within 180 s])", "([two sides of humans within 180 s, BR-26])"),
        ("([opponent found within 180 s])", "([opponent found within 180 s, BR-24, BR-26])"),
        ("([all required humans accepted])", "([all required humans accepted, BR-25])"),
        ("([stopped by an administrator or lease lost])", "([stopped by an administrator or lease lost, BR-48, BR-28])"),
        ("or every human of a team confirmed the surrender])", "or every human of a team confirmed the surrender,\\nBR-28, BR-66])"),
        (":Save scores, Elo and rewards once\\n(with or without a replay);", ":Save scores, Elo and rewards once\\n(with or without a replay; BR-23, BR-29, BR-64);"),
    ]),
    "r3v2_act_wf04a": ("r4_act_w04", [
        (":Validate reporter and target;", ":Validate reporter and target (BR-41);"),
        ("([report accepted])", "([report accepted, BR-44])"),
        (":Apply ban or suspension with reason;", ":Apply ban or suspension with reason (BR-42);"),
        ("([appeal submitted])", "([appeal submitted, BR-43])"),
        ("([appeal accepted])", "([appeal accepted, BR-43, BR-44])"),
    ]),
    "r3v2_act_wf04b": ("r4_act_content", [
        (":Open lesson in CMS;", ":Open lesson in CMS (Admin role, BR-45);"),
        ("([expected version matches])", "([expected version matches, BR-47])"),
        ("([at least one drill and all prerequisites published])", "([at least one drill and all prerequisites published,\\nBR-47, BR-19])"),
    ]),
}

# English copies of diagrams whose v1.x source quotes Vietnamese button labels
TRANSLATE = {
    "r3v2_screenflow_game": ("r3_screenflow_game", [
        ("Summary --> Online : VỀ PHÒNG CHỜ", "Summary --> Online : Back to Room"),
        ("Summary --> Menu : VỀ TRANG CHỦ", "Summary --> Menu : Back to Home"),
        ("Menu --> Member : GÓI THÀNH VIÊN", "Menu --> Member : Membership"),
        ("Social --> Feed : BẢNG TIN", "Social --> Feed : Feed"),
        ("Social --> Inbox : TIN NHẮN / NHẮN TIN", "Social --> Inbox : Messages / Message"),
        ("Social --> Whispers : THÌ THẦM", "Social --> Whispers : Whisper"),
        ("Feed --> Editor : Viết bài / Sửa", "Feed --> Editor : Write Post / Edit"),
        ("Feed --> Inbox : Hộp thư", "Feed --> Inbox : Inbox"),
        ("Login --> Quit : THOÁT GAME", "Login --> Quit : Quit Game"),
        ("Settings --> Quit : Thoát game", "Settings --> Quit : Quit Game"),
    ]),
}

OVERALL = r"""@startuml r3v2_overall_flow
!include _style.iuml
|Player|
start
:Register, verify the\ne-mail and sign in\n(WF-01; BR-01 – BR-05);
|PickleVerse system|
if () then ([first sign-in\nand Beginner]\n[BR-07])
  :Run the 17-step\ntutorial;
else ([else])
endif
|Player|
:Practise drills\nonline or offline\n(WF-01);
|PickleVerse system|
:Apply each attempt\nonce, stars and first\nreward (BR-18, BR-20,\nBR-21);
|Player|
:Play a bot match\n(WF-02);
|PickleVerse system|
:Settle the result and\nanalyse the telemetry\n(BR-29, BR-32, BR-50);
|Player|
:Read the tip and open\nthe recommended drill;
if () then ([wants to\nplay online])
  |PickleVerse system|
  if () then ([membership\nactive] [BR-58])
    |Player|
    :Search a ranked match\nor play in a room\n(WF-03);
    |PickleVerse system|
    :Run the match on the\ndedicated server; save\nthe result and Elo once\n(BR-23 – BR-29, BR-66);
    |Player|
    if () then ([misconduct seen\nin a finished match]\n[BR-41])
      :Report the player\n(WF-04);
      |Administrator|
      :Review the report and\ndecide with a reason\n(BR-42, BR-44);
    else ([else])
    endif
  else ([else])
    |Player|
    :Buy the membership\nthrough PayOS\n(BR-59, BR-60);
  endif
else ([else])
endif
|Administrator|
:Edit and publish lessons\n(WF-04; BR-45, BR-47);
|PickleVerse system|
:New attempts use the\npublished lesson;
stop
@enduml
"""


UC_DIAGRAMS = ["r3_uc_overview", "r3_uc_p1_account", "r3_uc_p2_learning", "r3_uc_p3_online", "r3_uc_p4a_social",
               "r3_uc_p4b_economy", "r3_uc_p4c_feed", "r3_uc_p5_restricted", "r3_uc_p6_admin_users",
               "r3_uc_p7_admin_content", "r3_uc_p8_admin_monitor"]


def relayout_use_cases(text):
    """Same use cases and relationships; «extend» and «include» written as two-dot arrows so that the
    left-to-right layout puts extensions and inclusions to the right of their base use case instead of
    looping back across the actor."""
    import re
    text = re.sub(r"^(\s*)(\w+)\s*\.+>\s*(\w+)\s*:\s*<<extend>>", lambda m: "%s%s <.. %s : <<extend>>" % (m.group(1), m.group(3), m.group(2)), text, flags=re.M)
    text = re.sub(r"^(\s*)(\w+)\s*\.+>\s*(\w+)\s*:\s*<<include>>", lambda m: "%s%s ..> %s : <<include>>" % (m.group(1), m.group(2), m.group(3)), text, flags=re.M)
    return text


def write():
    os.makedirs(SRC, exist_ok=True)
    os.makedirs(PNG, exist_ok=True)
    shutil.copy(os.path.join(OLD_SRC, "_style.iuml"), os.path.join(SRC, "_style.iuml"))
    for name, (old, subs) in ANNOTATE.items():
        with open(os.path.join(OLD_SRC, old + ".puml"), encoding="utf-8") as f:
            text = f.read()
        text = text.replace("@startuml " + old, "@startuml " + name)
        for a, b in subs:
            if a not in text:
                raise ValueError("%s: '%s' not found" % (name, a))
            text = text.replace(a, b)
        with open(os.path.join(SRC, name + ".puml"), "w", encoding="utf-8") as f:
            f.write(text)
    for name, (old, subs) in TRANSLATE.items():
        with open(os.path.join(OLD_SRC, old + ".puml"), encoding="utf-8") as f:
            text = f.read()
        text = text.replace("@startuml " + old, "@startuml " + name)
        for a, b in subs:
            if a not in text:
                raise ValueError("%s: '%s' not found" % (name, a))
            text = text.replace(a, b)
        with open(os.path.join(SRC, name + ".puml"), "w", encoding="utf-8") as f:
            f.write(text)
    for old in UC_DIAGRAMS:
        name = old.replace("r3_", "r3v2_")
        with open(os.path.join(OLD_SRC, old + ".puml"), encoding="utf-8") as f:
            text = f.read()
        text = relayout_use_cases(text.replace("@startuml " + old, "@startuml " + name))
        with open(os.path.join(SRC, name + ".puml"), "w", encoding="utf-8") as f:
            f.write(text)
    with open(os.path.join(SRC, "r3v2_overall_flow.puml"), "w", encoding="utf-8") as f:
        f.write(OVERALL)


def render():
    # r4v2_seq_*.puml are drawn in the Visual Paradigm style by diagrams_vp.py, not by PlantUML
    files = [os.path.join(SRC, n) for n in sorted(os.listdir(SRC)) if n.endswith(".puml") and not n.startswith("r4v2_seq_")]
    cmd = [JAVA, "-Djava.awt.headless=true", "-DPLANTUML_LIMIT_SIZE=16384", "-jar", JAR, "-charset", "UTF-8", "-tpng", "-o", PNG] + files
    r = subprocess.run(cmd, capture_output=True, text=True)
    print(r.returncode, (r.stdout + r.stderr)[-2000:])


if __name__ == "__main__":
    write()
    render()
