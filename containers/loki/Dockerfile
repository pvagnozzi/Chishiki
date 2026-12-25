FROM grafana/loki:3.5.0 AS upstream
FROM upstream AS runtime
COPY config.yaml /etc/loki/local-config.yaml
