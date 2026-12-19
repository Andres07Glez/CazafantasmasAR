# Contexto: Tower Defense AR (Proyecto 2, se hace después)

> Este archivo es el contexto para que Claude, más adelante, arme un plan breve y empiece a trabajar. No es un plan todavía.

## 1. Situación del proyecto

- Entrega para la materia **Desarrollo de Videojuegos** (universidad, 9° semestre).
- Requisito de la materia: juego en **Unity** con **realidad aumentada** (cámara del teléfono, el modelo/objeto aparece en el mundo real).
- Proyecto **rápido e informal**: sin plan de desarrollo formal, **sin tests**, sin extras.
- Decisión tomada: se harán 2 proyectos. Primero **Cazafantasmas AR** (ver `contexto-cazafantasmas-ar.md`); este se hará **después y dependerá de cómo salga el primero**. Reutilizar la base AR (escena, configuración, scripts de raycast) del proyecto 1.
- Descartado: integrar o promocionar la app de dados del usuario. **No incluir nada relacionado con ella.** Tampoco usar dados como mecánica (esa variante "Dice Defense" se descartó).

## 2. Concepto

Un mini-tablero 3D (castillo + camino) aparece sobre una superficie real, normalmente una mesa. Llegan oleadas de enemigos por el camino y el jugador coloca torres tocando casillas para defender el castillo. El jugador puede caminar alrededor del tablero y verlo desde distintos ángulos.

### Bucle de juego
1. Pantalla de inicio -> "Jugar". Se detecta el plano (mesa) con la cámara.
2. El jugador toca la superficie para **colocar el tablero**.
3. Empieza una oleada: los enemigos siguen el camino hacia el castillo.
4. El jugador gasta monedas para colocar torres tocando casillas libres del tablero. Matar enemigos da monedas.
5. Si el castillo se queda sin vida, pierde; si sobrevive 3 a 5 oleadas y derrota al jefe, gana.
6. Pantalla final con puntaje.

### Tema sugerido (opcional, sin costo extra)
Casa embrujada: enemigos fantasma o monstruos pequeños, torres como trampas/linternas. Da identidad y puede reutilizar assets del proyecto 1.

## 3. Alcance mínimo (MVP)

Dentro:
- Detección de plano y colocación del tablero con un toque (AR Plane Manager + AR Raycast Manager).
- Camino con **waypoints fijos** (no NavMesh; es más simple en AR).
- 3 tipos de torre (p. ej. básica, rápida, de área) y 3 de enemigo + 1 jefe.
- 3 a 5 oleadas.
- Economía simple: monedas por enemigo derrotado.
- UI mínima: monedas, vida del castillo, oleada actual, menú y pantalla final.
- Sonido básico.

Fuera (no hacer):
- Tests, plan formal, mejoras de torres complejas, árboles de habilidades, guardado en nube, multijugador, cuentas, tienda.
- Cualquier integración con otras apps.

## 4. Stack técnico

(Igual que el proyecto 1; ya debería estar resuelto allí.)

- **Unity** (2022.3 LTS o Unity 6), plantilla **Mobile AR**.
- Paquetes: **AR Foundation**, **ARCore XR Plugin** (Android) o **ARKit XR Plugin** (iOS).
- XR Plug-in Management -> activar ARCore en la pestaña Android.
- Player Settings (Android): API mínima 24+, IL2CPP + ARM64.
- Escena: AR Session, XR Origin (AR Camera), AR Plane Manager, AR Raycast Manager.
- No hace falta ningún plugin/conector extra ni el MCP de Unity. Vuforia no hace falta.

## 5. Notas de implementación (puntos clave)

- Colocar el tablero: raycast desde el toque en pantalla contra los planos detectados (`TrackableType.PlaneWithinPolygon`) y instanciar el prefab del tablero en esa pose. Permitir mover o recolocar es opcional.
- Escala: el tablero debe medir unos 40 a 60 cm para que quepa en una mesa; ajustar el prefab, no el mundo.
- Camino: array de `Transform` como waypoints hijos del tablero; los enemigos avanzan de uno a otro. Todo es hijo del tablero para que se mueva y escale junto con él.
- Casillas de torre: puntos fijos o una cuadrícula de colliders en el tablero. Tocar una casilla libre + monedas suficientes = instanciar la torre.
- Torres: script que busca el enemigo más cercano en rango (`Physics.OverlapSphere`) y dispara cada cierto tiempo. Proyectiles simples.
- Oleadas: corrutina que instancia N enemigos con un intervalo y pasa a la siguiente cuando se limpia la actual.
- Mantener pocos enemigos simultáneos y partículas ligeras.

## 6. Datos pendientes (preguntar al usuario antes de empezar)

- Resultado del proyecto 1: ¿qué se aprendió o qué se puede reutilizar?
- ¿Teléfono **Android o iPhone**? (si ya se respondió en el proyecto 1, reusar la respuesta).
- ¿Tema visual: casa embrujada u otro?
- ¿Tiene modelos/assets o se buscan gratis?
- ¿Fecha de entrega?

## 7. Qué debe hacer Claude cuando se retome

1. Revisar con el usuario qué quedó del proyecto 1 y reutilizar su base AR.
2. Proponer un orden de trabajo **corto** (checklist, no un plan formal): colocar tablero -> camino y enemigos -> torres y economía -> oleadas y jefe -> UI y sonido.
3. Escribir los scripts C# directamente, pequeños y comentados, sin tests.
4. Mantener el alcance del MVP; no añadir extras sin que el usuario lo pida.
