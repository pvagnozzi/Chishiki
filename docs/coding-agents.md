# Coding-agent configuration

## One source, separate runtime adapters

Edit only `.ai/project.md`, `.ai/project-reference.md`, `.ai/instructions/`, `.ai/agents/`, `.ai/prompts/` and `.ai/skills/`.
The existing Copilot catalog was copied in full, including bundled references, scripts, assets and license files.
`project-reference.md` retains the detailed architecture document, including planned features; the live tree is authoritative.
Generated copies use no symlinks (portable to Windows and clean clones).

| Runtime | Directory | Native entry point / specialization |
| --- | --- | --- |
| GitHub Copilot | `.github/` | `copilot-instructions.md`, scoped instructions, `.agent.md` profiles, skills |
| Claude Code | `.claude/` | root `CLAUDE.md` imports `.claude/CLAUDE.md`; scoped `rules/`, native `agents/`, skills |
| Antigravity | `.agent/` | always-on `rules/chishiki.md`; specialist `workflows/`, skills |
| Cursor | `.cursor/` | always-on and scoped `.mdc` rules, skills; profiles read explicitly |
| OpenAI Codex | `.codex/` | root `AGENTS.md`; native skills via generated `.agents/skills/` bridge; profiles read explicitly, not fabricated native subagents |
| Gemini CLI | `.gemini/` | root `GEMINI.md` imports `.gemini/GEMINI.md`; skills; profiles/prompts read explicitly |
| Windsurf | `.windsurf/` | always-on rule, specialist workflows, skills |
| Pi | `.pi/` | root `AGENTS.md`, native `.agents/skills/` and `/agent-<name>` prompt templates; profiles are not automatically spawned agents |

`.agents/skills/` is a generated native-discovery bridge for Codex and Pi, not another editable source. Its bundled skill links use `.agents/skills/`; other catalog links use canonical `.ai/` paths so neither runtime inherits the other's adapter paths.
Pi deliberately has no generated `.pi/skills/` duplicates. Gemini may prefer this interoperable alias over `.gemini/skills/`; both contain equivalent guidance.

Versions of agent clients differ: enable skills where required and reload the client after generation.
Native discovery/behavior must be smoke-tested in each installed client. Other agents can use root `AGENTS.md` and read the catalog explicitly; this is not a promise of native integration with every future product.

### Conflict resolution

The canonical hierarchy is documented in `.ai/project.md` and propagated to all entry points. Chishiki-specific rules override generic catalog advice; `.editorconfig` controls formatting, and live project files control versions and paths. Equally specific unresolved conflicts require clarification before risky actions.

File globs and task/domain requirements both apply. Legacy .NET Framework, blog, memory-bank, spec-driven and tracking guides are opt-in or limited to existing matching artifacts, not universal task requirements. Orchestration profiles require user authorization and runtime support. Persistent lessons and memories are not created automatically.

All generated instruction and profile bodies, including Copilot copies and native scoped rules, carry runtime boundaries. Copilot retains provider metadata; other adapters do not interpret it as permissions. Copilot asset-authoring guides remain on-demand catalogs outside Copilot rather than native auto-loaded rules. Output paths are checked case-insensitively to prevent Windows collisions.

### Portability boundaries

- Copilot-specific metadata is preserved in Copilot. Other adapters retain profile descriptions and bodies but discard tool allowlists, model pins and handoffs; names are not equivalent across runtimes.
- Examples in catalog bodies may describe provider-specific tools or workflows. They are reference material, not permissions or installed integrations. Use available runtime tools and user-authorized delegation only.
- File glob scope is native in Claude and Cursor and retained explicitly in other instruction catalogs. Other runtimes load relevant guides on demand rather than enabling hundreds of rules globally.
- Copilot asset-authoring guides remain useful for editing Copilot adapters, not as schemas for other clients.
- Skills preserve portable Agent Skills frontmatter and their full bundles. Third-party skill dependencies, external services and licensing still need review; generation does not install or execute them.
- MCP endpoints, credentials and user permissions are deliberately not copied or changed. Existing `.mcp.json` and runtime-specific MCP settings remain user-managed.
- The former thought-logging rule now requests factual summaries, not private reasoning or automatic root scratch files. Conflicting policy hierarchy text was corrected.

## Generate and verify

Requires Python 3.10+ (standard library only), Git and Bash for hooks (Git Bash on Windows).

```sh
python scripts/sync-agent-assets.py
python scripts/sync-agent-assets.py --check
python -m unittest discover -s scripts/tests -p 'test_sync_agent_assets.py'
bash scripts/install-agent-hooks.sh
```

Review and stage `.ai/` and generated outputs together. Do not edit generated copies: manual generation overwrites owned outputs.
`.ai/generated-files.json` records ownership and allows obsolete generated files to be removed; unrelated custom files are preserved.
New custom profiles/skills intended for every client belong in `.ai/`. Runtime-specific personal files should use names not owned by the generator.

## Alignment triggers

- **pre-commit:** checks the Git index snapshot, not unstaged sources. Refuses inconsistent commits; does not stage or rewrite files. Existing C# formatting logic remains, but its missing engine only blocks commits containing C# files.
- **post-checkout (branch changes), post-merge:** regenerate from canonical sources only if generated files have no local changes; otherwise skip with an explanatory message. No network, staging or commits.
- **pre-push:** verifies the working tree. CI is the authoritative check on committed/pushed content.
- **GitHub Actions:** tests the generator and rejects drift on every push and pull request, with manual dispatch available. It has read-only permissions and does not auto-commit. Configure the `verify` job as a required branch-protection check if desired.

Hooks are repository-local and **not enabled automatically by Git clone**. Run the installer once per clone. It refuses conflicting hook locations and preserves existing hooks. This workspace already uses `.githooks`.
Git has no portable post-edit event: after editing `.ai/`, run the generator. The commit gate guarantees edits cannot silently diverge in a normal commit; CI covers skipped hooks.

## Importing upstream Copilot resources

`scripts/Update-CopilotAssets.ps1` now routes its existing `.github/{skills,instructions,agents,prompts}` mappings into `.ai/` instead of overwriting adapters.
After importing, review upstream changes, safety instructions, local customizations and licenses, then regenerate. Downloads are never run by Git hooks or CI.
The updater still retains its original conservative import behavior; it is not an automatic three-way merge of upstream and local edits.

## References

- [Agent Skills specification](https://agentskills.io/specification)
- [Claude Code memory and rules](https://code.claude.com/docs/en/memory)
- [Claude Code subagents](https://code.claude.com/docs/en/sub-agents)
- [Codex AGENTS.md](https://developers.openai.com/codex/guides/agents-md)
- [Cursor rules](https://docs.cursor.com/context/rules)
- [Gemini CLI project context](https://geminicli.com/docs/cli/gemini-md/)
- [Windsurf rules](https://docs.windsurf.com/windsurf/cascade/memories)
- [Antigravity documentation](https://antigravity.google/docs)
