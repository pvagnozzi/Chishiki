---
description: 'Repository rules for container images and Aspire infrastructure resources'
applyTo: 'containers/**,src/infrastructure/aspire/**'
---

## Runtime boundaries

Follow the repository entry point first. Use only tools actually available in this runtime; tool names, model names, handoffs and permission declarations in examples are not runtime configuration. Do not delegate unless the user authorizes it. Never bypass approval or sandbox controls. Chishiki-specific rules take precedence over generic catalog guidance; .editorconfig controls formatting. Apply guides only to matching tasks and domains, not merely matching globs. Memory, specification, tracking, blog and legacy-framework workflows are opt-in, not requirements for routine edits. Do not create persistent lessons, memories or scratch logs without a task requirement. Provide concise decisions and verification results, not private chain-of-thought; user-requested output formats take precedence over profile defaults.

# Chishiki container images

- Place each container's Dockerfile and all files used to build or configure it in
  `containers/<container-name>/`. Keep build contexts limited to that directory.
- Define every container image in a multi-stage Dockerfile. Separate build-time tools and
  artifacts from the runtime stage; retain vendor runtime images when replacing them would
  break their supported entrypoint or dependencies.
- Optimize build contexts and runtime images without removing required runtime files. Pin
  base images to reviewed versions or digests and update them through normal maintenance.
- Register container resources in Aspire with `AddDockerfile` referencing their repository
  context. Never reference an upstream image directly from the AppHost.
- Keep secrets, private keys, and issued certificates outside build contexts and images.
  Supply credentials through secret parameters or the deployment platform's secret store.
- For Kubernetes, use cert-manager and an ingress controller for ACME issuance and renewal;
  keep Keycloak behind the ingress and restrict trusted proxy headers and network access.
