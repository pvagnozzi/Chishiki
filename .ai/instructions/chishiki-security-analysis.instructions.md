---
applyTo: 'src/security/**/*.cs,src/ingestion/security/**/*.cs,tests/Chishiki.Security*/**/*.cs'
description: Security interchange, typed analysis, incremental ingestion and PostgreSQL projection rules.
---

# Security Analysis and Ingestion

Read `docs/security-analysis-and-ingestion.md` for the implemented contracts and limitations.

- Keep intelligence facts, executable rules and findings separate.
- Preserve original records and source applicability trees; never flatten AND/OR/NOT semantics into package lists.
- Preserve native Semgrep, Sigma, Nuclei, OVAL and YARA payloads without executing them automatically.
- Never infer safety from missing inventory, unsupported version ordering or unavailable evaluators.
- Keep source-scoped withdrawal and trusted product-scoped VEX semantics distinct from global CVE identity.
- Compare canonical content or JSONB before writing; replay must not rewrite unchanged domain records.
- Increment normalization/compiler/evaluator versions when their semantics change, so stored projections are rebuilt without resetting feed checkpoints.
- Persist source data, normalized projections and rules in bounded transactions. Advance checkpoints only after successful source completion.
- Artifact children are complete source/document snapshots; never infer deletion from an incomplete source feed.
- Respect source advisory locks. Runtime credentials should not need DDL privileges; schema application is explicitly authorized.
- Original artifacts and ingestion reports are separate from normalized data. Report actual committed inserted/updated/unchanged counts.
- Never log raw payloads, credentials, exception bodies or sensitive scanner paths.
- Use the NuGet comparator only for NuGet. Other ecosystems, Git ancestry and native environment evaluation remain explicit capability boundaries.
- Keep custom document extensions during round-trip serialization; structural parsing is not proof of full standard-schema compliance.
