# Spec: Envío de correos con patrón Strategy - Test de integración con envío real

## 1. Resumen

Esta spec define el test de integración que envía un correo real con la estrategia MailKit, recuperando el comportamiento del test viejo de envío de correo. El test usa el servidor SMTP real y las credenciales del Secret Manager de .NET del proyecto de tests, nunca credenciales literales. Se ejecuta solo cuando el desarrollador lo habilita explícitamente y los secretos están poblados; en caso contrario se omite.

## 2. Contexto

- **Capa:** GymWebApp.Tests (integración)

### 2.1 Recursos utilizados

| Recurso | Nombre | Descripción | Spec |
|---------|--------|-------------|------|
| Implementación | Envío con patrón Strategy | Contrato, estrategias, contexto y configuración | `108-spect-email-strategy-provider-config-por-variables-entorno.md` |
| Secretos en tests | Secret Manager de .NET | Credenciales SMTP fuera del repositorio | `94-spect-secretos-testing-user-secrets.md` |
| Tests unitarios | Envío con patrón Strategy - Tests unitarios | Cobertura de lógica sin envío real | `109-spect-email-strategy-tests.md` |

### 2.2 Dependencias

| Dependencia | Tipo | Descripción |
|-------------|------|-------------|
| Framework de tests | xUnit | Estructura de la prueba |
| Cliente SMTP real | MailKit | Envío efectivo del correo |
| Cargador de configuración | `Integration/Common/ConfigHelper.cs` | Fuente única de configuración de testing con secretos de usuario |
| Atributo de habilitación | Helper de tests | Omite la prueba salvo habilitación explícita y secretos presentes |

## 3. Caso de prueba

| Caso | Entrada | Resultado esperado |
|------|---------|--------------------|
| Envío real exitoso | Configuración SMTP real desde secretos de usuario y mensaje de prueba | El correo se envía por MailKit y el resultado reporta éxito |

## 4. Configuración de ejecución

| Clave | Obligatoria | Descripción |
|-------|-------------|-------------|
| `Email:FromName` | No | Nombre del remitente; por defecto `Fitness Gym` |
| `Email:FromEmail` | Sí | Correo remitente |
| `Email:MailKitServer` | No | Servidor SMTP; por defecto `smtp.gmail.com` |
| `Email:MailKitPort` | No | Puerto SMTP; por defecto `587` |
| `Email:MailKitUsername` | Sí | Usuario SMTP |
| `Email:MailKitPassword` | Sí | Contraseña o app password SMTP |
| `Email:ToName` | No | Nombre del destinatario; por defecto `Destinatario` |
| `Email:ToEmail` | No | Correo destinatario; por defecto el usuario SMTP |

- Las claves se cargan desde el Secret Manager de .NET del proyecto de tests, después del JSON de testing.
- La prueba se omite si `RUN_REAL_EMAIL_TESTS` no vale `true` o si falta alguna clave obligatoria.
- La prueba no se ejecuta en CI ni en la corrida por defecto.
- El mensaje de prueba conserva el asunto y el cuerpo del test viejo.

## 5. Archivos a crear y modificar

| Archivo | Cambio |
|---------|--------|
| `GymWebApp.Tests/GymWebApp.Tests.csproj` | Agrega el identificador de secretos de usuario y la referencia al proveedor de secretos de usuario |
| `GymWebApp.Tests/Integration/Common/ConfigHelper.cs` | Agrega la fuente de secretos de usuario después del JSON de testing |
| `GymWebApp.Tests/Integration/Helpers/RealEmailFactAttribute.cs` | Nuevo: omite la prueba sin habilitación explícita o sin secretos |
| `GymWebApp.Tests/Integration/Features/Email/EmailStrategyRealSendTests.cs` | Nuevo: test de envío real con la estrategia MailKit |

## 6. Acciones que debe realizar

1. Agregar el identificador de secretos de usuario al csproj del proyecto de tests.
2. Agregar la referencia al proveedor de secretos de usuario al csproj del proyecto de tests.
3. Agregar la fuente de secretos de usuario al cargador unificado de configuración de testing, después del JSON.
4. Crear el helper de habilitación que omite la prueba si no está habilitada o si faltan secretos obligatorios.
5. Crear el test de integración que construye la estrategia MailKit con un cliente SMTP real y envía el mensaje de prueba.
6. Actualizar la spec 109 para que el envío real quede fuera de su alcance y apunte a esta spec.
7. Documentar las claves de secretos y el comando de habilitación en esta spec.

## 7. Criterios de aceptación

- [ ] El test envía un correo real por MailKit cuando está habilitado y los secretos están poblados
- [ ] El resultado del envío reporta éxito
- [ ] Ninguna credencial de correo queda en archivos versionados
- [ ] El test se omite por defecto y en CI
- [ ] El test usa la estrategia MailKit y un cliente SMTP real
- [ ] El caso viejo de envío real queda cubierto

## 8. Fuera del alcance de esta spec

- Rotación de la contraseña de Gmail comprometida: trámite humano.
- Envío real con SendGrid.
- Pruebas end-to-end del flujo de correo.
