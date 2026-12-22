FROM grafana/grafana:12.0.1 AS upstream
FROM upstream AS runtime
LABEL org.opencontainers.image.title="chishiki-grafana"
COPY datasources.yml /etc/grafana/provisioning/datasources/chishiki.yml
COPY dashboards.yml /etc/grafana/provisioning/dashboards/chishiki.yml
COPY ingestion.json /etc/grafana/dashboards/ingestion.json
