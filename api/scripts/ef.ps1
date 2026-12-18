param(
    [Parameter(Mandatory = $true, Position = 0)]
    [ValidateSet("add", "remove", "list", "update", "script")]
    [string]$Command,

    [Parameter(Position = 1)]
    [string]$Argument
)

$ErrorActionPreference = "Stop"
$projectArgs = @("-p", "src/Aquila.Infrastructure", "-s", "src/Aquila.Api")
if (-not $env:ASPNETCORE_ENVIRONMENT) { $env:ASPNETCORE_ENVIRONMENT = "Development" }

Push-Location (Join-Path $PSScriptRoot "..")
try {
    dotnet tool restore | Out-Null

    switch ($Command) {
        "add" {
            if (-not $Argument) { throw "Informe o nome da migration: ./scripts/ef.ps1 add NomeDaMigration" }
            dotnet ef migrations add $Argument @projectArgs -o Persistence/Migrations
        }
        "remove" { dotnet ef migrations remove @projectArgs }
        "list" { dotnet ef migrations list @projectArgs }
        "update" {
            if ($Argument) { dotnet ef database update $Argument @projectArgs }
            else { dotnet ef database update @projectArgs }
        }
        "script" {
            $output = if ($Argument) { $Argument } else { "schema.sql" }
            dotnet ef migrations script @projectArgs --idempotent -o $output
        }
    }
}
finally {
    Pop-Location
}

exit $LASTEXITCODE
