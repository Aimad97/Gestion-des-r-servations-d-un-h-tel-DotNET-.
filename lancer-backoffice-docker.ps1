# Lance le back office dans Docker (http://localhost:5237), relie a la base MySQL du PC.
# A relancer apres chaque modification du code. Docker Desktop doit etre ouvert.
# Le mot de passe MySQL est lu dans les user-secrets : il n'est ecrit dans aucun fichier du projet.
$racine = $PSScriptRoot
$projet = Join-Path $racine 'src\HotelReservation.BackOffice'
$sortie = Join-Path $racine 'publication\backoffice'
$secrets = Join-Path $env:APPDATA 'Microsoft\UserSecrets\8bebfb20-4d1b-4d87-b3fb-85d70e45e370\secrets.json'

$connexion = (Get-Content $secrets -Raw | ConvertFrom-Json).'ConnectionStrings:HotelReservationDb'
if (-not $connexion) { Write-Host 'Chaine de connexion introuvable dans les user-secrets.'; exit 1 }

dotnet publish $projet -c Release -o $sortie --nologo -v quiet
if ($LASTEXITCODE -ne 0) { Write-Host 'La compilation a echoue.'; exit 1 }

# Depuis un conteneur, le PC s'appelle host.docker.internal.
$env:ConnectionStrings__HotelReservationDb = $connexion -replace 'Server=[^;]+', 'Server=host.docker.internal'

if (docker ps -aq --filter 'name=^hotel-backoffice$') { docker rm -f hotel-backoffice | Out-Null }
docker run -d --name hotel-backoffice `
    -p 127.0.0.1:5237:8080 `
    -e ConnectionStrings__HotelReservationDb `
    -e ASPNETCORE_ENVIRONMENT=Development `
    -e TZ=Africa/Casablanca `
    -v "${sortie}:/app:ro" `
    -v hotel-backoffice-cles:/root/.aspnet/DataProtection-Keys `
    --user root -w /app `
    mcr.microsoft.com/dotnet/aspnet:10.0 dotnet HotelReservation.BackOffice.dll
$code = $LASTEXITCODE
Remove-Item Env:ConnectionStrings__HotelReservationDb
if ($code -eq 0) { Write-Host 'Back office lance : http://localhost:5237' }
exit $code
