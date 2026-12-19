# Plan: Cazafantasmas AR (v2, enfocado en que sea divertido y vistoso)

## >>> ESTADO ACTUAL (actualizado 2026-12-13) - LEER PRIMERO AL RETOMAR <<<

**Hecho (Fase 0 completa):**
- Android Build Support instalado; plataforma Android activa; Player Settings: Min API **30** (Android 11), IL2CPP, ARM64, package name propio; ARCore activo (Required).
- **Prueba de humo OK**: la app compilada abre la cámara, detecta planos y se interactúa bien en el teléfono.
- Escenas creadas con el script `Assets/Editor/CazaSceneBuilder.cs` (menú **Cazafantasmas > 1 - Crear escenas**): `Assets/Scenes/MainMenu.unity` (sin AR) y `Assets/Scenes/Game.unity` (copia limpia de la plantilla: AR Session, XR Origin (AR Rig), Directional Light, EventSystem). Ambas están en Build Settings (MainMenu primero). Plan de escenas: **MainMenu, Game (escaneo + juego + HUD), Results** (esta última se crea en Fase 7; el puntaje pasa por clase estática + PlayerPrefs "BestScore").
- `Assets/Scripts/MainMenuController.cs` (muestra mejor puntaje, botón Jugar carga "Game").
- **Menú principal: diseño provisional y feo.** El usuario pidió que se rehaga y mejore visualmente más adelante (Fase 7). **El juego es HORIZONTAL (decisión del usuario, 2026-12-13)**: canvases con referencia 1920x1080, orientación Auto-Rotation solo Landscape Left/Right (la fija el menú 3). Al probar en el editor, poner la Game view en 1920x1080, no "Free Aspect". Todo diseño de UI nuevo debe pensarse en horizontal (botón del haz a la derecha, pulgares en los lados).

**Modelos importados (decisión tomada):**
| Modelo | Carpeta | Triángulos | Tamaño real | Uso |
|---|---|---|---|---|
| Spooky Ghost Lite | `Assets/Spooky Ghost Lite/` | 6,692 | 1.35 x 1.74 x 1.14 m | Fantasmita / Tímido / Travieso (12 prefabs con sombrero, cuernos, hacha; URP/Lit; solo anim idle) |
| GhostCharacter_Free | `Assets/GhostCharacter_Free/` | 6,096 | ~1.1 x 1.5 x 1.5 m | Escudado y jefe (escalado + brillo rojo). Anims: idle, run, attack, attack_shift, **dissolve** (usar en captura), **surprised** (al golpearlo). Materiales Shader Graph (URP) |
| Inktober (zip) | `Assets/Models/GhostInktober/` | **355,584** | 0.19 x 0.52 x 0.11 m | **DESCARTADO** (demasiado pesado para móvil). Quedó un prefab `Assets/Prefabs/GhostInktober.prefab` sin usar; se puede borrar junto con la carpeta |
- **Ojo escala AR**: los fantasmas miden ~1.5 m, demasiado grandes para un cuarto. Escalarlos a ~0.3-0.5 m en el prefab (regla del plan: se ajusta el prefab, no el mundo).
- Scripts de editor auxiliares: `Assets/Editor/ModelImportSettings.cs` (texturas de `Assets/Models/` a 1024 px) y `Assets/Editor/ModelReview.cs` (menú **Cazafantasmas > 2 - Revisar modelos**).

**Errores conocidos (se ignoran):** `NullReferenceException ... HostView.GetExtraButtonsWidth` en la consola. Es un bug de la interfaz del editor de Unity provocado por el layout "TutorialLayout" de la plantilla; NO es del proyecto ni afecta compilación. Se puede quitar con Layout > Default (arriba a la derecha) o reiniciando Unity.

**Cómo trabajamos (preferencias del usuario):**
- Guiarlo **paso a paso**, un paso por mensaje, esperando su confirmación. Él ya sabe activar la depuración USB.
- Claude hace la mayor parte: escribe scripts C# y **herramientas de editor con menú** (`Cazafantasmas > ...`) que el usuario ejecuta con un clic, porque no se puede manejar el editor de Unity directamente. El usuario hace lo manual: descargas, Build Profiles, probar en el teléfono.
- Cada pantalla en su **propia escena**, al final funcionando en conjunto.
- Quiere un juego **enganchante y vistoso**: no recortar el diseño de juego/UX/juice.
- Input System **nuevo solamente** (activeInputHandler=1): no usar `Input.*` antiguo; UI con `InputSystemUIInputModule`.

**Pendiente de preguntar/obtener:** fecha de entrega; sonidos/música gratis (freesound, Kenney audio); recordar que falta la Fase 4 en adelante (Fase 3 escrita, por probar).

**FASE 2 TERMINADA (2026-12-13)**: probada en el teléfono, el usuario dio el visto bueno de sensación. Ajustes hechos: zumbido del haz más agudo/alto (220 Hz+, volumen 0.9), spawn a 2.8-3.8 m, velocidad del fantasma 0.3 m/s, todo pasado a horizontal. Horizontal probado en el teléfono y aprobado por el usuario (menú 3 ya ejecutado). **Siguiente sesión: Fase 3 (recomendar effort xhigh al usuario antes de empezar).**
Notas de la Fase 2:
- Scripts nuevos en `Assets/Scripts/`: `Ghost` (aro de captura, flote, succión al capturar), `CaptureBeam` (haz, energía 5 s/recarga 3 s, sobrecalentamiento, mira), `HoldButton`, `GameHUD` (puntaje + pistas), `GameSession` (estática: puntaje/capturas/BestScore), `Sfx` (sonidos generados por código, sin archivos), `ScreenFX` (flash + vibración), `FloatingText` (+100 flotante), `PracticeSpawner` (siempre 1 fantasma para practicar; se reemplaza en Fase 3).
- Herramienta: `Assets/Editor/CazaPhase2Builder.cs` -> menú **Cazafantasmas > 3 - Preparar Fase 2**. Genera texturas/materiales en `Assets/Art/`, partículas en `Assets/Prefabs/FX/`, prefab `Assets/Prefabs/Ghost_Fantasmita.prefab` (usa `Spooky Ghost (1)` a escala 0.3) y arma HUD (velo, viñeta, mira, puntaje, botón HAZ con aro de energía) + `GameSystems` en la escena Game. Es re-ejecutable.
- Decisión: la mira NO usa colliders; `CaptureBeam` compara el rayo del centro de pantalla con `Ghost.hitRadius` (más generoso en móvil). En el editor, **barra espaciadora = haz**.
- **Botón HAZ en el teléfono**: el EventSystem de Game usa `XRUIInputModule` (lo exige el XR Ray Interactor), que con el Input System nuevo NO convierte toques en click. Por eso `HoldButton` lee `Touchscreen.current`/`Mouse.current` directo (zona táctil 1.25x, sigue al dedo que empezó en el botón). Usar este patrón para cualquier botón de la escena Game.
- Se quitó el paquete `com.unity.learn.iet-framework` (tutoriales de la plantilla) para eliminar los errores `HostView.GetExtraButtonsWidth`.
- **Avisar al usuario cuándo subir el esfuerzo (effort) del modelo**: Fase 3, Fase 6 y bugs difíciles solo reproducibles en el teléfono.
- Pendiente de verificar al probar: hacia dónde mira el modelo (ajustar `Ghost.facingOffset` en el prefab), que el EventSystem de Game ahora usa `InputSystemUIInputModule` (se reemplazó el de XR) y que el botón HAZ responde al tacto.
- Faltan de Fase 1/8: bloom/post-proceso y pantalla de escaneo (por ahora solo velo + viñeta en el HUD).

**FASE 3 TERMINADA Y PROBADA EN EL TELÉFONO (2026-12-13): portales salen de pared/piso con conteo de planos correcto, audio 3D se oye bien, el usuario dio el visto bueno. Siguiente: Fase 4 (vidas y combo; esfuerzo normal, no hace falta subirlo).** Detalle de lo construido: Compilado y validado fuera de Unity con Roslyn (editor + variante Android). Pasos del usuario: esperar compilación -> menú **Cazafantasmas > 4 - Preparar Fase 3** -> Play en el editor -> compilar al teléfono.
- Scripts nuevos/cambiados en `Assets/Scripts/`: `GhostSpawner` (reemplaza a `PracticeSpawner`, que se borró), `Portal`, `OffscreenIndicator`; `Ghost` (ahora `Emerge()`, voz 3D en bucle con filtro de agudos cuando está a tu espalda, separación entre fantasmas), `Sfx` (+`GhostLoop`, `PortalOpen`), `ScreenFX` (+`Pulse()` vibración corta y suave vía Android Vibrator), `GameHUD` (las pistas de inicio las da el spawner).
- Herramienta: `Assets/Editor/CazaPhase3Builder.cs` -> menú **4 - Preparar Fase 3** (requiere haber ejecutado el 3). Crea texturas `PortalSwirl/Glow/Hole/Ring/Arrow`, material `PortalAdditive`, prefab `Assets/Prefabs/Portal.prefab` (capas SpriteRenderer + destellos), agrega a la escena Game el objeto HUD/`Flechas` (OffscreenIndicator), HUD/`Depuracion` (texto con planos detectados) y el componente `GhostSpawner` en `GameSystems`; quita el componente roto de `PracticeSpawner`; sube la distancia de sombras de URP de 3 a 7 m. Re-ejecutable. **Ojo:** si se vuelve a ejecutar el menú 3, hay que volver a ejecutar el 4 (el 3 reconstruye HUD y GameSystems).
- Cómo funciona el spawn: `GhostSpawner.SpawnGhost(prefab, Placement.Anywhere/InView/OutOfView)` (la API que usará el WaveManager de la Fase 6; con `practiceMode=false` se apaga el ciclo de práctica). Con planos AR: toma un punto al azar dentro del polígono de un plano (pared a la altura del cuerpo, piso, mesa, techo; 1.7-5.5 m; separado >=1.2 m de otros fantasmas/portales) y abre el portal ahí; el fantasma nace 0.3 m *detrás* de la superficie y sale (el plano de oclusión de la plantilla tapa lo que aún está detrás). Sin planos (o editor sin AR): portal flotando en el aire alrededor del jugador. Ciclo de práctica: escaneo (hasta 8 s o 1 plano), 1er fantasma a la vista, luego 1 + capturados/2 fantasmas (máx 4), 70 % fuera de vista.
- Flechas de borde: apuntan a fantasmas y portales por abrirse que están fuera de pantalla (hasta 4, el más cercano primero); más rápidas/rojas al acercarse; pulso de vibración suave si hay uno a menos de 2.2 m fuera de vista. Texto de depuración arriba a la izquierda dice cuántos planos hay y dónde salió el último portal (`GhostSpawner.showDebug = false` al terminar la Fase 8).
- Sombras/oclusión: ya vienen de la plantilla (prefab `ARFeatheredOcclusionPlane` = OcclusionMaterial + ShadowReceiver); solo hacía falta subir la distancia de sombras.
- Notas técnicas Unity 6000.6: `Object.GetInstanceID()` ahora es **error de compilación** (usar la referencia del objeto o `GetEntityId`). `UnityEditor.dll` y los módulos `UnityEditor.*Module.dll` no se pueden referenciar a la vez en una compilación manual.
- **A probar en el teléfono (no se puede en el editor):** que detecte planos y los portales salgan de paredes/piso/mesa (ver el texto de depuración), que el fantasma emerja tapado por la pared, que la voz 3D se oiga con direccionalidad y suene apagada a tu espalda, que `ScreenFX.Pulse` vibre suave (si falla en silencio se queda sin vibración, no truena), que las flechas no estorben el botón HAZ ni queden cortadas por la muesca.
- Pendiente de Fase 3 que quedó para Fase 7: pantalla de escaneo con barra de progreso (por ahora solo una pista de texto).

**>>> FASE 8 EN CURSO (2026-12-14). PASO 1 PROBADO OK por el usuario (bloom/HDR/menú 12, "todo bien"). VIDAS: ahora 5 corazones (`GameSession.MaxLives = 5`; `GameHUD.LayoutHearts` clona/acomoda los corazones y mueve el icono del escudo en runtime, no hace falta re-ejecutar menús; dificultad algo más fácil, `healOnClear` tras oleadas 2 y 4 sigue activo, se puede apagar si resulta fácil). PASO 1 ESCRITO Y COMPILADO (Roslyn OK editor + Android), FALTA que el usuario lo pruebe.** Nuevo: `Assets/Scripts/PostFX.cs` (estático, se auto-arranca: 60 fps, pantalla siempre encendida, y al cargar la escena Game activa el post-proceso de la cámara AR + Volume global con **Bloom moderado** creado por código; parámetros `PostFX.Intensity 0.7 / Scatter 0.55 / ThresholdHdr 1.0 / ThresholdLdr 0.88`, `PostFX.Enabled=false` lo apaga; no depende de re-ejecutar menús) y menú **Cazafantasmas > 12 - Aplicar pulido (Fase 8)** (`CazaPhase8Builder.cs`: activa **HDR** en `URP-Performant.asset` y deja `showDebug=false` en la escena Game; re-ejecutable). `CazaPhase3Builder` ahora deja `showDebug=false` por defecto. Revisado: máx. fantasmas vivos = 4 + 3 invocados del jefe (<=6, OK). **Pendiente de la Fase 8 (requiere jugar en el teléfono):** ver que el bloom se vea bien y no baje los fps (si los fantasmas no brillan, subir emisión de sus materiales o bajar `ThresholdHdr` a 0.8; si brilla demasiado la cámara, subir el umbral); volúmenes de sonido (todo generado por código en `Sfx`; ajustar al oído); jugar 5-10 partidas para balance de oleadas/jefe y umbrales de `GameRank` (2500/8000; estimación: victoria normal ~9-12k puntos, así que Cazador = llegar a oleada 3-4, Maestro = ganar con combos); build final del APK (Min API 30, IL2CPP, ARM64, versión 1.0.0; recomendado Development Build apagado y Release). Menús actuales: 1-12. <<<**
**>>> FASE 7 CERRADA Y PROBADA EN EL TELÉFONO (2026-12-14): menú, escaneo, tutorial, Results, recorte de pantalla y cuernos del Travieso, todo con visto bueno. SIGUIENTE: FASE 8 (pulido y balance) en OTRA SESIÓN. Esfuerzo normal alcanza (subir a alto solo ante bug raro del teléfono, rendimiento o fallo del APK). Lista sugerida para la Fase 8: ajustar umbrales de `GameRank` (2500/8000) tras varias partidas, bloom/post-proceso moderado, volúmenes de sonidos, dificultad de oleadas/jefe (jugar 5-10 partidas), `GhostSpawner.showDebug = false` (texto de depuración), revisar rendimiento (máx. 6 fantasmas, partículas), y build final del APK (Min API 30, IL2CPP, ARM64). Menús actuales: 1-11 (re-ejecutar el 3 obliga a repetir 4-7 y 9; los menús 8, 10 son del menú principal/Results; 11 es solo un informe). <<<**
**>>> AJUSTES POST-PRUEBA FASE 7 (2026-12-14):** el usuario probó menú y Results en el teléfono: se ven bien, pero **se recortaba lo de abajo** (teléfono más ancho que 16:9: con `matchWidthOrHeight 0.5` la altura del canvas bajaba de 1080) y en el escaneo no se leían las letras chicas de abajo. Arreglo: todos los `CanvasScaler` ahora usan `matchWidthOrHeight = 1` (por altura) en los builders (CazaSceneBuilder, Fase 2, menú 8/10) y el menú 9 lo aplica también al HUD de la escena Game; en la pantalla de escaneo se subieron los textos de abajo y se agrandaron (contador 40, seguridad 34). **El usuario debe re-ejecutar menús 8, 9 y 10** para que tome efecto. Además el usuario notó que **el Travieso no tiene cuernos**: se escribió `Assets/Editor/ModelReport.cs` (menú **11 - Informe de modelos**) que deja en `<proyecto>/ModelReview/` fotos (`1_Spooky_crudos_1a12.png`, `2_Prefabs_del_juego_...png`) y `modelos.txt` con los nodos de malla visibles/ocultos de los 12 Spooky Ghost y los 5 prefabs del juego. Hallazgo previo: los nodos del FBX se llaman `Axe, Devil_Head, Devil_head, Devil_head1, Devil_head2, Flower, Witch_Hat` y el prefab (3) (Travieso) trae 2 nodos desactivados por el propio prefab, así que "conserva los cuernos" no se cumplía; además en las capturas del menú/Results el fantasma 3D (Spooky Ghost (1)) se ve con calavera y tentáculos aunque el builder oculta "hat/axe/devil": hay que revisar con el informe qué nodo es cuál. **INFORME LEÍDO (menú 11 ejecutado): los cuernos `Devil_head1/2` son HIJOS del nodo `Axe`, por eso ocultar "axe" los apagaba; y el prefab (3) los trae apagados.** Corregido en `CazaPhase2Builder.BuildGhostPrefab`: "axe" ahora solo apaga la malla del hacha (no el nodo), la clave `"+devil"` fuerza a mostrar los cuernos (y sus padres) y el cálculo de bounds ignora mallas apagadas; el Travieso se construye con `{"hat","axe","+devil"}`. **FALTA: el usuario debe re-ejecutar el menú 6** (reconstruye Fantasmita/Tímido/Travieso; también aplica Travieso speed 0.18) y probar que el Travieso lleva cuernos (calavera celeste con cuernos blancos). Estado de los modelos: Fantasmita = Spooky (1) sin sombrero/hacha/cuernos (calavera con flor y patas de araña); Tímido = Spooky (2) igual, sin accesorios; Travieso = Spooky (3) CON cuernos; Escudado/Jefe = GhostCharacter_Free (fantasmita rosa) + orbes (en la foto estática los orbes se ven mal porque su tamaño lo ponen los scripts en juego; ya probado OK); fantasma del menú/Results = Spooky (1) sin sombrero (correcto).
**>>> FASE 7 EN CURSO (2026-12-14). PASOS 1 (MENÚ) Y 2 (ESCANEO + TUTORIAL) HECHOS Y PROBADOS EN EL TELÉFONO, visto bueno. PASO 3 (ESCENA RESULTS) ESCRITO Y COMPILADO (Roslyn OK editor + Android), FALTA: ejecutar menú **10 - Crear pantalla de resultados (Fase 7)**, probarla en el editor (abrir `Assets/Scenes/Results.unity` y Play: muestra datos de ejemplo; `ResultsController > Preview Won` alterna victoria/derrota) y luego jugar una partida real en el teléfono. Tras eso la Fase 7 queda cerrada y sigue la Fase 8 (pulido y balance: umbrales de `GameRank`, bloom, volúmenes, `showDebug=false`, APK final). (Notas del paso 3 abajo; texto viejo:) paso 3 = escena Results (rango, récord, Otra vez/Menú; usar `GameRank` y `MenuButton`; agregarla a Build Settings; ojo: `CazaSceneBuilder.BuildAll` [menú 1/3] reescribe Build Settings con solo MainMenu+Game y ya NO recrea el MainMenu si existe). <<<**
- **Menú principal Fase 7 (HECHO, por probar):** `Assets/Editor/CazaPhase7MenuBuilder.cs` genera 9 texturas en `Assets/Art/Textures/Menu*.png` y rehace `MainMenu.unity` (re-ejecutable): canvas de FONDO (Screen Space-Camera: degradado, 2 halos, 2 haces de luz que barren) + fantasma 3D (`Spooky Ghost (1)` sin accesorios, a la derecha, flota; **tocarlo lo hace saltar/girar con "pop"**) + canvas de PRIMER PLANO (viñeta, título "CAZA [AR]" / "FANTASMAS" con degradado animado y brillo, subtítulo, botón JUGAR con aura y triángulo, tarjeta de cristal con **rango + barra de progreso / mejor puntaje / mejor racha** que "cuentan" al entrar, aviso de seguridad, fundido negro). Scripts nuevos: `MenuAmbience` (luciérnagas, siluetas de fantasmas, haz, halo, héroe 3D), `MainMenuController` (entrada animada escalonada, conteo de números, fundido al jugar, Escape = salir, zumbido ambiente suave), `MenuButton` (resorte/rebote + "tic" `Sfx.Click`), `GameRank` (Aprendiz <2500 / Cazador 2500+ / Maestro 8000+, ajustable en Fase 8), `SafeAreaFitter`, `TextGlow`. Todo anclado a `Screen.safeArea`, horizontal 1920x1080.
- **Paso 2: escaneo + tutorial (ESCRITO, por probar).** Menú **Cazafantasmas > 9 - Preparar escaneo y tutorial (Fase 7)** (`CazaPhase7ScanBuilder.cs`; requiere menús 3-8; si se re-ejecuta el 3 repetir 4-7 y 9). Agrega al HUD de la escena Game `Escaneo` y `Tutorial` (antes de `FinPartida`/`Flash`). Genera texturas `ScanCorner/ScanPhone/ScanLine`.
  - `ScanScreen` (pantalla de escaneo): velo, marco con 4 esquinas que laten, línea que barre, teléfono que se mueve de lado a lado, título, consejos rotativos, **barra de progreso** (naranja→cian→verde) con %, contador "Superficies detectadas: N" (con "ping" por cada plano nuevo), aviso de seguridad, cartel "¡LISTO!" (o "¡JUGAMOS IGUAL!" si no hay planos). Lo maneja `GhostSpawner.ScanRoutine()`: `Begin` → `SetProgress(p, planos, ayuda)` → `Finish(found)`. Progreso = 55 % tiempo (mín. 3.5 s con la pantalla) + 45 % área de planos (2.5 m² = completo); termina con ≥1 plano o a los 8 s (3 s en el editor). Sin AR (editor sin planos) hace una barra falsa de 1.6 s. Si `ScanScreen` no está en la escena, queda la pista de texto de antes.
  - `GameTutorial` (solo la 1ª vez: `PlayerPrefs "TutorialDone"`): tarjeta de pasos abajo al centro, avanza **solo cuando el jugador lo hace**: 1 BUSCA AL FANTASMA (hasta verlo en pantalla) → 2 APUNTA LA MIRA (aro dorado late sobre la mira; avanza cuando `CaptureBeam.Target != null`) → 3 MANTÉN EL BOTÓN HAZ (aro + flecha sobre el botón; cambia a "¡ASÍ! NO LO SUELTES" al disparar) → al **primer capturado** "¡MUY BIEN!" y guarda la marca. Si pierde al fantasma retrocede de paso. Botón OMITIR (TapButton) abajo a la izquierda. Si la partida termina sin completarlo, se vuelve a mostrar la próxima vez. `GameTutorial.Active` hace que `WaveManager` no repita su pista del primer portal.
  - Menú principal: nuevo botón secundario **CÓMO JUGAR** (`MainMenuController.PlayWithTutorial`: borra la marca y entra al juego).
  - **A verificar:** que la barra suba y el "LISTO" salga bien, que el contador de superficies sea creíble, que la tarjeta del tutorial no tape la acción ni el botón HAZ, que la flecha/aro del botón coincidan con el botón real (están anclados igual: abajo-derecha, -230/230), y que los pasos avancen de forma natural (ajustar los umbrales de `Find`/`Aim` en `GameTutorial.Update` si se sienten lentos).
- **Paso 3: escena Results (ESCRITO, por probar).** Menú **10** (`CazaPhase7ResultsBuilder.cs`, requiere menú 8) crea `Assets/Scenes/Results.unity` y la agrega a Build Settings (después de MainMenu y Game; `CazaSceneBuilder.BuildAll` ahora conserva escenas extra). Misma ambientación del menú (fondo, haces, halo, fantasma 3D tocable vía `MenuAmbience`; el halo se tiñe verde en victoria / rojo en derrota). `ResultsController` lee `GameSession` (estático) y hace una secuencia: título con golpe ("¡VICTORIA!" + **confeti** / "¡TE ATRAPARON!" + vibración) → puntaje que **cuenta** con tics → insignia RÉCORD ("¡NUEVO RÉCORD!" dorado o "RÉCORD: N") → tarjeta con capturados / mejor racha / **precisión** → tarjeta de **rango** con barra de progreso, el nombre cae como sello y "¡SUBISTE DE RANGO!" si corresponde → botones **OTRA VEZ** (Game) y **MENÚ**. **Tocar la pantalla salta la animación.** Escape/atrás = menú. `GameSession` ganó `PreviousBest` (récord antes de la partida; se fija en `ResetAll`) y `Accuracy01` (`AddBeamTime` lo llama `CaptureBeam`). `GameOverScreen` ahora, tras ~1.1 s, hace fundido a negro y carga `Results` (si la escena no está en Build Settings, usa el panel provisional de antes en Game). El jingle de victoria/derrota ahora suena en Results.
  - **A verificar:** que el flujo Game → Results → Otra vez / Menú funcione en el teléfono (el estado estático de `GameSession` debe sobrevivir al cambio de escena), que los textos grandes no choquen con el fantasma 3D de la derecha, que el puntaje largo (p. ej. 12,345) quepa, y que la precisión tenga sentido (tiempo con el haz sobre un fantasma / tiempo con el haz encendido).
- **A verificar al probar el menú (ya aprobado):** que el fantasma 3D se vea (luz/emisión) y quede a la derecha sin tapar la tarjeta, que los textos con resplandor (TMP underlay) se vean bien, que el botón JUGAR responda al toque y cargue Game con fundido, y el tamaño de la tarjeta en pantallas más anchas (20:9).
**>>> PARA RETOMAR (2026-12-14, histórico): FASE 6 EJECUTADA (menú 7) Y PROBADA EN EL EDITOR (reinicio de partida OK, oleadas OK). El usuario decidió no perder tiempo con rarezas de la simulación XR y pasar a FASE 7 (UI completa: inicio, escaneo con barra, tutorial, resultados con rango/récord, rehacer el menú principal). Pendiente de probar en el teléfono: balance de oleadas/jefe, orbes, carteles. <<<**
- **PARA LA PRÓXIMA SESIÓN (decidido por el usuario 2026-12-14):** tras probar en el teléfono, el usuario dice que todo está bien salvo el Travieso (aún difícil → `speed` bajado a **0.18** en el menú 6; **debe re-ejecutar menú 6**). La Fase 7 se hace en OTRA sesión y el usuario quiere que se **priorice lo VISUAL de la UI** (menú principal rehecho con buena estética, escaneo con barra, tutorial, resultados vistosos), no solo la funcionalidad. Orden: 1) menú principal nuevo, 2) escaneo + tutorial, 3) escena Results (rango, récord, Otra vez/Menú).
- **Ajustes post-prueba Fase 6 (2026-12-14):** Travieso ahora `speed 0.3` (luego 0.18, ver arriba), `lateralSpeed 0.8`, `keepProgress 0.8`, `maxTeleports 1` (en `GhostPrankster` y en `CazaPhase5Builder`; **requiere re-ejecutar menú 6** para que el prefab lo tome; si el usuario no lo ha hecho, recordárselo). `GameHUD.Awake` ahora hace `Time.timeScale = 1` y `GameSession.ResetAll()` (el estado estático sobrevivía a recargar la escena y no dejaba reiniciar). `GhostSpawner.ScanRoutine` limita el escaneo a 3 s en el editor. Al reiniciar en la simulación XR del editor los objetos parecen moverse y no la vista: artefacto de la simulación al recargar la escena, NO se investiga (no ocurre en el teléfono). Un objeto simulado delante a veces tapa al jefe en el editor (plano/entorno simulado).
**FASE 6 (escrita 2026-12-14).** Menú **Cazafantasmas > 7 - Preparar Fase 6** (requiere 3-6; si se re-ejecuta el 3, repetir 4, 5, 6 y 7). Hace: prefab `Assets/Prefabs/Ghost_Jefe.prefab` (Rey Fantasma: modelo GhostCharacter_Free a 0.8, material `GhostJefe.mat`, 5 orbes `OrbMatJefe`, halo rojo), textura `ShieldIcon`, HUD nuevo (`Oleada`, `Cartel`, `Jefe`, `EscudoIcono`, `EscudoAura`, `SuperHaz`), `WaveManager` + `PowerUpManager` en `GameSystems`, `spawner.practiceMode = false`, y `GameOverScreen.titleText`.
- **Scripts nuevos:** `WaveManager` (5 oleadas definidas en `DefaultWaves()`: 1) 3 Fantasmitas; 2) 3 F + 2 Tímidos; 3) 1 F + 2 Tímidos + 2 Traviesos; 4) 2 F + 2 T + 1 Tr + 2 Escudados, x1.2 velocidad, maxAlive 4; 5) Jefe. Cartel "OLEADA N" 2.2 s + cartel "SUPERADA" 2 s = pausa ~4 s; bonus por oleada 300/500/700/1000 sin combo; **cura 1 corazón al superar la 2 y la 4** (`healOnClear`, decisión mía para que el jefe no sea injusto: se apaga en `WaveDef`); `startAtWave` en el Inspector para ir directo al jefe; el escaneo lo hace `GhostSpawner.ScanRoutine()`), `PowerUpManager` + `EctoOrb` (orbes por código; se recogen APUNTANDO la mira 0.3 s, sin botón; duran 9 s y parpadean al final; caída: `Ghost.dropChance` Fantasmita 0.15 / Tímido 0.18 / Travieso 0.25 / Escudado 0.35 / jefe 0 + garantizado cada 6 capturas; el tipo se elige según necesidad: más Escudo si te queda 1 vida, más Flash con 3+ fantasmas), `GhostBoss`, `Fx` (explosiones de partículas compartidas).
- **Power-ups:** Flash = aturde 4 s a los fantasmas EN PANTALLA (`Ghost.Stun`: no avanzan ni atacan, cancela el aviso de ataque, los muy cerca retroceden hasta `windupDistance + 1.2`); Escudo = `GameSession.ShieldCharges` absorbe 1 golpe (`HitPlayer()` ahora devuelve bool; icono + borde celeste en HUD); Super haz = 8 s, `beamPower` x2 y sin gastar energía (`CaptureBeam.SetSuper`, haz dorado/magenta más ancho).
- **Jefe (`GhostBoss`, usa `ICaptureGate`):** 3 fases con aro propio que NO se vacía (es su vida; 8 s + 8 s + 9 s de haz a poder 1 = 25 s). F1 escudo de 5 orbes (`GhostShielded` ahora tiene `SetShield(bool)`), se queda a 3.1 m. F2 sin escudo, invoca 2 fantasmitas por portales cada 4.5 s (máx 3 vivos). F3 furia: se infla x1.2, avanza a 0.55 m/s sin que el haz lo frene, aviso de ataque 1.5 s; si te golpea (`Ghost.survivesHit`) te quita un corazón, NO desaparece: se echa atrás a 3.6 m y vuelve. Cada cambio de fase: rugido, flash, intocable ~1 s, suelta un orbe; al pasar a F3 se traga a los fantasmitas (`Ghost.VanishAll(except)` + `GhostSpawner.CancelPending()`). Al caer: todo se desvanece, confeti, `GameSession.Win()`, pantalla "¡VICTORIA!" (`GameSession.Won`).
- **Otros cambios:** `Ghost` (+`speedScale`, `dropChance`, `stunResist`, `pushable`, `survivesHit`, `retreatDistance`, `portalScale`, evento estático `GhostCaptured`, estado `Lunging`), `GhostSpawner.SpawnGhost(prefab, placement, onSpawned)`, `Sfx` (+Chime, OrbSpawn, FlashBang, ShieldUp, ShieldBreak, PowerUp, WaveStart, WaveClear, Victory, Roar), menú 6 refactorizado (helpers `BuildOrbs`, `Recolor`, `DisableDemoComponents` internos; ahora también fija `dropChance`).
- **Probar en el editor:** Game view 1920x1080, espacio = haz, teclas **1/2/3 = soltar orbe Flash/Escudo/Super haz**, `WaveManager.startAtWave = 5` para ir al jefe. **A verificar en el teléfono:** que el jefe emerja bien del portal ancho (1.7x), que sus orbes se puedan esquivar, el ritmo/dificultad de cada oleada y del jefe (F3 puede ser dura: ajustar `enragedSpeed`, `phaseSeconds`, `holdDistance`), que los orbes de ectoplasma se recojan cómodo apuntando, que el cartel y la barra del jefe no tapen la acción.
**>>> PARA RETOMAR (2026-12-14, histórico): Fase 5 en curso. TÍMIDO TERMINADO Y PROBADO (menú 6 ejecutado, visto bueno del usuario). SIGUIENTE: fantasma TRAVIESO (zigzag rápido ~1.2 m/s + teletransporte con "puf" si le apuntas mucho rato; captura 2 s, 250 pts; agregar `GhostPrankster` + prefab en el MISMO menú 6 y una entrada en `practiceTypes`), luego ESCUDADO (orbes giratorios, usa el modelo `GhostCharacter_Free` escalado, apuntar en el hueco). Un tipo por vez, probando cada uno. Esfuerzo normal; subir a alto antes de la Fase 6. <<<**
**TRAVIESO ESCRITO (2026-12-14), FALTA EJECUTAR MENÚ 6 DE NUEVO Y PROBAR:** `GhostPrankster` (zigzag lateral 1.1 m/s sumado a speed 0.5, el haz NO lo frena [`Ghost.ignoreBeamHold`], tras 0.8 s de haz acumulado hace "puf" y se teletransporta 45-100° a otro lado conservando 50 % del aro; `Ghost` ganó `extraVelocity`, `Untargetable`, `IsBeamed`, `Teleport()`, `ScaleCapture()`, `Puff()`). Modelo `Spooky Ghost (3)`, rosa, captura 2 s, 250 pts, desde la 5ª captura. El menú 6 ahora construye Tímido + Travieso. Falta: Escudado.
**>>> PARA RETOMAR (2026-12-14): FASE 5 TERMINADA Y PROBADA (Tímido, Travieso, Escudado; menú 6 ejecutado, visto bueno). SIGUIENTE: FASE 6 (WaveManager de 5 oleadas con banner "OLEADA N" y pausa de 4 s, 3 power-ups [Flash, Escudo, Super haz] vía orbes de ectoplasma, y JEFE de 3 fases: escudo orbital -> invoca fantasmitas -> se enfurece; reutilizar `GhostSpawner.SpawnGhost`, `IBeamBlocker` y `GhostCharacter_Free` escalado con brillo rojo). El WaveManager reemplaza el ciclo `practiceMode` del spawner (ponerlo en false). RECOMENDAR AL USUARIO SUBIR EL ESFUERZO (effort alto/xhigh) ANTES DE EMPEZAR. Menús actuales: 1-6 (re-ejecutar el 3 obliga a repetir 4, 5 y 6). <<<**
**ESCUDADO + AJUSTES (HECHO Y PROBADO).** El menú 6 ahora: (a) reconstruye Fantasmita/Tímido/Travieso SIN sombrero ni hacha (se esconden los nodos `Witch_Hat`, `Axe`; el Travieso conserva los cuernos `Devil_head`); (b) crea `Ghost_Escudado.prefab` (modelo `GhostCharacter_Free/Prefabs/Ghost` a 0.33, material rojo `Assets/Art/Materials/GhostEscudado.mat`, 3 orbes con estela + `GhostShielded`; se desactivan su `GhostScript` de demo y `CharacterController`); captura 2.2 s, 300 pts, desde la 7ª captura; (c) distancias del spawner minDistance 2.4 / max 6.5 / preferida 3.8. Mecánica: `IBeamBlocker` (interfaz) en `Ghost.Blocker`; `CaptureBeam.FindTarget` descarta al fantasma si un orbe cruza la mira (`BlockedBy`, `BlockedPoint`; el haz se dibuja hasta el orbe con chispas y "tin"); los orbes giran en un anillo horizontal que sube y baja: se puede apuntar por encima/debajo o esperar el hueco. `Ghost` ahora tiñe usando `_MainColor` (materiales Shader Graph) o `_BaseColor`. Con esto termina la Fase 5 tras probarlo.
**TRAVIESO PROBADO, visto bueno (2026-12-14).** Ajuste pedido: haz con más energía (8 s de uso, recarga 2.5 s; el menú 6 lo aplica a la escena). Observación: en un cuarto chico se pierde rápido (los fantasmas aparecen/atacan cerca); si sigue pasando, ajustar `minDistance` del spawner o dar más margen de aviso. Falta solo el Escudado.
**FASE 5 EN CURSO: TÍMIDO (HECHO).** Menú **Cazafantasmas > 6 - Preparar Fase 5** (crea `Assets/Prefabs/Ghost_Timido.prefab` con modelo `Spooky Ghost (2)` + `GhostShy`, y lo agrega a `GhostSpawner.practiceTypes`; cada tipo nuevo se agregará en este mismo menú). `Ghost` ganó ganchos para tipos: `speedMultiplier`, `typeTint/typeTintStrength`, `bodyScale`, `shiver`, `voicePitchRange`. `GhostShy`: congelado (tiembla, se aplasta) mientras esté en pantalla; 0.9 m/s cuando no lo miras. Sale desde la 3ª captura. Falta: Travieso, Escudado.
**FASE 4 TERMINADA Y PROBADA (2026-12-14): menú 5 ejecutado, el usuario probó y dio visto bueno. Se corrigió que el haz detiene al fantasma y frena su cuenta de ataque (`Ghost.holdSlowdown` 0.3). Siguiente: Fase 5 (Tímido, Travieso, Escudado, uno por vez).** Detalle: Menú **Cazafantasmas > 5 - Preparar Fase 4** (requiere 3 y 4; si se re-ejecuta el 3, repetir 4 y 5).
- `GameSession`: vidas (3), combo (ventana 4 s, multiplicador máx x5, `AddCapture` devuelve los puntos reales), `HitPlayer()`, `IsOver`, eventos `PlayerHit`/`GameOver`, guarda `BestScore` y `BestCombo`.
- `Ghost`: ya no se detiene a `stopDistance` (se quitó). A `windupDistance` (~1.3-1.6 m) entra en *Attacking*: se tiñe de rojo, se infla, suena sirena y vibra; tiene `windupTime` 0.9 s para ser capturado; si no, se lanza (0.15 s) y quita un corazón (flash rojo, vibración fuerte, golpe sonoro, explosión roja). `IsCaptured` ahora también cubre fantasmas explotados. `Ghost.VanishAll()` los elimina al terminar. Sonido de captura sube de tono con el combo; texto flotante muestra `+puntos  xN`.
- `GameHUD`: corazones (el último late), medidor de combo con barra de tiempo ("¡Encadena otra!" con x1). `GameOverScreen` (derrota provisional: puntaje, capturados, mejor racha, récord, botones OTRA VEZ / MENÚ) y `TapButton` (botón por toque leyendo Input System, mismo motivo que `HoldButton`). `CaptureBeam` deja de disparar con `IsOver`; `GhostSpawner` no crea más fantasmas con `IsOver`.
- Ritmo: `maxAlive` 3, hueco entre apariciones 4-7 s, objetivo = 1 + capturados/3. Todo se ajusta al probar. Sin `Sfx` de archivo: `Hit`, `Warn`, `GameOver` generados por código.
- Pendiente de verificar en el teléfono: que el tinte rojo se vea (solo funciona si el shader del fantasma tiene `_BaseColor`), que los botones de la derrota respondan al tacto, que el aviso de 0.9 s dé tiempo justo.

**SIGUIENTE tras probar Fase 3 (histórico):** ajustar (distancias, velocidad de aparición, volumen de voz) y pasar a Fase 4 (vidas y combo; los fantasmas ya llegan hasta `stopDistance` y esperan).

---


Base detectada: Unity 6 (6000.6.4f1), plantilla Mobile AR, URP, AR Foundation 6.6.2 + ARCore 6.6.2, **Input System nuevo** (no usar `Input.GetKey`/`Input.touches` viejos). Teléfono: Android, depuración USB ya sabida.

Sin tests ni burocracia, pero con **diseño pensado**: cada mecánica abajo está para que el juego enganche en sesiones de 3-5 minutos.

---

## 1. Diseño del juego

### 1.1 Fantasía y tono
Sos un cazafantasmas con un "Haz de captura". El cuarto real está embrujado. Tono **spooky-divertido** (no terror): fantasmas con cara y personalidad, colores neón sobre una cámara oscurecida.

### 1.2 Mecánica central: el Haz de captura
- Un **botón grande** abajo a la derecha (pulgar). Mientras lo mantenés apretado sale un haz desde el centro de la pantalla.
- Si la **mira** (centro) está sobre un fantasma, se llena su barra de captura (un aro alrededor de él). Si lo soltás o se escapa de la mira, la barra se vacía despacio.
- Barra llena = **captura**: el fantasma se estira y es succionado hacia el aparato, con partículas, sonido que sube de tono, vibración, números de puntaje flotando.
- **Energía del haz**: se gasta al usarlo y se recarga al soltar. Si se agota hay un sobrecalentamiento corto. Esto obliga a decidir (no mantener apretado todo el tiempo) y da tensión.
- Por qué engancha: es una acción **continua** (apuntar + mantener) en vez de tocar-tocar-tocar, y los fantasmas **reaccionan** al haz.

### 1.3 Los fantasmas tienen comportamiento propio (esto es lo que hace divertido el juego)
| Tipo | Comportamiento | Qué te obliga a hacer |
|---|---|---|
| **Fantasmita** (básico) | Flota hacia vos lento, se balancea | Tutorial, relleno, puntos fáciles |
| **Tímido** | Se **congela si lo mirás** y avanza rápido cuando mirás a otro lado | Girar a toda velocidad, vigilar tu espalda (tensión pura) |
| **Travieso** | Zigzag rápido, **teletransporta** con un puf cuando le apuntás mucho rato | Seguirlo con el pulso firme, anticipar |
| **Escudado** (oleada 4) | Orbes giratorios lo protegen, hay que apuntar en el hueco | Apuntar con precisión |
| **Jefe** | 3 fases: escudo orbital -> invoca fantasmitas -> se enfurece y se acerca | Pico de la partida |

Todos tienen **ojos y cara** (con una esfera/cápsula translúcida y 2 ojos emisivos ya queda carismático) y un sonido propio.

### 1.4 Lo que hace que se sienta AR (no un juego de pantalla pegada a una cámara)
- **Portales**: los fantasmas salen de portales que aparecen en **planos detectados** (pared, piso, mesa). Si no hay planos, caen al azar alrededor. Es lo más "wow" del cuarto real.
- **Sombras en el suelo** y **oclusión por planos** (la plantilla ya trae `ShadowReceiver` y `OcclusionMaterial`): el fantasma se esconde detrás de la mesa o sombrea el piso.
- **Audio espacial 3D**: oís al fantasma antes de verlo.
- **Flechas en los bordes de la pantalla** que apuntan al fantasma más cercano fuera de cuadro + vibración suave cuando está cerca. Imprescindible: en AR el jugador no ve lo que está detrás.
- **Ambiente oscuro**: un velo semitransparente azul/violeta con viñeta sobre la cámara y fantasmas emisivos/brillantes. Con bloom los fantasmas resaltan en cualquier cuarto.

### 1.5 Presión y progresión (para que no sea aburrido ni injusto)
- **5 corazones** (antes 3, cambiado en Fase 8). Si un fantasma te alcanza: vibración, pantalla roja, el fantasma explota y pierde 1 corazón. Los fantasmas no te empujan ni bloquean: es seguro de jugar.
- **Combo**: capturas encadenadas en menos de 4 s multiplican el puntaje (x2, x3, x4...) con un medidor visible. El sonido sube de tono con el combo.
- **Cofres de ectoplasma**: algunos fantasmas sueltan un orbe flotante; apuntarlo lo recoge. Solo 3 power-ups:
  - **Flash**: aturde a todos los fantasmas en pantalla.
  - **Escudo**: absorbe 1 golpe.
  - **Super haz**: captura más rápido por 8 s.
- **5 oleadas** con banner "OLEADA 3" y pausa de 4 s para respirar:
  1. 3 Fantasmitas (aprende mirar y apuntar).
  2. Fantasmitas + 1-2 Tímidos.
  3. Travieso + Tímidos.
  4. Mezcla + Escudados, más rápido.
  5. **Jefe**.
- **Curva suave**: la oleada 1 es casi imposible de perder; la dificultad sube gradual.

### 1.6 Pantallas y reenganche
- **Inicio**: título, mejor puntaje, "Jugar". Primero "Mové el teléfono despacio para escanear el cuarto" con barra de progreso hasta detectar al menos un plano (o 5 s).
- **Tutorial integrado**: la oleada 1 muestra mensajes cortos ("Mantené el botón apuntando al fantasma").
- **Fin**: victoria/derrota, puntaje, **mejor combo**, fantasmas capturados, precisión, **rango** (Aprendiz / Cazador / Maestro) y **récord guardado** localmente (`PlayerPrefs`). Botón "Otra vez" inmediato. El deseo de superar el récord es el gancho.
- **Aviso de seguridad** al inicio: "Cuidado con el entorno mientras jugás".

### 1.7 Pulido ("juice") imprescindible
Es lo que hace que se vea vistoso con poco trabajo: partículas al capturar/spawnear/golpear, screen shake corto, números flotantes, flash blanco al capturar, vibración (`Handheld.Vibrate()`), sonido con variación de tono, animación de aparecer (escala con rebote) y de morir, fantasmas con brillo emisivo + bloom, viñeta oscura.

---

## 2. Arquitectura técnica (pocos scripts, simples)

Scripts en `Assets/Scripts/`:
- `GameManager`: estados (Menu, Escaneo, Jugando, Fin), vidas, puntaje, combo, récord.
- `WaveManager`: oleadas por corrutina; define qué y cuántos fantasmas.
- `GhostSpawner`: elige posiciones (planos si hay, si no radio 1.5-4 m, altura 0.3-2 m, mínimo 1.2 m del jugador); abre el portal y spawnea.
- `Ghost` (base) + `GhostShy`, `GhostPrankster`, `GhostShielded`, `GhostBoss`: vida/barra de captura, movimiento, reacción al haz.
- `CaptureBeam`: botón mantenido, raycast desde la cámara, energía/sobrecalentamiento, llena la barra del fantasma al que apunta.
- `PlayerHealth`: corazones, daño, feedback de golpe.
- `OffscreenIndicator`: flechas en el borde de pantalla.
- `PowerUp`, `FloatingText`, `ScreenFX` (shake/flash/vibración), `AudioManager` simple.
- `UIManager`: HUD, banners, pantallas.

Límites de rendimiento: máx. **6 fantasmas** a la vez, partículas livianas, `ObjectPool` solo si se nota lag.

---

## 3. Fases de trabajo (cada una termina con una **prueba en el teléfono**)

### Fase 0 - Preparación manual (guiada paso a paso)
Android Build Support, Build Profile Android, Player Settings (API 24, IL2CPP, ARM64, package name), ARCore activo, **prueba de humo** con la escena de ejemplo, y conseguir modelos/sonidos.
**Listo cuando**: la app abre la cámara en el teléfono y detecta planos.

### Fase 1 - Escena base y mira
Limpiar la plantilla, dejar AR Session + XR Origin, mira central, velo oscuro/viñeta, pantalla de escaneo.
**Listo cuando**: ves la mira y el cuarto con ambiente oscuro.

### Fase 2 - Fantasmita y Haz de captura (el "núcleo divertido")
Un fantasma, el haz con botón, barra de captura, energía, captura con efecto de succión, puntaje flotante.
**Listo cuando**: cazar un fantasma ya es satisfactorio por sí solo. **Si esto no divierte, se ajusta aquí antes de seguir.**

### Fase 3 - Spawn, portales y localización
Portales en planos, spawn alrededor, flechas de borde, audio 3D, sombras/oclusión.
**Listo cuando**: buscar fantasmas girando por el cuarto es entretenido.

### Fase 4 - Presión: vidas y combo
Fantasmas que atacan, corazones, feedback de golpe, combo con medidor.
**Listo cuando**: se siente tensión y recompensa.

### Fase 5 - Variedad: Tímido, Travieso, Escudado
Un tipo por vez, probando cada uno.
**Listo cuando**: cada tipo obliga a jugar distinto.

### Fase 6 - Oleadas, power-ups y jefe
WaveManager de 5 oleadas, banners, pausas, 3 power-ups, jefe de 3 fases.
**Listo cuando**: se puede jugar la partida entera.

### Fase 7 - UI completa y flujo
Inicio, escaneo, tutorial, HUD, fin con rango y récord, "Otra vez".
**Listo cuando**: un amigo puede jugar sin explicarle nada.

### Fase 8 - Pulido y balance
Juice, volúmenes, dificultad (jugar 5-10 partidas y ajustar), build final (APK).

---

## 4. Valores iniciales de balance (se ajustan probando)
- Captura de Fantasmita: 1.2 s de haz continuo. Tímido: 1.5 s. Travieso: 2 s. Jefe: ~25 s totales en 3 fases.
- Energía del haz: dura 5 s, recarga en 3 s, sobrecalentamiento 1.5 s.
- Velocidades: Fantasmita 0.3 m/s, Tímido 0.9 m/s (solo si no lo mirás), Travieso 1.2 m/s.
- Combo: ventana 4 s. Puntos base 100 / 150 / 250 / jefe 2000, por el multiplicador.
- Aparición mínima a 1.2 m del jugador; llegan a "tocarte" a 0.5 m.

## 5. Riesgos y cómo los evitamos
- **Planos no detectados** (cuarto liso/oscuro): fallback de spawn aleatorio y pantalla de escaneo con tiempo límite.
- **Jugar con poca luz** hace fallar el tracking: aviso en el inicio.
- **Mareo/choques**: aviso de seguridad, fantasmas lentos al principio, nunca te "empujan".
- **Input System nuevo**: usar botones de UI para el haz, no la API de Input antigua.
- **Materiales rosados (URP)**: convertir con Render Pipeline Converter.
- **Rendimiento**: pocos fantasmas, bloom moderado, partículas pequeñas.

## 6. Fuera de alcance
Tests, plan formal, multijugador, cuentas, tienda, nube, integración con otras apps. Linterna y modos extra solo si sobra tiempo al final.
