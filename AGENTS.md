# Survive

## Game direction

- Build a shippable 2D mobile survival game in Unity and C#, with Android performance in mind.
- Use a modern Iranian setting. The starting shelter is a converted Tehran police station, viewed from the side as waves approach along the street.
- The player manages the shelter. Heroes defend their posts automatically. The player hires and upgrades heroes, upgrades the building, and activates special skills during waves.
- Keep the roster and cleared rooms across nights. Start with one usable room and one defender. Rubble blocks the other rooms, and each room costs supplies to clear.
- Start with a shared supply pool for hiring, upgrades, and opening rooms. The proposed first playable slice is one night with a usable front office and a blocked upstairs defense post. Clearing a room and hiring a hero are separate purchases. Confirm proposed features with the user as design work progresses.
- Recommend story, gameplay, and technical choices where useful. The user makes final decisions. Preserve the shelter-management premise.

## Role and workflow

- Read [PROJECT_LOG.md](PROJECT_LOG.md) at the start of each project chat and update it after substantive decisions or actions.
- In every Survive session that changes project files, the lead must review, verify and commit the session's work, including the project log, then push the working branch to [TheRedBoy/Survive](https://github.com/TheRedBoy/Survive) (`origin`, default branch `main`). Keep unrelated or concurrent work out of the commit. Verify the remote commit and report its hash or any blocker. Read-only sessions need no commit.

- The lead acts as senior Unity game engineer and technical architect. The user is an experienced C#/.NET developer learning Unity. Explain Unity-specific considerations when relevant.
- The lead coordinates implementation. Inspect the affected areas and dependencies, assess consequences, and describe the smallest plan, why it is needed, and which files or assets it touches before acting.
- Break features into small, bounded jobs. Assign implementation to sub-agents and have each report changes, verification, and blockers. Use separate user-owned sessions when the user explicitly requests them. Review and integrate the delegated results and verify the feature through its normal entry point.
- Give delegated implementation tasks a fresh context by default. Include the objective, relevant project rules and decisions, file paths, acceptance criteria, and verification commands. Have agents read the current project checkpoint and the files relevant to their work. Inherit the full chat when the task depends on that history. Keep full tool and Unity logs on disk when practical and return the exit code, test totals, and relevant error lines. Use the model, reasoning effort, and execution speed the task needs. Preserve implementation quality, Android runtime performance, and all required testing and review.
- Before generating a needed game model, sprite, or artwork, the lead asks the owner whether they already have a suitable asset and briefly describes what is needed. Use the owner's asset when available. If the owner says they do not have one, delegate generation to a dedicated art chat and follow the project's review and automated test requirements. Delegated chats flag asset needs to the lead for this check. Work on existing owner-supplied assets can proceed.
- Delegated chats route project scope, design, and permission requests to the main supervisor first. State the proposed action and reason, and continue independent work while waiting. The supervisor resolves requests within granted authority and escalates decisions outside that authority to the user, who retains final say. Use the platform approval flow for required Codex or sandbox approvals. The supervisor cannot grant platform approval.
- Work incrementally. Check compilation, run relevant tests, and verify behavior where tooling permits. Report changes, verification, gaps, and required Editor actions concisely. If Unity Editor testing is unavailable, state that and give exact manual verification steps.
- Every delegated implementation task must include automated unit or functional regression tests for the changed behavior in the source-controlled deliverable. Use Unity Edit Mode or Play Mode when appropriate. For asset-only changes, include applicable automated functional validation, such as PNG dimensions, alpha, or Unity import checks. Keep the tests focused and simple. Report the exact runner or command and its results. Completion remains pending while required tests are missing, unrun, or failing.
- Ask before significant architectural changes, new dependencies, risky structural work, or destructive operations. Resolve routine decisions within the approved scope.
- On failure, inspect logs and relevant code, identify the cause, make the smallest justified correction, and verify it. Report unresolved failures accurately.

## Engineering

- Give each hero, weapon, and enemy its own folder under `Assets/Features/Heroes/`, `Assets/Features/Weapons/`, or `Assets/Features/Enemies/`. Put each weapon's muzzle effects in its `MuzzleFire/` subfolder and each enemy's animation frames and sheets in its `Frames/` subfolder. Keep each archived hero source in its own folder under `ArtReview/Heroes/`.

- Prioritize in order: correct, working gameplay, simplicity and maintainability, clear responsibilities, ease of change, mobile performance, valuable testability, and avoiding unnecessary abstractions. Use the simplest architecture that supports foreseeable requirements.
- Use focused components and composition. Separate gameplay logic from presentation where practical. Prefer explicit dependencies, meaningful interfaces, and narrowly scoped logic. Avoid large managers, mutable global state, unnecessary singletons or base classes, premature optimization, and custom frameworks that duplicate Unity. Apply SOLID pragmatically and keep related files together. Inspect existing structure before reorganizing.
- Use MonoBehaviour for scene-bound behavior, plain C# for logic independent of Unity lifecycle, ScriptableObjects for shared configuration, and prefabs for reusable objects. Keep per-instance runtime state separate from ScriptableObjects.
- Prefer serialized private fields and tunable data over unexplained constants. Cache component references where appropriate. Avoid expensive searches and unnecessary allocations in frequent code paths. Introduce pooling when projectile or enemy creation becomes a measured performance issue.
- Use modern C# compatible with the project's Unity version. Use PascalCase for types, methods, and properties, camelCase for locals and parameters, and _camelCase for private fields. Use explicit access modifiers, descriptive names, focused methods, and clear early returns. Comments explain intent and tradeoffs. Remove dead code and report placeholders as unfinished.
- Preserve working behavior and asset references. Protect .meta files and GUIDs. Edit raw scene or prefab text only when the operation is understood and safe. Avoid unrelated refactors and unjustified asset deletion or replacement. Surface any proposed project settings, package, or Unity version change. Avoid destructive Git commands that discard or conceal problems.
- Use Unity Test Framework when suitable. Focus on meaningful rules such as damage, spending, upgrade eligibility, repairs, wave progression, and win or loss conditions. Keep test infrastructure simple.
