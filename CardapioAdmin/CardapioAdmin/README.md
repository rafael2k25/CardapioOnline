# Cardapio Admin

## Database configuration

The application uses two SQL Server connections during the transition from the legacy catalog:

- `ConnectionStrings:LegacyCardapio` keeps the existing catalog controllers on their current database.
- `ConnectionStrings:CardapioOnline` is the new database for `ApplicationDbContext`.

Do not store connection strings in `appsettings.json`. Configure both values through .NET User Secrets for local development or environment variables in deployment:

```powershell
dotnet user-secrets set "ConnectionStrings:LegacyCardapio" "<legacy connection string>" --project CardapioAdmin.csproj
dotnet user-secrets set "ConnectionStrings:CardapioOnline" "<new database connection string>" --project CardapioAdmin.csproj
```

For deployments, use `ConnectionStrings__LegacyCardapio` and `ConnectionStrings__CardapioOnline`. Use encrypted SQL connections and validate the server certificate.

For local development, the new database is configured in User Secrets to use the developer's `(localdb)\MSSQLLocalDB` instance and the database `CardapioOnline`. The initial store and Identity schema migrations have been applied. The legacy connection remains intentionally unset; do not point it at the new database as a substitute for the legacy catalog.

## Identifying the legacy database

The repository's `CardapioBebidas_MonsterASP.sql` script selects `BancoCardapioDatabase` and says it is intended for a remote MonsterASP.NET server. This identifies a database-name candidate and hosting context only; it does not identify the SQL Server host, provide credentials, or prove that this is the current production database. Confirm the full connection details in the hosting provider's control panel or with the database owner before configuring `ConnectionStrings:LegacyCardapio` in User Secrets. Do not infer the host or reuse previously exposed credentials, and never point this setting at `CardapioOnline`.

## EF Core migrations

`ApplicationDbContext` owns the new schema. The initial migration creates the `Lojas` table only; the legacy catalog database is not migrated or modified. `AddIdentityAndStoreUsers` adds ASP.NET Core Identity tables and the required `LojaId` relationship for users.

From this project directory, create and apply migrations with:

```powershell
dotnet tool restore
dotnet ef migrations add NomeDaMigration --context ApplicationDbContext --output-dir Data\Migrations
dotnet ef database update --context ApplicationDbContext
```

`InitialLoja` and `AddIdentityAndStoreUsers` have been applied to the new local database. Do not generate them again. For future migrations, replace `NomeDaMigration` with a descriptive migration name and confirm that `ConnectionStrings:CardapioOnline` targets the intended database before running `dotnet ef database update`.

## Initial administrator

There is no public registration route. To provision the first store and system administrator, configure the non-password values using User Secrets after confirming the intended local store and administrator:

```powershell
dotnet user-secrets set "Bootstrap:Loja:Nome" "<store name>" --project CardapioAdmin.csproj
dotnet user-secrets set "Bootstrap:Loja:Slug" "<lowercase-slug>" --project CardapioAdmin.csproj
dotnet user-secrets set "Bootstrap:Admin:Nome" "<administrator name>" --project CardapioAdmin.csproj
dotnet user-secrets set "Bootstrap:Admin:Email" "<administrator email>" --project CardapioAdmin.csproj
```

From this project directory, run the following in an interactive PowerShell terminal. It prompts for the password without echoing it and exposes it only to the bootstrap process, rather than saving it in source control or PowerShell command history:

```powershell
$securePassword = Read-Host "Strong administrator password" -AsSecureString
$passwordPointer = [IntPtr]::Zero
$previousEnvironment = $env:ASPNETCORE_ENVIRONMENT
$previousPassword = $env:Bootstrap__Admin__Senha
try {
    $passwordPointer = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($securePassword)
    $env:ASPNETCORE_ENVIRONMENT = "Development"
    $env:Bootstrap__Admin__Senha = [Runtime.InteropServices.Marshal]::PtrToStringBSTR($passwordPointer)
    dotnet run --no-launch-profile -- --bootstrap-admin=true
    if ($LASTEXITCODE -ne 0) {
        throw "Administrator bootstrap failed."
    }
}
finally {
    if ($passwordPointer -ne [IntPtr]::Zero) {
        [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($passwordPointer)
    }
    $securePassword.Dispose()
    if ($null -eq $previousPassword) {
        Remove-Item Env:Bootstrap__Admin__Senha -ErrorAction SilentlyContinue
    }
    else {
        $env:Bootstrap__Admin__Senha = $previousPassword
    }
    if ($null -eq $previousEnvironment) {
        Remove-Item Env:ASPNETCORE_ENVIRONMENT -ErrorAction SilentlyContinue
    }
    else {
        $env:ASPNETCORE_ENVIRONMENT = $previousEnvironment
    }
}
```

The password must satisfy the configured Identity policy: at least 12 characters with uppercase, lowercase, a digit, and a non-alphanumeric character. The explicit bootstrap command requires the new database migrations to be applied first. It creates the initial store only when the store table is empty, refuses to run if any user already exists, and assigns the system-administrator role. The normal Admin application also requires `ConnectionStrings:LegacyCardapio`; this bootstrap mode intentionally does not connect to the legacy catalog.

## Authentication and store access

The Admin requires authentication and one of the defined administrative roles. Legacy dashboard and CRUD controllers are restricted to `AdministradorSistema` until their data is migrated and tenant-scoped. `AdministradorLoja` access to a store is checked server-side using the signed `loja_id` claim and the resource-based `StoreAccess` policy. Do not rely on hiding UI elements for tenant isolation.

Production authentication and antiforgery cookies use the `__Host-` prefix and are always marked Secure; serve the production application over HTTPS. Development uses separate cookie names and follows the request scheme so the HTTP launch profile remains usable locally.
