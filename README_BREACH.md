# BREACH: Protocolo Cero — prototipo local

Abre el proyecto con Unity 6000.6.4f1, carga `Assets/Scenes/SampleScene.unity` y pulsa Play. El juego se inicializa automáticamente; no hay que agregar objetos a la escena.

Elige analista o Black Hat. Mueve al personaje con WASD o las flechas. Usa E cerca de una consola para realizar una tarea o reparar un nodo. Pulsa R cerca de un cuerpo o de la mesa central para abrir una reunión. Como Black Hat, Q elimina a un analista cercano, F sabotea el nodo activo más cercano y X activa la apariencia de otro agente.

El objetivo del SOC es completar 12 tareas o expulsar al Black Hat. El Black Hat gana al alcanzar la paridad o mantener tres nodos caídos durante 40 segundos. La reparación requiere mantener pulsado el botón durante 12 segundos. Los analistas eliminados aún pueden hacer tareas, pero no reparar ni votar.

Esta es una versión local de prueba con cinco bots, gráficos generados por código y preguntas de seguridad. No incluye multijugador en red, chat, backend, registro, autenticación real ni las mecánicas y minijuegos completos del concepto. El comportamiento de los bots y el equilibrio son provisionales.
