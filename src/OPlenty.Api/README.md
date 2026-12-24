# OPlenty.Api — Configuración rápida

## Proveedor de base de datos

Por defecto usa SQL Server en `localhost` (`ConnectionStrings:DefaultConnection`), ya que este equipo tiene SQL Server 2025 Developer Edition instalado y en ejecución (no `sqllocaldb`).

Para alternar de proveedor sin tocar código:

- **SQL Server LocalDB** (si está instalado en otra máquina): copia el valor de `ConnectionStrings:LocalDb` sobre `ConnectionStrings:DefaultConnection` o usa variable de entorno:
  ```powershell
  $env:ConnectionStrings__DefaultConnection = "Server=(localdb)\mssqllocaldb;Database=OPlentyDb;Trusted_Connection=True;TrustServerCertificate=True;"
  dotnet run --project src/OPlenty.Api
  ```
- **SQLite** (modo ligero sin SQL Server):
  ```powershell
  $env:Database__Provider = "Sqlite"
  dotnet run --project src/OPlenty.Api
  ```
  (También puedes cambiar `"Provider": "Sqlite"` en `appsettings.json`.)

## API Keys (User Secrets / Variables de entorno)

No guardes claves en `appsettings.json`. Configúralas con User Secrets:

```powershell
dotnet user-secrets set "GROQ_API_KEY" "<tu-clave-groq>" --project src/OPlenty.Api
dotnet user-secrets set "OPENWEATHER_API_KEY" "<tu-clave-openweather>" --project src/OPlenty.Api
```

Sin claves configuradas, `GroqAiService` y `WeatherService` usan automáticamente sus motores de fallback locales para mantener la demo funcional.

## Documentación interactiva (Development)

- OpenAPI JSON: `http://localhost:5147/openapi/v1.json`
- Swagger UI: `http://localhost:5147/swagger`
- Scalar UI: `http://localhost:5147/scalar/v1`
- Health check: `http://localhost:5147/health`
