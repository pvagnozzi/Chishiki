# Cybersecurity ingestion and common rule engine assessment

> Historical pre-implementation assessment. See `docs/security-analysis-and-ingestion.md` for the implemented pipeline, database schema and current capability boundaries.

## Executive decision

The ten cybersecurity ingestion drivers do not ingest a common executable rule language. They ingest vulnerability advisories, affected-version constraints, taxonomy entries and exploit intelligence.

There is no established universal standard that losslessly converts these records, SAST data-flow queries, dependency matching and runtime probes into one executable rule language.

Recommended architecture: a common, versioned rule envelope and evidence model, with typed predicates and specialized execution adapters. Use established interchange standards at the boundaries:

- **OSV** for package vulnerability data and ecosystem-aware version ranges.
- **CSAF** for product-oriented advisories and product status; retain original NVD applicability trees internally rather than assuming an OSV conversion can represent them.
- **CycloneDX or SPDX** for software inventories; prefer CycloneDX initially because the repository already provisions Syft.
- **OpenVEX / CSAF VEX / CycloneDX VEX** for contextual affectedness assertions, not inferred absence of vulnerabilities.
- **SARIF 2.1.0** for analysis results and rule metadata, not executable rule logic.
- **Roslyn and Semgrep**, with optional CodeQL adapters, for code analysis. Do not translate their advanced queries into generic text matching.

The proposed internal rule envelope is a Chishiki design, not a new public standard or an already implemented capability.

## 1. Complete driver inventory

All paths below are relative to `src/ingestion/security/vulnerability/`.

| Driver project suffix | Source data and existing mapping | Suitable role in a common engine | Automatic executable conversion |
| --- | --- | --- | --- |
| `Drivers.Osv` | OSV JSON export; package ecosystem/name/purl, explicit affected versions, SEMVER/ECOSYSTEM/GIT ranges and introduced/fixed/last_affected/limit events | Dependency or commit applicability predicates | Strongest starting point, provided ecosystem comparison and Git history are supported |
| `Drivers.GitHubAdvisory` | Global GHSA JSON; aliases, CWE references, package ecosystem/name, vulnerable range and first patched version; CVSS/EPSS | Package applicability plus prioritization enrichment | Partial; parse ranges with the correct ecosystem grammar |
| `Drivers.Nvd` | CVE JSON, CPE matches and version boundaries, CWE, CVSS, CISA enrichment | Product/environment applicability and severity enrichment | Partial; current mapping loses applicability-tree operators |
| `Drivers.MitreCve` | CVE JSON 5-style CNA and ADP containers; affected product JSON, references, metrics, rejection/withdrawal | Source-provided product/version applicability and lifecycle | Partial; affected/defaultStatus/version changes must first be parsed structurally |
| `Drivers.VulnCheck` | Configurable CVE index; descriptions, CWE, references, metrics, KEV indicators and actions | Vulnerability and exploitation enrichment | Not currently sufficient for applicability: mapper does not populate affected products |
| `Drivers.CisaKev` | Known exploited CVEs, vendor/product display names, ransomware evidence, required action and deadline | Risk and remediation prioritization | Not a detector; no precise package/version constraints |
| `Drivers.Cwe` | MITRE weakness catalog, taxonomy containers, relationships, descriptions and qualitative metrics | Classification and curated SAST-rule associations | No general automatic conversion from weakness prose to reliable SAST |
| `Drivers.Capec` | MITRE attack-pattern catalog, categories/views, CWE and ATT&CK relationships | Threat classification, control selection and analysis context | No general automatic conversion from attack descriptions to executable checks |
| `Drivers.ExploitDb` | CSV exploit/shellcode indexes, source metadata and related CVEs | Passive exploit evidence and analyst references | No; indexed exploit code must not be executed by ingestion or the rule engine |
| `Drivers.CertCc` | VU notes, sometimes multi-CVE, narrative impact/remediation, legacy CVSS and references | Advisory enrichment and curated applicability evidence | Usually manual/partial; mapper has no structured affected-product predicates |

These are ten source-driver families, not ten ready-to-run rule packs. The host registers all ten; VulnCheck is opt-in and requires a token.

## 2. Existing foundations and integration points

### Already present

- `SecurityEntry` stores source identity, entry kind, aliases versus related identifiers, references, metrics and affected products.
- `UnifiedSecurityEntry.Sources` preserves the **normalized contributions** from individual sources. This is useful provenance, but is not the original raw source document.
- `AffectedProduct`, `VersionRange` and `VersionRangeEvent` already provide a starting point for typed package constraints.
- `SecurityEntryNormalizer` merges source contributions by shared aliases and retains related identifiers separately.
- PostgreSQL persistence stores serialized normalized `SecurityEntry` / `UnifiedSecurityEntry` payloads.
- `src/agents/plugins/Chishiki.Agent.Plugins.CodeAnalysis/CodeAnalysisPlugin.cs` already uses Roslyn for compiler diagnostics, complexity and API surface. It is not a complete security taint-analysis engine.
- `src/infrastructure/aspire/Chishiki.Infrastructure.Aspire.AppHost/AppHost.cs:186` provisions an opt-in security profile including Semgrep, SonarQube, Dependency-Check, Trivy, Gitleaks, Syft, Grype, BinSkim and runtime scanners.

### Not established by the inspected code

There is no common executable security-rule contract, source-to-rule compiler, evaluator capability registry, unified scanner-result ingestion pipeline or SARIF export in the inspected security subsystem.
The Aspire profile and mounted output volumes provision tools; they do not by themselves establish an end-to-end rule execution and result-normalization pipeline. The inspected Dockerfiles primarily wrap pinned upstream images.

## 3. Data-model gaps that must be addressed before matching

These are architectural/data fidelity observations, not claims of exploitable application vulnerabilities.

### 3.1 NVD configuration logic is flattened

`Drivers.Nvd/NvdEntryMapper.cs:171-236` recursively extracts CPE matches into a flat affected-product list. It does not preserve configuration/node `operator`, `negate`, tree structure or match-criteria identity.

An applicability condition such as `vulnerable application AND required operating system` must not become `application OR operating system`. Non-vulnerable CPE leaves can describe environmental prerequisites; they are not simply records to discard.

**Required:** retain the full source configuration and compile it into an expression tree with AND, OR, NOT and typed CPE leaves. Evaluate against the whole inventory/environment, not just one package.

The same mapper uses `cpe.Split(':')` for display vendor/product fields. Escaped CPE separators require a real CPE parser for matching; use the retained full CPE string, not the display fields, as authority.

### 3.2 GitHub ranges are still strings

`Drivers.GitHubAdvisory/GitHubAdvisoryEntryMapper.cs:271` stores vulnerable range and patched version as text.

**Required:** preserve the original expression and source grammar, then compile supported expressions using an ecosystem-aware adapter. Do not use one generic SemVer comparator or `System.Version` for all ecosystems.

### 3.3 CVE affectedness is raw product JSON

`Drivers.MitreCve/MitreCveDriver.cs:157-175` retains product JSON in `AffectedVersions`. This can preserve default status, version type, lessThan/lessThanOrEqual and per-version status changes, but those values are not typed executable predicates.

**Required:** parse the affected object into structured constraints and preserve unsupported extensions. Apply CNA/ADP provenance and conflict policy rather than silently combining everything as equivalent assertions.

### 3.4 OSV is closest to executable package constraints, not a universal schema

`Drivers.Osv/OsvDriver.cs:110-140` retains explicit affected versions, range type, repository and ordered events.

**Required:** honor inclusive/exclusive boundaries and multiple disjoint intervals. Git ranges require commit ancestry and a repository identity, not lexical ordering. ECOSYSTEM ranges require ecosystem-specific ordering.

`ecosystem_specific` / `database_specific` source extensions are not generally represented as dedicated model fields. Retain the full source record so future adapters can use those details.

### 3.5 Enrichment does not establish affectedness

VulnCheck, CISA KEV, CERT/CC and Exploit-DB cannot currently supply precise applicability predicates from their mapped records.

A KEV match means a CVE is known exploited somewhere, not that the scanned application is affected. An exploit reference does not prove reachability or successful exploitation of the scanned target.

### 3.6 Taxonomy relationships need explicit edge types

`Drivers.Cwe/MitreCatalogReader.cs:147-251` maps related identifiers and retains some relationship nature in reference metadata. `RelatedEntries` itself is an untyped identifier collection.

**Required:** represent relationships with predicate, direction, source and confidence, for example `weakness-of`, `attack-pattern-for`, `exploit-for` and `alias-of`. Preserve the current distinction between aliases and related entries. A multi-CVE CERT note or an exploit must not be merged with each referenced CVE as the same entity.

### 3.7 Display normalization must not rewrite matching syntax

`SecurityEntryNormalizer.cs:74-81, 154-165` uses HTML decoding/NFC/trim on affected and fixed-version text as well as display text. A future rule compiler should consume untouched structured source fields, not display-normalized syntax or strings containing JSON.

### 3.8 Raw provenance and lifecycle need stronger contracts

Persist original payload bytes or a content-addressed blob, source schema version, fetch timestamp, hash and mapper version. Normalized contributions alone cannot reconstruct information already discarded by a mapper. Re-ingestion is necessary for NVD applicability-tree recovery.

`SecurityEntryNormalizer.cs:249` aggregates source withdrawal times into a canonical value. A future evaluator must resolve withdrawal/rejection per source and authority: withdrawal by one provider is not automatically global proof that the CVE does not apply.

## 4. Standards assessment

| Format/language | What it standardizes | Recommendation / limitation |
| --- | --- | --- |
| OSV | Open-source vulnerability records, packages, ranges and aliases | Adopt for the package-vulnerability interchange boundary; cannot model SAST queries or arbitrary NVD environment trees |
| CSAF | Security advisories, product trees, relationships and product-specific status | Add an advisory adapter when needed; not an executable SAST DSL and not a lossless substitute for every original source |
| CycloneDX / SPDX | Software bill of materials and related supply-chain metadata | Normalize scanner inputs into an inventory; neither is a universal detector language |
| OpenVEX / CSAF VEX / CycloneDX VEX | Contextual vulnerability affectedness and investigation/fix status | Apply only to matching products/versions from trusted issuers; unknown is not not_affected |
| SARIF 2.1.0 | Findings, rule metadata, locations, flows, fingerprints and suppressions | Use for common results/export; a SARIF rule descriptor is not executable logic |
| Semgrep YAML | Executable code patterns and supported taint-analysis rules | Reuse for SAST; preserve the engine-specific payload and supported analysis scope |
| CodeQL / Roslyn analyzers | Semantic analysis and data/control-flow queries for code | Specialized execution adapters; query licensing and runtime capabilities must be evaluated before choosing CodeQL |
| OVAL | Machine-readable system, package and configuration assessment definitions | Useful optional adapter for endpoint/system assessment, not a universal source-code analysis engine |
| Sigma | Log-event detection rules | Future telemetry adapter, not the initial format for SAST/SCA |
| YARA / Nuclei templates | File signatures / active runtime checks | Separate optional adapters; do not treat signature hits or probes as equivalent to package or data-flow evidence |
| Rego/OPA, CEL or .NET rule libraries | Policies or decisions over supplied facts | Useful for correlation and risk policy, not replacements for AST, taint or ecosystem version matching |

A common execution API is feasible. Lossless conversion of arbitrary executable languages into one predicate DSL is not.

## 5. Proposed common rule contract

Use a versioned JSON schema plus strongly typed .NET contracts. Normalize common metadata and evidence, while retaining an adapter-specific executable artifact where necessary.

Suggested envelope fields:

- `schemaVersion`, stable `ruleId`, `ruleVersion`, title and description.
- `kind`: dependency, product-environment, source-pattern, source-taint, configuration, secret, binary or runtime.
- `references`: CVE/GHSA/OSV/CWE/CAPEC identifiers, with explicit relationship kinds.
- `provenance`: source ID, source entry ID, source schema, raw artifact hash, mapper version and retrieval time.
- `applicability`: language, ecosystem, platform and required inventory facts.
- `predicate`: a typed expression tree (`AllOf`, `AnyOf`, `Not`, `PackageRange`, `CpeMatch`, `CommitRange`, `FactComparison`).
- `execution`: evaluator ID, supported version, required capabilities and optional original rule/query artifact.
- `expectedEvidence`: component identity, dependency path, source location, data-flow path, runtime observation or configuration value.
- `lifecycle`: active, withdrawn, rejected or superseded, with source authority.
- `validation`: positive/negative regression fixtures, review status and rule-pack signature/digest.

Do not put arbitrary imported C# expressions or unrestricted scripts into the common envelope. Reject unknown predicates; report unsupported evaluation rather than silently substituting a weaker matcher.

Separate three contracts:

1. **IntelligenceRecord:** an advisory, weakness, attack pattern or exploit observation.
2. **ExecutableRule:** a reviewed detector or applicability predicate with explicit required inputs.
3. **Finding:** evidence-bound result with affectedness, confidence, rule/data versions and locations.

A predicate result should be `Match`, `NoMatch`, `Unknown` or `Unsupported`. Neither missing inventory nor missing version comparison can imply safety. A SAST match also requires its own evidence/triage semantics; not every match is an exploitable vulnerability.

## 6. Recommended engine topology

```text
Source drivers -> original artifacts + IntelligenceRecord
                                  |
                                  v
                    source-specific rule compilers
                                  |
SBOM + code facts + environment -> Common analysis coordinator
                                  |
             +--------------------+---------------------+
             |                    |                     |
       SCA/version matcher   SAST adapters        risk/policy evaluator
       OSV/CPE/Git           Roslyn/Semgrep        KEV/EPSS/CVSS/VEX
             |                    |                     |
             +--------------------+---------------------+
                                  |
                      Finding + explainable evidence
                                  |
                         SARIF / API / reports
```

For this .NET-focused repository, start with a .NET coordinator and typed dependency matching. Use `NuGet.Versioning` for NuGet semantics, distinct adapters for other ecosystems, a proper CPE matcher and Git ancestry checks. Evaluate availability and maintained implementation choices before adding dependencies.

Reuse the existing Semgrep provisioning and Roslyn plugin, but expand Roslyn to project/solution-aware semantic analysis when implementing security rules. Compiler diagnostics over standalone source are not sufficient for cross-method taint analysis.

Keep risk-policy decisions separate from detection. CVSS severity, EPSS probability, exploitation evidence, deployment exposure and reachability are different facts; do not combine them as interchangeable scores.

Runtime scanners are optional, explicitly authorized execution lanes. Never turn ingested exploit content into automatically executable tests. Run external analysis tools in bounded sandboxes with restricted network/filesystem access and signed or reviewed rule packs.

## 7. Implementation sequence and acceptance criteria

1. **Preserve fidelity:** store raw artifacts; add NVD applicability trees, typed CVE affected status and source-specific lifecycle. Test AND/OR/NOT, non-vulnerable environment leaves and escaped CPE fields.
2. **Implement SCA first:** parse CycloneDX inventory, compile OSV/GHSA/NuGet constraints and emit evidence with direct/transitive dependency paths. Test disjoint ranges, prereleases, fixed boundaries, last_affected, limit, introduced zero and unsupported ecosystems.
3. **Add code-analysis adapters:** ingest native Semgrep/Roslyn findings and preserve original rules. Map reviewed detector IDs to CWE/CAPEC; do not generate production detectors automatically from prose.
4. **Unify results:** define Finding, deterministic fingerprints, source revision and SARIF export. Preserve native diagnostics when conversion cannot represent every tool-specific detail.
5. **Add contextual policy:** KEV/EPSS prioritization and trusted product-scoped VEX. Test expired or conflicting VEX, withdrawn advisories, uncertain reachability and missing inventory.
6. **Extend only when needed:** CodeQL, OVAL, Sigma, binary or runtime adapters. Capability mismatches must be visible.

Any LLM-generated rule is a draft requiring schema validation, review and positive/negative fixtures. It must not be auto-published or interpreted as proof of a code vulnerability.

## 8. Assessment boundaries and references

This assessment inspected the ten driver mappings, shared models, normalizer, persistence, host registrations, existing Roslyn plugin and opt-in scanner provisioning. It did not run live feed ingestion, scanners or experimental rule-conversion benchmarks. No application code or dependencies were changed for this assessment.

Primary documentation consulted:

- OSV schema: https://ossf.github.io/osv-schema/
- SARIF 2.1.0: https://docs.oasis-open.org/sarif/sarif/v2.1.0/os/sarif-v2.1.0-os.html
- CSAF 2.0: https://docs.oasis-open.org/csaf/csaf/v2.0/csaf-v2.0.html
- OpenVEX specification: https://github.com/openvex/spec/blob/main/OPENVEX-SPEC.md
- CycloneDX VEX: https://cyclonedx.org/capabilities/vex/
- Semgrep rule syntax: https://semgrep.dev/docs/writing-rules/rule-syntax
- Semgrep taint mode: https://semgrep.dev/docs/writing-rules/data-flow/taint-mode/overview
- CodeQL queries: https://codeql.github.com/docs/writing-codeql-queries/about-codeql-queries/
- OVAL definitions: https://oval-community-guidelines.readthedocs.io/en/latest/oval-schema-documentation/oval-definitions-schema.html
- Sigma rules: https://sigmahq.io/docs/basics/rules.html
- Rego policy language: https://www.openpolicyagent.org/docs/policy-language

Specification features were compared with the actual fields retained by the repository. This is an architectural feasibility recommendation, not a claim that any generic engine already supports every listed format.
