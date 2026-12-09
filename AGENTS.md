# Working in PickleVerse

These instructions apply to the entire PickleVerse repository. See [README.md](README.md) for setup and environment configuration.

## Workflow

- Check Git status and review existing changes before editing. Preserve the user's work in progress and keep changes within the requested scope.
- Read the relevant code and follow the architecture and conventions of the area you are changing. Prefer existing logic, scripts, and tools.
- When tracing a flow or dependency across components, use Graphify if the tool and a code graph are available. Verify important findings against the source code. If Graphify or the graph is unavailable, inspect the source directly.
- Make changes and run tests locally. Commit, push, or deploy only when the user requests the specific action.
- Edit reports, slides, and submission documents only when requested. If a code change makes any of these documents inaccurate, identify the document and the section that needs updating in your handoff.

## Unity UI

- Author all Unity UI in the Unity Editor with Canvas and uGUI components in the Hierarchy. Do not generate UI GameObjects or components through runtime code or Editor scripts. Use code to bind data, handle events, and control existing UI.
- When a UI needs its own scene, create it under [Scenes/UI](My%20project/Assets/Scenes/UI/).
- UI that can be reused in multiple places may be authored as a Canvas/uGUI prefab under [Prefabs/UI](My%20project/Assets/Prefabs/UI/). Place prefab instances in the Hierarchy of each scene that uses them.

## Explaining commands

- When the user asks about a Linux command or any other command-line command, explain in English what it does and what each part means.
- Explain each flag used in the command in English. Where applicable, list a few other commonly used flags and explain what each one does in English.

## Source code and documentation

| Area | Location |
| --- | --- |
| Unity game, gameplay, UI, and networking | [My project/](My%20project/) |
| .NET backend | [src/Backend/](src/Backend/), [layered architecture](Doc/Backend_Layering_20261031.md) |
| PostgreSQL | [src/Database.sql](src/Database.sql) contains the schema and seed data |
| Admin web app | [src/Frontend/](src/Frontend/), [frontend guide](src/Frontend/README.md) |
| AI Coaching and models | [src/AiService/](src/AiService/), [AI Service guide](src/AiService/README.md), [data contracts](contracts/) |
| Testing | [src/Testing/](src/Testing/), [test guide by component](src/Testing/README.md) |
| Docker and deployment | [deploy/](deploy/), [Docker Hub workflow](.github/workflows/dockerhub.yml), and the Compose files at the repository root |
| Capstone documentation | [Doc/Project_report/](Doc/Project_report/) |

## Testing and handoff

- Run the tests or checks relevant to your changes. Use the [testing guide](src/Testing/README.md) to choose the appropriate commands, environment, and test data.
- In your handoff, report what you ran, the results, and what remains unverified. For any check you could not run, explain why.

## Database schema changes

- Staging is the current deployment environment. PostgreSQL schema changes may be applied directly to the staging database without a versioned migration.
- For each schema change, update [src/Database.sql](src/Database.sql) and verify that a fresh database can be initialized from it.

## Development database

- When a task requires a database reset, you may reset the local PickleVerse development PostgreSQL database. Before proceeding, verify the active environment, database host and name, and the container if Docker is in use.
- This permission applies only to the local PickleVerse development database. If you cannot verify the target, stop the reset and report the blocker.
- Use [src/Database.sql](src/Database.sql) to recreate the schema and seed data. Check the [database setup guide](README.md#khởi-tạo-database-mới) against the active configuration.
