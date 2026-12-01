# Spec: Envío de correos con patrón Strategy y configuración por variables de entorno - Implementación

## 1. Resumen

El sistema de correo tiene hoy dos manejadores independientes y sin contrato común: uno por SMTP con MailKit, usado por dos controladores que lo fabrican a mano con credenciales escritas en el código, y otro por la API de SendGrid, usado por el job de recordatorios de Quartz con su clave de API también escrita en el código. El job además inyecta el manejador de SendGrid sin que esté registrado en el contenedor de dependencias.

Esta spec unifica el envío bajo el patrón Strategy: un contrato común de envío, una estrategia por proveedor (MailKit y SendGrid) y un contexto que elige la estrategia activa. Toda la configuración del correo deja de vivir en los archivos de configuración y pasa a leerse desde variables de entorno al arrancar, de modo que el contenedor se configura por completo desde su entorno. Los controladores y el job dejan de construir manejadores con credenciales y pasan a consumir el contrato por inyección de dependencias.

Al terminar, no queda ninguna credencial de correo en el repositorio ni en los appsettings, el proveedor activo se elige por entorno, el arranque falla con diagnóstico claro si falta una variable requerida, y los tres caminos de envío vigentes (cita agendada, clase cancelada y recordatorio diario) operan igual que antes, con soporte de cuerpo HTML.

## 2. Contexto

- **Capa:** BL (contrato, estrategias, contexto y lectura de configuración), API (cableado de dependencias y consumidores: controladores y job)

### 2.1 Recursos utilizados

| Recurso | Nombre | Descripción | Spec |
|---------|--------|-------------|------|
| Externalización de secretos | Inyección por variables de entorno | El correo se configura por entorno; no hay valores sensibles en archivos versionados | `93-spect-secretos-appsettings-inyeccion-infisical.md` |
| Secretos en tests | Secret Manager de .NET | Los valores sensibles de pruebas viven fuera de los archivos de test | `94-spect-secretos-testing-user-secrets.md` |
| Externalización previa de correo | Spec de secretos en código C# | Esta spec deja sin efecto la parte de correo de esa spec: el origen deja de ser secciones de configuración y pasa a ser variables de entorno planas | `95-spect-secretos-codigo-csharp-configuracion.md` |
| Sección SMTP existente | `appsettings.*.json` de la API | Se elimina: el correo no se declara más en archivos de configuración | — |
| Patrón Strategy | Framework | Contrato común con implementaciones intercambiables y un contexto que selecciona la activa | — |

### 2.2 Dependencias

| Dependencia | Tipo | Descripción |
|-------------|------|-------------|
| MailKit y MimeKit | Librería | Envío SMTP y armado de mensajes con soporte de cuerpo HTML |
| SendGrid | Librería | Envío por API con soporte de cuerpo HTML |
| Contenedor de dependencias | Framework | Registro de estrategias, contexto y configuración |
| Logging | Framework | Registro del proveedor activo y de cada envío |

## 3. Componentes a crear y modificar

### 3.1 Archivos

| Archivo | Cambio |
|---------|--------|
| `DTO/Dtos/EmailMessage.cs` | Nuevo: mensaje de correo agnóstico del proveedor (destinatario, asunto, cuerpo, indicador de HTML) |
| `DTO/Dtos/EmailSendResult.cs` | Nuevo: resultado del envío (éxito, proveedor, mensaje) |
| `BL/Email/IEmailStrategy.cs` | Nuevo: contrato de estrategia con proveedor y envío asíncrono |
| `BL/Email/IEmailSender.cs` | Nuevo: contrato que consumen los controladores y el job |
| `BL/Email/EmailSettings.cs` | Nuevo: valores tipados del correo y lectura/validación desde variables de entorno |
| `BL/Email/EmailSender.cs` | Nuevo: contexto que elige la estrategia según el proveedor configurado |
| `BL/Email/MailKitEmailStrategy.cs` | Nuevo: estrategia SMTP con soporte HTML |
| `BL/Email/SendGridEmailStrategy.cs` | Nuevo: estrategia por API con soporte HTML |
| `BL/EmailManager.cs` | Se elimina: su lógica se traslada a la estrategia de SendGrid |
| `BL/Utils/EmailManagerMailKit.cs` | Se elimina: su lógica se traslada a la estrategia de MailKit |
| `API/Program.cs` | Reemplaza el registro manual del manejador por configuración tipada, estrategias y contexto |
| `API/Controllers/CitasController.cs` | Deja de construir el manejador con credenciales; consume el contrato por inyección |
| `API/Controllers/ClasesController.cs` | Ídem |
| `API/BackGroundWork/Jobs/RemaindersAppoinments.cs` | Consume el contrato por inyección (corrige el registro faltante) y envía HTML |
| `API/appsettings.json` y variantes de ambiente | Se elimina la sección SMTP; el correo ya no se declara en configuración |
| `.env.example` | Declara las variables de correo |
| `docker-compose.yml`, `docker-compose.prod.yml`, `docker-compose-staging.yml`, `docker-compose-local.yml`, `docker-compose.template.yml`, `docker-compose.app.installer.dev.yml`, `docker-compose.app.installer.prod.yml` | Mapean las variables de correo al servicio de la API |
| `install-fitnessgym.sh`, `install-fitnessgym.ps1` | Recolectan y escriben las variables de correo en modo archivo de entorno; documentan su presencia en modo gestor de secretos |
| `extraContext/code-style/configuration.md` | Documenta las variables de correo |

### 3.2 Contrato

| Pieza | Responsabilidad |
|-------|-----------------|
| Contrato de estrategia | Expone el nombre del proveedor que implementa y una operación asíncrona de envío que recibe el mensaje y un token de cancelación, y devuelve el resultado del envío |
| Estrategia MailKit | Arma el mensaje con remitente configurado, destinatario, asunto y cuerpo; el cuerpo se marca como HTML o texto plano según el mensaje; conecta por SMTP con inicio de TLS, autentica y envía |
| Estrategia SendGrid | Construye el cliente con la clave configurada, arma remitente y destinatario, y envía texto plano o HTML según el mensaje; traduce el código de respuesta a resultado |
| Contexto de envío | Recibe todas las estrategias registradas y la configuración; valida que exista la estrategia del proveedor activo y delega el envío en ella |
| Configuración de correo | Lee las variables de entorno, aplica valores por defecto a las no sensibles, valida las obligatorias según el proveedor y expone los valores tipados |

### 3.3 Variables de entorno

| Variable | Secreto | Obligatoria | Valor por defecto |
|----------|---------|-------------|-------------------|
| `EMAIL_PROVIDER` | No | No | `MailKit` |
| `EMAIL_FROM_NAME` | No | No | `Fitness Gym` |
| `EMAIL_FROM_EMAIL` | No | Sí | — |
| `MAILKIT_SERVER` | No | No | `smtp.gmail.com` |
| `MAILKIT_PORT` | No | No | `587` |
| `MAILKIT_USERNAME` | No | Sí, si el proveedor es MailKit | — |
| `MAILKIT_PASSWORD` | Sí | Sí, si el proveedor es MailKit | — |
| `SENDGRID_API_KEY` | Sí | Sí, si el proveedor es SendGrid | — |

Los valores permitidos para `EMAIL_PROVIDER` son `MailKit` y `SendGrid`, sin distinguir mayúsculas ni minúsculas.

### 3.4 Validación al arranque

| Paso | Validación | Resultado si falla |
|------|-----------|--------------------|
| 1 | El proveedor pertenece al conjunto permitido | Se detiene el arranque nombrando `EMAIL_PROVIDER` y los valores válidos |
| 2 | El remitente es no vacío | Se detiene el arranque nombrando `EMAIL_FROM_EMAIL` |
| 3 | El puerto, si se informa, es numérico y está en rango válido | Se detiene el arranque nombrando `MAILKIT_PORT` |
| 4 | Si el proveedor es MailKit, usuario y contraseña están presentes | Se detiene el arranque nombrando las variables faltantes |
| 5 | Si el proveedor es SendGrid, la clave de API está presente | Se detiene el arranque nombrando `SENDGRID_API_KEY` |
| 6 | Existe una estrategia registrada para el proveedor activo | Se detiene el arranque nombrando el proveedor sin estrategia |

El mensaje de fallo debe enumerar todas las variables faltantes en una sola salida, no solo la primera.

### 3.5 Flujo de selección

1. Al arrancar, se leen las variables de entorno y se construye la configuración tipada.
2. Se registran las dos estrategias y el contexto en el contenedor.
3. Cuando un consumidor pide un envío, el contexto identifica el proveedor activo y delega en la estrategia correspondiente.
4. La estrategia arma el mensaje con el remitente configurado y ejecuta el envío.
5. El resultado vuelve al consumidor con el proveedor que lo procesó.

### 3.6 Acciones que debe realizar

1. Crear los DTOs de mensaje y resultado.
2. Crear el contrato de estrategia y el contrato de envío.
3. Crear la configuración tipada con lectura y validación desde variables de entorno.
4. Crear la estrategia SMTP con soporte de cuerpo HTML y texto plano.
5. Crear la estrategia de SendGrid con soporte de cuerpo HTML y texto plano.
6. Crear el contexto que selecciona la estrategia según el proveedor activo.
7. Registrar en el arranque la configuración, ambas estrategias y el contexto.
8. Refactorizar los dos controladores para recibir el contrato por inyección y dejar de construir manejadores con credenciales.
9. Refactorizar el job de recordatorios para recibir el contrato por inyección y enviar cuerpo HTML.
10. Eliminar los dos manejadores anteriores.
11. Eliminar la sección SMTP de todos los appsettings.
12. Agregar las variables de correo a los siete archivos de compose, al ejemplo de entorno y a los instaladores.
13. Actualizar la documentación de configuración.

### 3.7 Patrones a aplicar

- **Strategy:** contrato común, una implementación por proveedor, intercambiables sin tocar a los consumidores.
- **Contexto de selección:** un único punto decide qué estrategia se usa según la configuración.
- **Configuración externa:** los archivos versionados no portan valores de correo; el entorno es la única fuente.
- **Validación temprana:** el arranque valida presencia y forma; el negocio no descubre la falta de configuración en el camino de envío.
- **Inyección de dependencias:** ningún consumidor construye integradores de terceros con valores locales.

## 4. Archivos a crear

| Archivo | Descripción |
|---------|-------------|
| `DTO/Dtos/EmailMessage.cs` | Mensaje de correo agnóstico del proveedor |
| `DTO/Dtos/EmailSendResult.cs` | Resultado del envío |
| `BL/Email/IEmailStrategy.cs` | Contrato de estrategia |
| `BL/Email/IEmailSender.cs` | Contrato de envío consumible |
| `BL/Email/EmailSettings.cs` | Configuración tipada y lectura desde entorno |
| `BL/Email/EmailSender.cs` | Contexto de selección |
| `BL/Email/MailKitEmailStrategy.cs` | Estrategia SMTP |
| `BL/Email/SendGridEmailStrategy.cs` | Estrategia SendGrid |

## 5. Criterios de aceptación

- [ ] No queda ninguna credencial de correo en archivos versionados (búsqueda textual de la contraseña SMTP y de la clave de SendGrid vacía en producción)
- [ ] No queda la sección SMTP en ningún appsettings
- [ ] La API arranca con las variables del proveedor activo pobladas y falla con diagnóstico que nombra las variables faltantes
- [ ] El proveedor activo se puede cambiar entre MailKit y SendGrid solo por entorno, sin recompilar
- [ ] Los tres caminos de envío vigentes operan igual que antes
- [ ] El recordatorio diario conserva cuerpo HTML
- [ ] Los controladores y el job no construyen manejadores ni portan credenciales
- [ ] El job de recordatorios resuelve sus dependencias del contenedor sin error
- [ ] Los siete compose, el ejemplo de entorno y los instaladores incluyen las variables de correo
- [ ] La documentación de configuración describe las ocho variables

## 6. Fuera del alcance de esta spec

- Rotación de las credenciales ya comprometidas en el historial de git: trámite humano obligatorio.
- Limpieza de otros secretos hardcodeados en los compose (contraseña de base de datos y clave de token): corresponde a otra spec.
- Migración a gestor de secretos como único origen: esta spec admite tanto archivo de entorno como gestor de secretos, según el modo del instalador.
- Detalle de los tests: ver `109-spect-email-strategy-tests.md`.
