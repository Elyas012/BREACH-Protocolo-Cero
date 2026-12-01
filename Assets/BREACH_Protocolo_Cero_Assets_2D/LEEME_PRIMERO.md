# BREACH: PROTOCOLO CERO — ASSETS 2D (PACK MVP)

Un paquete visual y sonoro de prototipo creado a partir de las pantallas 2D aprobadas de la presentación Canva BREACH: PROTOCOLO CERO. Diseño 2D cenital, personajes chibi/encapuchados; NO 3D ni isométrico.

## CONTENIDO

- `00_Referencias_Pantallas_Canva`: capturas conceptuales aprobadas de diapositivas. **Son REFERENCIAS planas**, con textos y HUD incrustados, no sprites recortables ni escenas Unity funcionales.
- `01_Personajes`: 6 personajes en PNG RGBA individual, iconos HD, retratos y sheets WALK de 4 direcciones × 4 frames; poses de interactuar, reparar, reportar, eliminado y holograma. Filas walk: DOWN, LEFT, RIGHT, UP. Cada frame 128 × 128. Estilo 2D simple redibujado para el prototipo, no animación definitiva.
- `02_Tilesets`: tiles 64 × 64 (pisos, paredes, puertas, ventanas, ventilación y señalización) + atlas 8 columnas.
- `03_Objetos_Interactivos`: servidores, consolas, cámaras, generadores, lectores, escritorios, plantas y objetos del centro de datos en PNG RGBA.
- `04_UI`: componentes PNG RGBA reutilizables (paneles, botones, barras, iconos y HUD 1920 × 1080).
- `05_Minigames`: bloques visuales reutilizables para SQL, Firewall, Logs y TLS. Algunos minijuegos requerirán lógica, más arte y pruebas de jugabilidad.
- `06_Mapas_2D`: mapa del centro de datos 2688 × 1664 sin personajes ni HUD, estado normal/Kernel Panic, 9 recortes de zonas y JSON con salas, puntos de spawn, puertas, objetos y colisiones de referencia.
- `07_Efectos_2D`: spritesheets simples de 4 fotogramas para sabotaje, reparación, restauración y votación.
- `08_Sonidos_SFX`: efectos originales básicos en WAV mono 44.1 kHz.
- `09_Unity`: recomendaciones de importación, slice y PPU.

## IMPORTACIÓN RÁPIDA UNITY

1. Copia las carpetas `01_Personajes` a `08_Sonidos_SFX` dentro de `Assets/BREACH/` en tu proyecto Unity.
2. Selecciona los PNG: `Texture Type = Sprite (2D and UI)`; `Alpha is Transparency = activado`.
3. Personajes: `Pixels Per Unit = 128`; para el spritesheet `Sprite Mode = Multiple` y `Slice > Grid By Cell Size 128 × 128`, de izquierda a derecha.
4. Tiles: `Pixels Per Unit = 64`; atlas `Sprite Mode = Multiple`, slice 64 × 64. Mapa ortográfico cenital con Tilemap.
5. Las posiciones del JSON de mapa usan coordenadas de tiles y origen arriba-izquierda. Para Unity Tilemap debes invertir el eje Y o adaptar tu conversión.
6. Los PNG de mapas son imágenes de fondo listas para una demo; para un mapa interactivo reconstruye Tilemaps por capas a partir de los tiles y colisiones del JSON.
7. `04_UI/HUD/hud_base_1920x1080_transparente.png` es un marco vacío de HUD y se adapta a un Canvas Screen Space - Overlay.

## CONEXIÓN CON EL DISEÑO DE JUEGO

- 4–8 jugadores, 1–2 infiltrados.
- Nodos: Base de Datos (SQL), IAM/Autenticación, Energía, Monitoreo/Logs y Firewall. La sala de Operaciones central coordina el equipo.
- Las bajas activan estados `OFFLINE` y tareas de restauración. Las pantallas conceptuales del Canva sirven como guía de arte.
- Condición propuesta: Kernel Panic si tres nodos están caídos a la vez durante 40 segundos.

## ALCANCE Y LIMITACIONES

Este ZIP es un **kit base de assets para el MVP**, no un juego terminado: todavía se requieren lógica C#, Mirror/Netcode, bases de datos, animaciones finales, variantes de mapas, transiciones, optimización, UI funcional, efectos y QA. Las animaciones son prototipos simples; el arte de las diapositivas es conceptual. Revisa la consistencia de las escalas al integrar.

Fuentes del arte: creaciones originales de esta conversación y recursos gráficos 2D elaborados para el proyecto del usuario. No se incluyen fuentes tipográficas ni código de terceros.
