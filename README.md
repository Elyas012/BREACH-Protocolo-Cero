# BREACH: Protocolo Cero

**BREACH: Protocolo Cero** es un proyecto de juego multijugador asimétrico que combina deducción social, sabotaje y simulación de ciberseguridad. En un centro de datos, los analistas de un SOC intentan mantener en funcionamiento la infraestructura y completar una auditoría, mientras uno o dos **Black Hats** se infiltran, sabotean los servicios y eliminan jugadores.

La idea central es **«si te mata, se cae el servidor»**: cada analista está vinculado a un nodo vital. Cuando es eliminado, su servicio queda fuera de línea y altera el entorno para todos. Los supervivientes deben decidir entre reparar la infraestructura, completar sus tareas y descubrir al infiltrado antes de que el sistema colapse.

> **Estado actual:** existe un prototipo local con bots. El prototipo incluye cuentas de práctica mediante un servidor HTTPS. El multijugador y varias mecánicas descritas a continuación siguen en la hoja de ruta. Consulta [Estado del prototipo](#estado-del-prototipo) para conocer lo que se puede probar hoy.

## Propuesta de valor

- **Aprender jugando:** traducir conceptos de ciberseguridad a tareas visuales y accesibles, útiles para introducir temas de seguridad sin convertir cada partida en un laboratorio técnico.
- **Deducción social con consecuencias:** cada baja afecta a un servicio y obliga al equipo a redistribuir sus prioridades.
- **Público objetivo:** jugadores de PC interesados en partidas cooperativas y competitivas, además de universidades, bootcamps y equipos de formación que puedan utilizar el juego como apoyo educativo.
- **Modelo comercial propuesto:** venta directa en plataformas como Steam o itch.io y, a futuro, licencias institucionales con métricas de aprendizaje. Estos planes están sujetos a validación.

## Diseño de la partida

El concepto contempla partidas de **4 a 8 jugadores** en un mapa cenital o isométrico, con uno o dos Black Hats y el resto como analistas SOC. Los jugadores recorren un centro de datos con salas de servidores, perímetro, bóveda de datos y monitoreo. La visión limitada y los pasillos generan oportunidades para el engaño y las emboscadas.

La partida alterna dos fases:

1. **Operaciones:** los analistas realizan tareas breves de seguridad y reparan servicios; los Black Hats fingen trabajar, sabotean y buscan oportunidades para eliminar.
2. **Comité de crisis:** al reportar un cuerpo o convocar una reunión, los jugadores debaten y votan para expulsar a un sospechoso.

Cada analista recibe un nodo asociado. Al caer, deja ese nodo fuera de línea y los analistas vivos deben acudir a su consola para restaurarlo. El jugador eliminado pasa a **modo proceso zombi o respaldo**: puede terminar tareas pendientes, pero no reparar nodos ni participar en las reuniones.

### Nodos y consecuencias propuestas

| Nodo | Ejemplo de efecto al quedar fuera de línea |
| --- | --- |
| Base de datos | Se pierde el acceso al registro de auditoría de puertas y salas. |
| Firewall o perímetro | Se habilitan accesos rápidos o conductos para los Black Hats. |
| Autenticación | Los fallos de permisos dificultan o retrasan las tareas. |
| Energía y red | Se produce un apagón parcial y disminuye la visión de los analistas. |
| Monitoreo | Las cámaras y el mapa táctico dejan de mostrar información. |

La selección definitiva de nodos y sus efectos se ajustará durante el desarrollo; el MVP plantea comenzar con cuatro.

### Tareas de seguridad propuestas

Los minijuegos se inspiran en las interacciones rápidas de *Among Us* y buscan durar aproximadamente entre 8 y 15 segundos:

| Tarea | Interacción propuesta | Concepto que representa |
| --- | --- | --- |
| Blindaje SQL | Sustituir partes vulnerables de una consulta por parámetros. | Prevención de inyección SQL. |
| Escudo de paquetes | Identificar y bloquear tráfico anómalo antes de saturar un servicio. | Filtrado de tráfico y mitigación de DDoS. |
| Certificados TLS | Identificar o emparejar elementos válidos de una conexión segura. | Certificados y protección de datos en tránsito. |
| Inspección de logs | Encontrar eventos sospechosos entre registros. | Monitoreo y análisis de incidentes. |
| Verificación de integridad | Comparar una huella con la referencia y decidir si se pone en cuarentena. | Comprobación de integridad de archivos. |
| Autenticación multifactor | Completar una verificación con contraseña y código temporal. | Control de acceso y factores de autenticación. |

Son **simulaciones de juego**, diseñadas para transmitir conceptos de forma sencilla; no sustituyen la práctica técnica real.

### Habilidades del Black Hat

- **Exploit:** eliminar a un analista cercano y provocar la caída de su nodo, con un tiempo de reutilización.
- **Malware:** sabotear un nodo y obligar a los analistas a responder.
- **Spoofing:** adoptar temporalmente la apariencia de otro jugador para confundir a los testigos.

### Condiciones de victoria

- **Analistas SOC:** completar la auditoría de seguridad o expulsar a todos los Black Hats.
- **Black Hats:** alcanzar la paridad con los analistas activos o mantener varios nodos críticos caídos hasta provocar un *Kernel Panic*.

El material de diseño menciona tanto 40 como 45 segundos para el colapso con tres nodos caídos. El prototipo usa **40 segundos**; la duración definitiva queda pendiente de equilibrio.

## Arquitectura y seguridad previstas

El proyecto utiliza Unity y C#. Para la versión multijugador se contempla Mirror o una alternativa de red con **autoridad de servidor**, de modo que el servidor valide acciones críticas como movimientos, tareas, eliminaciones y cambios de rol. La tecnología definitiva aún no está seleccionada.

También se contempla una API independiente para cuentas, salas y estadísticas, con una base de datos relacional. La seguridad real del producto debe diseñarse y verificarse durante su implementación:

- Contraseñas almacenadas en el servidor mediante Argon2id o BCrypt con salt; las credenciales deben viajar protegidas mediante TLS.
- Sesiones mediante tokens firmados y, si se implementa, un segundo factor como TOTP. Un JWT es un token de sesión y no constituye por sí solo autenticación multifactor.
- Comunicación protegida mediante TLS/WSS o un transporte seguro adecuado, y validación de las acciones en el servidor.
- Separación entre autenticación, persistencia y salas de juego para reducir el impacto de fallos.

Estas medidas son **objetivos de arquitectura**, no características de seguridad implementadas o auditadas actualmente.

## Hoja de ruta propuesta

1. **Prototipo de jugabilidad:** movimiento, tareas, nodos, sabotajes, reuniones y condiciones de victoria.
2. **Multijugador:** sala para 4 a 8 jugadores, sincronización, roles y validación autoritativa.
3. **Cuentas y backend:** registro, inicio de sesión, sesiones y persistencia de usuarios y partidas.
4. **Contenido y equilibrio:** minijuegos interactivos, efectos de cada nodo, mapa, arte, audio y pruebas con jugadores.
5. **Posibles funciones educativas:** métricas para instituciones y herramientas de seguimiento, sujetas a diseño y validación.

## Estado del prototipo

Actualmente se puede probar una partida **local contra cinco bots**. Incluye un centro de datos 3D generado por código con juego en primera persona y vista cenital en el acceso, cuatro salas conectadas con una estación por nodo, selección de rol, seis minijuegos de seguridad repartidos en doce tareas, sabotaje, eliminación, reparación, votaciones y condiciones de victoria. Los modelos y el comportamiento de los bots son provisionales. El movimiento sigue en el plano del suelo. Las consolas, los equipos y la mesa de crisis bloquean el paso.

**Todavía no incluye:** multijugador en red, chat ni todos los efectos de nodos planteados en el diseño. El registro y el TOTP funcionan con el servidor local de autenticación.

### Minijuegos por estación

| Estación | Minijuegos |
| --- | --- |
| Base de datos | Arrastrar parámetros SQL y comparar huellas de referencia y copia. |
| Firewall | Bloquear paquetes anómalos y conectar certificados simulados con sus huellas registradas. |
| Autenticación | Completar el acceso con una clave de práctica y un token temporal, y emparejar certificados de prueba. |
| Energía y red | Revisar el registro de monitoreo, bloquear el origen simulado y verificar la huella de una copia. |

### Ejecutar

1. Abre el proyecto con **Unity 6000.6.4f1**.
2. Abre `Assets/Scenes/SampleScene.unity` y pulsa **Play**. El prototipo se inicializa automáticamente.
3. Pulsa **JUGAR** y **ABRIR ACCESO SEGURO**. Completa el acceso y el TOTP en tu navegador y vuelve a Unity. Consulta [la guía del servidor de autenticación](Server/Breach.Auth/README.md).

### Controles del prototipo

| Acción | Control |
| --- | --- |
| Moverse | WASD o flechas |
| Mirar | Ratón |
| Liberar o recuperar el cursor | Esc o clic en la vista de juego |
| Interactuar con una consola | E |
| Reportar un cuerpo o convocar reunión cerca de la mesa | R |
| Eliminar a un analista cercano, como Black Hat | Q |
| Sabotear el nodo de la sala actual, como Black Hat | F |
| Copiar temporalmente la identidad del último operador cercano, como Black Hat | X |

Las escenas de las habitaciones están en `Assets/Scenes/Modulos`. Inicia desde `SampleScene`, comienza la partida en Operaciones y acércate a la puerta inferior para elegir otra sala. Los operadores, cuerpos, reportes y eliminaciones se limitan a la sala actual; los nodos y la partida mantienen su estado al cambiar de escena. Los bots pueden presenciar eliminaciones y reportar cuerpos. La privacidad es una mecánica del prototipo local: todavía no hay multijugador ni aislamiento de red.

Los analistas ganan al completar **12 tareas** o expulsar al Black Hat. El Black Hat gana al alcanzar la paridad o mantener **tres nodos caídos durante 40 segundos**. Para reparar un nodo, mantén pulsado el botón de reinicio durante 12 segundos.

### Verificar las reglas

Con el SDK de .NET 10 instalado, ejecuta `dotnet run --project Tests/Reglas/Reglas.csproj`. Las pruebas comprueban la selección de auditorías, la acumulación de Kernel Panic, las condiciones de victoria y el recuento de votos; no sustituyen una partida de prueba dentro de Unity.

### Animaciones y Animator

Al importar el proyecto, Unity prepara clips y controladores editables para los seis personajes en `Assets/Animaciones/Breach` y sus prefabs en `Assets/Resources/PersonajesAnimados`. Cada controlador contiene reposo, caminar en cuatro direcciones, interacción y fantasma. Los personajes de la partida usan esos Animator cuando están disponibles.

Si los sprites aún se estaban importando, ejecuta **BREACH > Preparar animaciones de personajes** en el menú de Unity. La preparación no sobrescribe los clips, controladores o prefabs existentes. Los assets generados deben agregarse a Git si se desea compartirlos.
