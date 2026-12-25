# SeaweedFS S3 storage

The Aspire resource `seaweedfs` exposes its S3 endpoint on host port `9000` and stores
data in the `seaweedfs-data` volume. It uses the existing `minio-root-user` and
`minio-root-password` Aspire parameters as S3 credentials; both must be supplied.
The image refuses to start without them because SeaweedFS otherwise permits anonymous S3
access. The SeaweedFS administration interface is not published by the AppHost.
SeaweedFS uses these environment credentials only as a fallback when no higher-priority
S3 configuration exists in its filer or in a configuration file. Existing filer
credentials can therefore take precedence over the Aspire parameters.

This single-node configuration is not highly available. Existing `minio-data` volumes
are **not compatible** with SeaweedFS and are not modified or migrated. Copy objects and
verify application-specific S3 features before switching an existing installation.
