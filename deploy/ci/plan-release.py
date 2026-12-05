"""Select PickleVerse checks and builds from a Git comparison."""

import json
import os
import re
import subprocess
from pathlib import Path


COMPONENTS = ("api", "ai", "web", "server")
UNITY = "My project/"
PROTOCOL = UNITY + "Assets/Scripts/Multiplayer/Services/MultiplayerSceneConfiguration.cs"
COMMIT = r"[0-9a-f]{40}"
BUILD_PATHS = {
    "api": ("src/Backend/", "deploy/api/", "contracts/"),
    "ai": ("src/AiService/", "contracts/"),
    "web": ("src/Frontend/", "deploy/web/"),
    "server": (UNITY + "Assets/", UNITY + "Packages/", UNITY + "ProjectSettings/", "deploy/game-server/"),
}
CHECK_PATHS = {
    "api": ("src/Testing/Backend/", UNITY + "Assets/Scripts/"),
    "ai": ("src/Testing/AiService/",),
    "web": ("src/Testing/Frontend/",),
    # The Unity EditMode suite runs whenever the game client or its tests change.
    "unity": ("src/Testing/Unity/", UNITY + "Assets/", UNITY + "Packages/", UNITY + "ProjectSettings/"),
}
API_BUILD_FILES = {
    "global.json", "Directory.Build.props", "Directory.Build.targets", "Directory.Packages.props", "NuGet.Config",
}
UNITY_API_SETTINGS = UNITY + "Assets/Resources/BackendApiSettings.asset"


def git(*args):
    return subprocess.check_output(["git", *args])


def protocol(source):
    return int(re.search(rb"\bProtocolVersion\s*=\s*(\d+)", source)[1])


def classify(paths, protocol_changed, full=False):
    build, checks = set(), set()
    deploy = False
    for path in paths:
        if path.endswith((".md", ".md.meta")):
            continue
        if path.startswith(("deploy/ci/", ".github/workflows/")) or path in {".dockerignore", ".gitattributes"}:
            full = True
        build.update(component for component, prefixes in BUILD_PATHS.items() if path.startswith(prefixes))
        checks.update(component for component, prefixes in CHECK_PATHS.items() if path.startswith(prefixes))
        schema_changed = path == "src/Database.sql" or path.startswith("src/Migrations/")
        if schema_changed or path == UNITY_API_SETTINGS:
            checks.add("api")
        if schema_changed or path == "docker-compose.linux.yml":
            deploy = True
        if path in API_BUILD_FILES:
            build.add("api")
    if protocol_changed:
        build.update(("api", "server"))
    if full:
        build.update(COMPONENTS)
    checks.update(build)
    if build & {"ai", "server"}:
        checks.add("api")
    if "web" in checks:
        checks.add("api")  # Admin browser tests need a live test API and database.
    if "server" in build:
        checks.add("unity")
    return build, checks, deploy or bool(build)


def main():
    head = os.environ["GITHUB_SHA"]
    pull_request = os.environ["GITHUB_EVENT_NAME"] == "pull_request"
    base = os.environ.get("PKV_PR_BASE", "")
    images = {}
    full = os.environ.get("PKV_FULL_REBUILD") == "true"
    state_file = os.environ.get("PKV_DEPLOY_STATE_FILE")
    if not pull_request and (state_file or not full):
        if not state_file:
            raise ValueError("Missing deployment state for release planning")
        state = json.loads(Path(state_file).read_text(encoding="utf-8"))
        if not re.fullmatch(r"[0-9a-f]{64}", state["token"]):
            raise ValueError("Invalid deployment state token")
        release = state["release"]
        if state["pending"] or release is None:
            full = True
        elif not full:
            base = release["commit"]
            images = release["images"]
            prefix = re.escape(os.environ["PKV_DOCKER_REPOSITORY"])
            if set(images) != set(COMPONENTS) or any(
                not re.fullmatch(prefix + r"@sha256:[0-9a-f]{64}", ref) for ref in images.values()
            ):
                raise ValueError("The deployed image references are invalid for this repository")
    paths = []
    current_protocol = protocol(Path(PROTOCOL).read_bytes())
    protocol_changed = False
    if not full:
        if not re.fullmatch(COMMIT, base) or subprocess.run(
            ["git", "merge-base", "--is-ancestor", base, head], check=False
        ).returncode:
            print("No usable comparison commit; rebuilding all components.")
            full = True
        else:
            paths = [os.fsdecode(p) for p in git("diff", "--name-only", "-z", "--no-renames",
                                                 base, head, "--").split(b"\0") if p]
            # For PRs, a change to this file also runs API checks. Release
            # planning can compare the actual protocol stored with the images.
            protocol_changed = PROTOCOL in paths if pull_request else release["protocol"] != current_protocol
    build, checks, deploy = classify(paths, protocol_changed, full)
    output = {
        "build": " ".join(c for c in COMPONENTS if c in build),
        "test_api": str("api" in checks).lower(),
        "test_ai": str("ai" in checks).lower(),
        "test_web": str("web" in checks).lower(),
        "test_unity": str("unity" in checks).lower(),
        "native": str("server" in build).lower(),
        "release": str(not pull_request and deploy).lower(),
        "images": json.dumps(images, separators=(",", ":")),
        "protocol": str(current_protocol),
    }
    print(f"Base: {base or 'first deployment'}; build: {output['build'] or 'none'}; "
          f"checks: {', '.join(sorted(checks)) or 'none'}; publish: {output['release']}")
    with open(os.environ["GITHUB_OUTPUT"], "a", encoding="utf-8") as stream:
        for key, value in output.items():
            print(f"{key}={value}", file=stream)


if __name__ == "__main__":
    main()
