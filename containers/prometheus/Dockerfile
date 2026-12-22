FROM prom/prometheus:v3.4.1 AS upstream
FROM upstream AS runtime
LABEL org.opencontainers.image.title="chishiki-prometheus"
COPY prometheus.yml /etc/prometheus/prometheus.yml
