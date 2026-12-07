# Servidor de autenticación de BREACH

## Demostración local

Requiere .NET 10 SDK y PowerShell 7. Abre PowerShell en la raíz del repositorio y ejecuta:

```powershell
dotnet dev-certs https --trust
$env:Breach__TotpKey = [Convert]::ToBase64String([Security.Cryptography.RandomNumberGenerator]::GetBytes(32))
dotnet run --project Server/Breach.Auth --urls https://localhost:7443
```

Conserva la misma clave secreta entre reinicios si quieres conservar las cuentas. El ejemplo genera la clave una vez para una demostración nueva. Para un uso persistente, suministra `Breach__TotpKey` desde el gestor de secretos del servidor. SQLite se crea en `data/operators.db` dentro del directorio del servicio. `Breach__DataDirectory` permite usar otra ubicación. Conserva la clave y la copia de seguridad de la base por separado.

En Unity, abre `SampleScene.unity`, pulsa **Play**, **JUGAR** y **ABRIR ACCESO SEGURO**. En el navegador usa el código de enlace que muestra el juego. Crea un usuario con una contraseña de 15 a 128 caracteres. En el primer acceso, ingresa manualmente la clave mostrada en tu app autenticadora como cuenta basada en tiempo. Envía sus seis dígitos y vuelve a Unity. El lobby se abre después de la verificación.

En un celular configura `Assets/Resources/Breach/AuthServer.txt` con el origen HTTPS alcanzable del servidor y usa un certificado que el dispositivo reconozca. `localhost` apunta al propio dispositivo. Usa el mismo origen en `Breach__PublicUrl` y configura Kestrel para ese certificado.

## Google

Crea un cliente OAuth de tipo **Aplicación web** en Google Cloud y registra exactamente `https://localhost:7443/signin-google` para la demo, o la URL equivalente de tu despliegue. Agrega las cuentas de prueba en Google Cloud cuando la pantalla de consentimiento esté en pruebas. Proporciona el identificador y el secreto al servidor como `Google__ClientId` y `Google__ClientSecret`. El botón aparece solo cuando ambas opciones están configuradas. El proveedor valida el primer factor y BREACH exige el TOTP. Cada cuenta de Google se identifica por su sujeto del proveedor y recibe un alias local, sin vinculación automática con un usuario de contraseña.

## Qué se puede demostrar

- La contraseña se guarda con el formato versionado de ASP.NET Core Identity, PBKDF2-HMAC-SHA-512, sal aleatoria y 210 000 iteraciones. Dos cuentas con la misma contraseña producen hashes distintos. La verificación recalcula el hash.
- Cinco fallos bloquean la cuenta durante diez minutos. También hay límites por dirección IP, por flujo y por cuenta para el segundo factor. Estas medidas reducen las oportunidades de adivinación.
- El TOTP de seis dígitos tiene intervalos de 30 segundos. SQLite guarda la semilla cifrada con AES-256-GCM y registra de forma atómica el último intervalo aceptado para impedir reutilización.
- El flujo del juego caduca en diez minutos. El navegador usa un código de enlace y el cliente conserva una prueba privada en memoria. El alias verificado se entrega una sola vez.
- Este servicio está preparado como prototipo de un solo proceso. El lobby es local. Queda pendiente recuperación de cuenta/TOTP y no hay sesión de juego en red. Las propiedades de seguridad del prototipo no equivalen a una auditoría de producción.

## Contrato y pruebas

| Ruta | Resultado |
| --- | --- |
| POST /device/start | Devuelve `flow`, `proof`, `pin` y `url` para un enlace efímero. |
| GET /access?flow=… | Formulario HTTPS de registro o acceso; ofrece Google si está configurado. Los POST del navegador verifican antifalsificación. |
| POST /device/poll | Recibe `flow` y `proof`. Devuelve `ready=false` mientras el TOTP esté pendiente; cuando está listo, entrega el alias una sola vez. |

La colección `postman/collections/Breach.Auth.postman_collection.json` verifica el inicio y la consulta del flujo. Para comprobar el registro, el cifrado, el bloqueo y el TOTP, ejecuta el siguiente comando contra una instancia de demostración con base desechable:

```powershell
python Server/Breach.Auth/smoke_auth.py https://localhost:7443 Server/Breach.Auth/data/operators.db
```

La prueba crea cuentas ficticias. Usa `--dev-insecure` exclusivamente si esa instancia de localhost usa un certificado de prueba sin confianza.
