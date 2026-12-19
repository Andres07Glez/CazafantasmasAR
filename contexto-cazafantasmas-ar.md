# Contexto: Cazafantasmas AR (Proyecto 1, se hace primero)

> Este archivo es el contexto para que Claude, más adelante, arme un plan breve y empiece a trabajar. No es un plan todavía.

## 1. Situación del proyecto

- Entrega para la materia **Desarrollo de Videojuegos** (universidad, 9° semestre).
- Requisito de la materia: juego en **Unity** con **realidad aumentada** (cámara del teléfono, el modelo/objeto aparece en el mundo real).
- Es un proyecto **rápido e informal**: sin plan de desarrollo formal, **sin tests**, sin extras. Hacer lo mínimo que se vea bien y funcione.
- El usuario quiere ser creativo y que el juego sea vistoso y enganche.
- Decisión tomada: se harán 2 proyectos. **Este va primero**; el siguiente es Tower Defense AR (ver `contexto-tower-defense-ar.md`). Si este queda bien, se hace el otro y se reutiliza lo aprendido.
- Descartado: integrar o promocionar la app de dados del usuario (es una app normal sin AR). **No incluir nada relacionado con ella.**

## 2. Concepto

Los fantasmas aparecen por la habitación del jugador, vistos a través de la cámara del teléfono. El jugador gira buscándolos, apunta con una mira al centro de la pantalla y los caza. Se juega con el espacio real: el cuarto es el escenario.

### Bucle de juego (una partida)
1. Pantalla de inicio -> "Jugar". Se abre la cámara y se detecta el entorno unos segundos.
2. Los fantasmas aparecen alrededor del jugador (distancia y altura variables; algunos flotan, otros cerca del suelo o de planos detectados).
3. El jugador los busca girando y apunta con la mira central.
4. Al mantener un fantasma en la mira (o al tocar/disparar) lo captura o le hace daño. Efecto de sonido y partículas.
5. Se suceden oleadas; al final aparece un **jefe fantasma** más grande y resistente.
6. Pantalla de victoria/derrota con puntaje.

### Ideas de "sabor" (opcionales, solo si sobra tiempo)
- Linterna: el fantasma solo es dañable cuando lo ilumina el cono de luz.
- Audio espacial: se oye al fantasma antes de verlo.
- Fantasmas que se esconden tras planos detectados (mesa, pared) o se acercan al jugador.
- Vida del jugador que baja si los fantasmas llegan a tocarlo.

## 3. Alcance mínimo (MVP)

Dentro:
- Detección de entorno con AR Foundation y cámara AR.
- Spawn de fantasmas 3D alrededor del jugador.
- Mira central + raycast desde la cámara para golpear/capturar.
- 2 o 3 tipos de fantasma + 1 jefe.
- 3 oleadas.
- UI mínima: menú, puntaje, vida/tiempo, pantalla final.
- Sonido básico y partículas simples.

Fuera (no hacer):
- Tests, plan formal, guardado en nube, multijugador, cuentas, tienda, monetización.
- Cualquier integración con otras apps.

## 4. Stack técnico

- **Unity** (2022.3 LTS o Unity 6; confirmar cuál tiene instalado el usuario).
- Plantilla recomendada de Unity Hub: **Mobile AR** (viene preconfigurada).
- Paquetes: **AR Foundation**, **Google ARCore XR Plugin** (Android) o **Apple ARKit XR Plugin** (iOS).
- **XR Plug-in Management -> pestaña Android -> activar ARCore.**
- Player Settings (Android): Minimum API Level 24 o superior, **IL2CPP + ARM64**; quitar Vulkan si da problemas.
- Escena: **AR Session** + **XR Origin (AR Camera)**. Componentes según se necesite: `AR Plane Manager`, `AR Raycast Manager`.
- No se necesita ningún plugin/conector extra de Unity ni el MCP de Unity para hacer AR. Vuforia no hace falta.
- Probar en un teléfono real con depuración USB (Build and Run). Verificar que el teléfono esté en la lista de dispositivos compatibles con ARCore.

## 5. Notas de implementación (puntos clave)

- Mira = punto central de la pantalla. Disparo/captura = `Physics.Raycast` desde la cámara AR hacia adelante contra colliders de los fantasmas.
- Spawn: posiciones aleatorias en un radio alrededor de la cámara (p. ej. 1.5 a 4 m), alturas variables; opcionalmente usando planos detectados para algunos.
- Los fantasmas se mueven hacia el jugador o flotan en el lugar; mantener la lógica simple (un script por tipo de enemigo, oleadas con corrutina).
- Modelos: usar assets gratuitos (Asset Store, Sketchfab, Kenney, Mixamo). Un fantasma simple con material translúcido y partículas basta.
- Rendimiento: pocos fantasmas a la vez, partículas ligeras.
- Oclusión con profundidad (Depth API) es opcional y depende del dispositivo; no depender de ella.

## 6. Datos pendientes (preguntar al usuario antes de empezar)

- ¿Teléfono **Android o iPhone**? (cambia la compilación; iOS requiere Mac).
- ¿Versión de Unity instalada?
- ¿Tiene ya modelos/assets o se buscan gratis?
- ¿Fecha de entrega?
- ¿Carpeta donde crear el proyecto Unity?

## 7. Qué debe hacer Claude cuando se retome

1. Preguntar los datos pendientes de la sección 6.
2. Proponer un orden de trabajo **corto** (checklist, no un plan formal): escena AR base -> mira y raycast -> spawn y fantasma -> oleadas y jefe -> UI y sonido.
3. Escribir los scripts C# directamente, pequeños y comentados, sin tests.
4. Mantener el alcance del MVP; no añadir extras sin que el usuario lo pida.
