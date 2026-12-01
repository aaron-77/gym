# Spec: Envío de correos con patrón Strategy - Tests unitarios

## 1. Resumen

Esta spec define las pruebas unitarias del envío de correos unificado bajo el patrón Strategy y de la lectura de configuración por variables de entorno. Las pruebas unitarias no realizan envíos reales: validan la selección de estrategia, el armado del mensaje, la invocación con un cliente SMTP falso y la validación de configuración. El test de integración que envía un correo real se define en la spec 110. Los valores sensibles del test de integración viven en el Secret Manager de .NET del proyecto de tests, nunca en archivos versionados.

## 2. Contexto

- **Capa:** GymWebApp.Tests (unitarios)

### 2.1 Recursos utilizados

| Recurso | Nombre | Descripción | Spec |
|---------|--------|-------------|------|
| Implementación | Envío con patrón Strategy | Contrato, estrategias, contexto y configuración | `108-spect-email-strategy-provider-config-por-variables-entorno.md` |
| Secretos en tests | Secret Manager de .NET | Los valores sensibles de pruebas no viven en archivos versionados | `94-spect-secretos-testing-user-secrets.md` |
| Test de integración | Envío real de correo | Test que envía un correo real con MailKit | `110-spect-email-real-send-integration-tests.md` |

### 2.2 Dependencias

| Dependencia | Tipo | Descripción |
|-------------|------|-------------|
| Framework de tests | xUnit | Estructura de pruebas |
| Dobles de prueba | Framework | Estrategias falsas y logger falso para aislar el contexto |

## 3. Casos de prueba

### 3.1 Selección de estrategia

| Caso | Entrada | Resultado esperado |
|------|---------|--------------------|
| Proveedor MailKit | Configuración con proveedor MailKit y dos estrategias falsas | Solo se invoca la estrategia MailKit; el resultado reporta MailKit |
| Proveedor SendGrid | Configuración con proveedor SendGrid y dos estrategias falsas | Solo se invoca la estrategia SendGrid; el resultado reporta SendGrid |
| Proveedor sin estrategia registrada | Configuración con un proveedor y una lista de estrategias que no lo incluye | Se lanza error de configuración que nombra el proveedor |

### 3.2 Armado del mensaje

| Caso | Entrada | Resultado esperado |
|------|---------|--------------------|
| Mensaje HTML | Mensaje con indicador de HTML activo | La estrategia recibe el mensaje con el indicador de HTML activo |
| Mensaje texto plano | Mensaje con indicador de HTML inactivo | La estrategia recibe el mensaje con el indicador de HTML inactivo |

### 3.3 Validación de configuración

| Caso | Entorno | Resultado esperado |
|------|---------|--------------------|
| Proveedor inválido | `EMAIL_PROVIDER` con valor no permitido | Error que nombra `EMAIL_PROVIDER` y los valores válidos |
| Remitente faltante | `EMAIL_FROM_EMAIL` vacío | Error que nombra `EMAIL_FROM_EMAIL` |
| MailKit sin secreto | Proveedor MailKit con `MAILKIT_PASSWORD` vacío | Error que nombra `MAILKIT_PASSWORD` |
| SendGrid sin secreto | Proveedor SendGrid con `SENDGRID_API_KEY` vacío | Error que nombra `SENDGRID_API_KEY` |
| Configuración completa | Variables del proveedor activo pobladas | Configuración tipada construida sin error |

Las pruebas que manipulan variables de entorno deben restaurar el entorno original al finalizar para no afectar a otras pruebas.

## 4. Archivos a crear y modificar

| Archivo | Cambio |
|---------|--------|
| `GymWebApp.Tests/EmailManagerTests.cs` | Se reemplaza: el armado del mensaje pasa a `EmailStrategyTests.cs`; el envío real pasa a la spec 110 |
| `GymWebApp.Tests/EmailStrategyTests.cs` | Nuevo: selección de estrategia, armado de mensaje, invocación con cliente SMTP falso y validación de configuración |

## 5. Criterios de aceptación

- [ ] Las pruebas unitarias no realizan envíos reales de correo
- [ ] Ninguna credencial de correo queda en archivos de test
- [ ] Se cubre la selección de estrategia para ambos proveedores
- [ ] Se cubre el armado del mensaje con y sin HTML
- [ ] Se cubre la invocación de la estrategia MailKit con un cliente SMTP falso
- [ ] Se cubre la validación de configuración faltante o inválida
- [ ] Las pruebas restauran las variables de entorno que manipulan

## 6. Fuera del alcance de esta spec

- El envío real de correo: se define en la spec 110.
- Pruebas end-to-end del flujo de envío.
