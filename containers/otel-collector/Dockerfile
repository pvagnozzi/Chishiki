FROM otel/opentelemetry-collector-contrib:0.123.0 AS upstream
FROM upstream AS runtime
COPY config.yaml /etc/otelcol-contrib/config.yaml
