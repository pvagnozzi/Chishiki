[CmdletBinding(SupportsShouldProcess)]
param(
    [Parameter(Mandatory)]
    [ValidatePattern('^(?=.{1,253}$)(?:[a-zA-Z0-9](?:[a-zA-Z0-9-]{0,61}[a-zA-Z0-9])?\.)+[a-zA-Z]{2,63}$')]
    [string]$Hostname,

    [Parameter(Mandatory)]
    [ValidateNotNullOrEmpty()]
    [string]$AcmeEmail,

    [Parameter(Mandatory)]
    [ValidatePattern('^[a-z0-9]([-a-z0-9]*[a-z0-9])?$')]
    [string]$Namespace,

    [Parameter()]
    [ValidatePattern('^[a-z0-9]([-a-z0-9]*[a-z0-9])?$')]
    [string]$IngressClassName = 'traefik',

    [Parameter()]
    [switch]$Production
)

$ErrorActionPreference = 'Stop'
$null = [System.Net.Mail.MailAddress]::new($AcmeEmail)

foreach ($tool in @('kubectl', 'helm')) {
    if (-not (Get-Command $tool -ErrorAction SilentlyContinue)) {
        throw "Required command '$tool' is not available."
    }
}

& kubectl get service keycloak-service --namespace $Namespace --output name
if ($LASTEXITCODE -ne 0) {
    throw 'Deploy the Aspire application first; keycloak-service was not found.'
}

$namespaceExists = & kubectl get namespace cert-manager --ignore-not-found --output name
if ($LASTEXITCODE -ne 0) {
    throw 'Cannot inspect the cert-manager namespace.'
}

$certManagerInstalled = $false
if ($namespaceExists) {
    $releases = & helm list --namespace cert-manager --output json
    if ($LASTEXITCODE -ne 0) {
        throw 'Cannot inspect the cert-manager Helm release.'
    }
    $certManagerInstalled = @($releases | ConvertFrom-Json) | Where-Object { $_.name -eq 'cert-manager' }
}

if (-not $certManagerInstalled -and $PSCmdlet.ShouldProcess('cert-manager namespace', 'Install cert-manager')) {
    & helm install cert-manager 'oci://quay.io/jetstack/charts/cert-manager' `
        --version v1.21.3 --namespace cert-manager --create-namespace --set crds.enabled=true --wait
    if ($LASTEXITCODE -ne 0) {
        throw 'cert-manager installation failed.'
    }
}

$acmeServer = if ($Production) {
    'https://acme-v02.api.letsencrypt.org/directory'
} else {
    'https://acme-staging-v02.api.letsencrypt.org/directory'
}

if ($PSCmdlet.ShouldProcess("$Namespace/chishiki-keycloak", 'Install or update Keycloak ingress')) {
    & helm upgrade --install chishiki-keycloak $PSScriptRoot --namespace $Namespace `
        --set-string "hostname=$Hostname" `
        --set-string "acmeEmail=$AcmeEmail" `
        --set-string "ingressClassName=$IngressClassName" `
        --set-string "acmeServer=$acmeServer" --wait
    if ($LASTEXITCODE -ne 0) {
        throw 'Keycloak ingress deployment failed.'
    }
}
