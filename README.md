# Dungeon Quest — Q-Learning & A\* (Unity)

Juego 2D pixel art desarrollado en **Unity 6** y **C#** para la materia de **Inteligencia Artificial**. Eres el Guardián Arcano y debes guiar a un mago aprendiz dotado de memoria **Q-Learning** a través de **15 mazmorras** llenas de muros, lava, runas y barreras láser.

## Características principales
- **IA híbrida (Q-Learning + A\*):**
  - El agente aprende en modo guiado por el jugador (`playerGuidedMode`), evitando auto-resolver los niveles solo con pulsar `ESPACIO`.
  - Visualización en tiempo real de la ruta (**Visión Arcana**) y de las flechas de la política óptima (**Política Q**).
  - Telemetría en vivo (`ε` de exploración y estado de los láseres).
- **15 niveles con 4 biomas distintos** (Losas de piedra, Pantano musgoso, Basalto volcánico y Cristal arcano), cada uno validado automáticamente por BFS.
- **Gráficos y shaders 2D en URP:**
  - Sprites pixel art procedurales 32×32 y decoración ambiental (marco perimetral, antorchas, braseros, musgo, calaveras, sellos y brasas flotantes).
  - Shaders personalizados (`PixelOutline`, `LavaPulse`, `EnergyPulse`) y luces 2D dinámicas con parpadeo orgánico (`Light2DPulse`).
  - Post-procesado URP (`Bloom` + `Vignette`).
- **Audio 8-bit procedural:** Música de mazmorra en bucle y efectos de sonido sintetizados en tiempo real (`SoundManager.cs`).
- **Tutorial rápido e Historia (Lore)** integrados en el menú principal y en el HUD.

## Cómo abrir el proyecto
1. Clona este repositorio.
2. Ábrelo con **Unity Hub** usando **Unity `6000.7.1f1`** (o superior compatible).
3. La escena principal configurada en *Build Settings* es `Assets/guardado.unity`.
4. Pulsa **Play**, inicia la mazmorra, usa los hechizos para guiar al mago y presiona **`ESPACIO`**.

## Controles principales
- **Clic izquierdo en el tablero:** Aplicar el hechizo activo (`Atracción Q+`, `Repulsión Q-`, `Barricada`, `Portal`, `Disipar`).
- **`ESPACIO`:** Iniciar el movimiento del mago.
- **Panel izquierdo:** Selector de niveles `< / >`, *Visión*, *Política Q*, *Reiniciar*, *Menú*, *Tutorial/Lore* y botón de silencio.
