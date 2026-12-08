# Artemis Banking Pro

Sistema bancario desarrollado como proyecto final en el ITLA.

## Integrantes

- Edwin Esteban Hernandez Hernandez - 2025-2045
- Lisbeth Mariel Vasquez Tavarez - 2025-2078

## Tecnologias

- .NET 9
- ASP.NET Core MVC
- ASP.NET Core Web API
- Entity Framework Core
- SQLite
- Onion Architecture
- ASP.NET Identity
- JWT
- AutoMapper
- MediatR y CQRS
- FluentValidation
- Swagger
- Serilog
- Bootstrap
- xUnit
- SMTP con Gmail

## Funcionalidades

- Gestion de usuarios y roles.
- Administracion de cuentas de ahorro.
- Prestamos y amortizacion.
- Tarjetas de credito.
- Depositos y retiros.
- Transferencias y beneficiarios.
- Pagos y avances de efectivo.
- Procesamiento de pagos Hermes Pay.
- Activacion y recuperacion de cuentas por correo.

## Configuracion inicial

Requiere Visual Studio Community y .NET 9 SDK.

```powershell
dotnet restore

dotnet user-secrets set "Seed:Password" "ArtemisDemo2026!" --project WebApp

$bytes = New-Object byte[] 48
$rng = [System.Security.Cryptography.RandomNumberGenerator]::Create()
$rng.GetBytes($bytes)
$rng.Dispose()

dotnet user-secrets set "Jwt:Key" ([Convert]::ToBase64String($bytes)) --project WebAPI
```

Configurar Smtp:Host, Smtp:Port, Smtp:User, Smtp:From y Smtp:Password mediante User Secrets en ambos proyectos.

## Ejecucion

```powershell
dotnet build
dotnet run --project WebApp
```

En otra terminal:

```powershell
dotnet run --project WebAPI
```

## Acceso local

- WebApp: http://localhost:5227
- Swagger: http://localhost:5111/swagger

## Usuarios de demostracion

- admin
- cajero
- cliente

Con la contrasena configurada en Seed:Password.

## Pruebas

```powershell
dotnet test
```

Resultado verificado durante el desarrollo: 71 pruebas exitosas.

Las credenciales privadas y la base de datos local no se incluyen en el repositorio.



