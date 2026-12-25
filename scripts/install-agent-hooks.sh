#!/usr/bin/env bash
set -euo pipefail
cd "$(git rev-parse --show-toplevel)"
existing="$(git config --get core.hooksPath || true)"
if [[ -n "$existing" && "$existing" != .githooks ]]; then
  echo "Existing hooksPath '$existing' preserved. Integrate .githooks hooks manually." >&2
  exit 1
fi
if [[ -z "$existing" ]]; then
  for hook in pre-commit pre-push post-checkout post-merge; do
    if [[ -f "$(git rev-parse --git-path hooks)/$hook" ]]; then
      echo "Existing $hook hook preserved. Integrate manually before installing." >&2
      exit 1
    fi
  done
fi
chmod +x .githooks/pre-commit .githooks/pre-push .githooks/post-checkout .githooks/post-merge .githooks/agent-assets-check
git config --local core.hooksPath .githooks
bash .githooks/agent-assets-check --check
echo 'Repository-local coding-agent hooks enabled.'
