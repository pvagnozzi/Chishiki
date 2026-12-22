# Keycloak and HTTPS

The Aspire AppHost builds `containers/keycloak/Dockerfile`, which optimizes Keycloak for
PostgreSQL and imports the `chishiki` realm and its roles on first startup. Keycloak does
not overwrite an existing realm on subsequent imports. Configure clients separately for
their actual redirect URIs and authentication flows.

## Local PostgreSQL

By default, Aspire starts a PostgreSQL 17 container for Keycloak and waits for it to be
ready. Set the `keycloak-database-username` and secret `keycloak-database-password`
parameters before starting the AppHost. The `keycloak` database is initialized in the
`postgres-keycloak-data` volume on first startup; changing credentials later does not
update an existing volume. Back up this volume before changing or removing it.

To keep using an existing database, set `CHISHIKI_KEYCLOAK_EXTERNAL_DATABASE=true` and
supply the JDBC URL through `keycloak-database-url` along with the database credentials.
Switching to the local database does not migrate data from an external database. The
vulnerability ingestion database and Redis remain separately configured external services.
Kubernetes continues to use the external database configuration.

## Kubernetes prerequisites

- An existing Kubernetes cluster with Traefik installed, an accessible image registry,
  Helm 4, kubectl, Docker and an Aspire CLI matching the AppHost packages.
- A public DNS name pointing to Traefik. Let's Encrypt HTTP-01 requires inbound port 80;
  HTTPS requires port 443. Cluster egress to the ACME server on 443 is also required.
- A PostgreSQL database and all existing Aspire application parameters.
- A default Kubernetes StorageClass (or `CHISHIKI_KUBERNETES_STORAGE_CLASS`) for
  persistent volumes. The default claim size is `10Gi` per volume; set
  `CHISHIKI_KUBERNETES_STORAGE_SIZE` before publishing to change it. Choose suitable
  capacity, reclaim policies and backups for the data and workloads. Uninstalling the
  application chart can delete its claims; depending on the StorageClass reclaim policy,
  this can also delete the underlying data.
- An ingress controller that overwrites forwarded headers. Set the Aspire
  `keycloak-trusted-proxies` parameter to the actual Traefik pod or proxy addresses/CIDRs,
  not `0.0.0.0/0`. Restrict access to `keycloak-service` to trusted cluster workloads
  using the cluster's network policy. Keycloak uses HTTP only behind Traefik.

## Deployment

1. Supply Aspire parameters using your secret manager or .NET user secrets. Set
   `keycloak-public-url` to `https://<hostname>` and `keycloak-trusted-proxies` to the
   trusted proxy addresses. Database and bootstrap admin passwords are secret parameters.
2. Set `CHISHIKI_DEPLOYMENT_TARGET=kubernetes` and `CHISHIKI_CONTAINER_REGISTRY` to the
   registry address accessible both to Aspire and the cluster. Run `aspire deploy` for
   `src/infrastructure/aspire/Chishiki.Infrastructure.Aspire.AppHost`. Aspire builds and
   pushes the derived images and deploys the application to the active Kubernetes context.
3. Run `containers/keycloak/kubernetes/Deploy-KeycloakIngress.ps1` with `-Hostname`,
   `-AcmeEmail`, and `-Namespace` matching the deployed Keycloak service. The script installs
   cert-manager if its Helm release is absent, then deploys a namespaced ACME Issuer and
   Traefik Ingress. It does not upgrade an existing cert-manager installation.
4. Check `kubectl describe certificate chishiki-keycloak-tls -n <namespace>` and
   `kubectl get challenges -n <namespace>`. The default staging certificate is untrusted;
   once issuance works, rerun the script with `-Production` to request a trusted certificate.
   cert-manager stores the private key in a Kubernetes Secret and automatically renews it.

The Helm chart assumes the Aspire-generated `keycloak-service` on port `8180`. Inspect the
generated chart when changing the AppHost endpoint. Issuer and TLS Secrets remain in the
application namespace; configure cluster Secret encryption, backups, access control, and
certificate expiry monitoring before production use.

## References

- [Keycloak container configuration](https://www.keycloak.org/server/containers)
- [Keycloak reverse proxy configuration](https://www.keycloak.org/server/reverseproxy)
- [cert-manager Helm installation](https://cert-manager.io/docs/installation/helm/)
- [Let's Encrypt challenge types](https://letsencrypt.org/docs/challenge-types/)
