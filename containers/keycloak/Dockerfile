FROM quay.io/keycloak/keycloak:26.8.2 AS build
ENV KC_DB=postgres
ENV KC_HEALTH_ENABLED=true
ENV KC_METRICS_ENABLED=true
RUN /opt/keycloak/bin/kc.sh build

FROM quay.io/keycloak/keycloak:26.8.2 AS runtime
LABEL org.opencontainers.image.title="chishiki-keycloak"
COPY --from=build /opt/keycloak/ /opt/keycloak/
COPY --chown=keycloak:keycloak realm.json /opt/keycloak/data/import/chishiki-realm.json
ENTRYPOINT ["/opt/keycloak/bin/kc.sh"]
CMD ["start", "--optimized", "--import-realm"]
