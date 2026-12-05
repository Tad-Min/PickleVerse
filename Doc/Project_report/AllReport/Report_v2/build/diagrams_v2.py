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

OVERALL = r"""@startuml r3v2_overall_flow
!include _style.iuml
|Player|
start
:Register, verify the e-mail and sign in\n(WF-01; BR-01 – BR-05);
|PickleVerse system|
if () then ([first sign-in and Beginner, BR-07])
  :Run the 17-step tutorial;
else ([else])
endif
|Player|
:Practise drills online or offline\n(WF-01);
|PickleVerse system|
:Apply each attempt once, stars and first reward\n(BR-18, BR-20, BR-21);
|Player|
:Play a bot match (WF-02);
|PickleVerse system|
:Settle the result and analyse the telemetry\n(BR-29, BR-32, BR-50);
|Player|
:Read the tip and open the recommended drill;
if () then ([wants to play online])
  |PickleVerse system|
  if () then ([membership active, BR-58])
    |Player|
    :Search a ranked match or play in a room\n(WF-03);
    |PickleVerse system|
    :Run the match on the dedicated server;\nsave the result and Elo once\n(BR-23 – BR-29, BR-66);
    |Player|
    if () then ([misconduct seen in a finished match, BR-41])
      :Report the player (WF-04);
      |Administrator|
      :Review the report and decide with a reason\n(BR-42, BR-44);
    else ([else])
    endif
  else ([else])
    |Player|
    :Buy the membership through PayOS\n(BR-59, BR-60);
  endif
else ([else])
endif
|Administrator|
:Edit and publish lessons (WF-04; BR-45, BR-47);
|PickleVerse system|
:New attempts use the published lesson;
stop
@enduml
"""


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
    with open(os.path.join(SRC, "r3v2_overall_flow.puml"), "w", encoding="utf-8") as f:
        f.write(OVERALL)


def render():
    files = [os.path.join(SRC, n) for n in sorted(os.listdir(SRC)) if n.endswith(".puml")]
    cmd = [JAVA, "-Djava.awt.headless=true", "-DPLANTUML_LIMIT_SIZE=16384", "-jar", JAR, "-charset", "UTF-8", "-tpng", "-o", PNG] + files
    r = subprocess.run(cmd, capture_output=True, text=True)
    print(r.returncode, (r.stdout + r.stderr)[-2000:])


if __name__ == "__main__":
    write()
    render()
