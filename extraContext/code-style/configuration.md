## Configuración

- Variables de entorno para secretos — **nunca en archivos versionados ni en código**
- `appsettings.json` y sus variantes de ambiente: solo valores no sensibles; los valores sensibles quedan vacíos con una clave `_Nota` documentando el origen
- JWT settings en la clase `JwtSettings`

### Cadena de conexión a base de datos

- La cadena completa con autenticación SqlPassword viaja por la variable de entorno **`DB_CONNECTION_STRING`**, provista por Infisical (con conceptos por ambiente) y lanzada con el envoltorio `infisical run`
- Consumidores actuales: `API/Program.cs` (variable primero, luego `ConnectionStrings:DefaultConnection`, override `windowsConnection` en Windows, variable otra vez en producción/staging, fallo de arranque si queda vacía) y `GymFrontend/Program.cs` (variable primero, luego `GetConnectionString("DefaultConnection")`, fallo de arranque si queda vacía)
- El nombre `DB_CONNECTION_STRING` es el canónico: también lo esperan las plantillas de despliegue (placeholders de docker-compose)
- `API/Properties/launchSettings.json` está excluido del repositorio (archivo local de ejecución con IDE); no se versiona ni se comparte

### Correo electrónico (Strategy por variables de entorno)

- El correo no se declara en appsettings: se lee al arrancar desde variables de entorno.
- Variables: `EMAIL_PROVIDER` (MailKit | SendGrid), `EMAIL_FROM_NAME`, `EMAIL_FROM_EMAIL`, `MAILKIT_SERVER`, `MAILKIT_PORT`, `MAILKIT_USERNAME`, `MAILKIT_PASSWORD`, `SENDGRID_API_KEY`.
- Secretos: `MAILKIT_PASSWORD` y `SENDGRID_API_KEY`. Solo se exige el del proveedor activo.
- Si falta una variable requerida, la API no arranca y nombra la variable faltante.
- Patrón Strategy: `MailKitEmailStrategy` y `SendGridEmailStrategy` implementan `IEmailStrategy`; `EmailSender` elige según `EMAIL_PROVIDER`.
- En tests, los valores sensibles viven en el **Secret Manager de .NET** del proyecto `GymWebApp.Tests`; nunca en `appsettings.Testing.json`.

Referencias: `specs/93-spect-secretos-appsettings-inyeccion-infisical.md`, `specs/94-spect-secretos-testing-user-secrets.md`, `specs/108-spect-email-strategy-provider-config-por-variables-entorno.md`, `specs/109-spect-email-strategy-tests.md`.
