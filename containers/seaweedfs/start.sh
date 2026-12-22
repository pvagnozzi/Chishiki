#!/bin/sh
set -eu

if [ -z "${AWS_ACCESS_KEY_ID:-}" ] || [ -z "${AWS_SECRET_ACCESS_KEY:-}" ]; then
    echo "S3 access and secret keys are required." >&2
    exit 1
fi

exec /entrypoint.sh "$@"
