# Brush Heroes

Aplicación móvil gamificada para fomentar la adherencia a la higiene oral en niños de 10–12 años. Combina realidad aumentada (RA) en el rostro con dos minijuegos 2D complementarios — cepillado interactivo e hilo dental — y un sistema de progreso persistente que mantiene racha diaria, puntaje histórico y desempeño por técnica.

Trabajo de grado — Pontificia Universidad Javeriana, Facultad de Ingeniería, programa de Ingeniería de Sistemas.

---

## Tabla de contenidos

- [Descripción](#descripción)
- [Arquitectura](#arquitectura)
- [Minijuegos](#minijuegos)
- [Sistema de progreso](#sistema-de-progreso)
- [Requisitos](#requisitos)
- [Estructura del repositorio](#estructura-del-repositorio)
- [Compilación y ejecución](#compilación-y-ejecución)
- [Pruebas](#pruebas)
- [Convenciones de código](#convenciones-de-código)
- [Licencia](#licencia)

---

## Descripción

Brush Heroes presenta tres minijuegos accesibles desde un menú central tipo "Duolingo": cada técnica de higiene oral (cepillado guiado por RA, cepillado de zonas y dorso lingual, y uso de hilo dental) ofrece su propia mecánica de juego. Las sesiones se guardan localmente y alimentan una pantalla de historial por minijuego con métricas de racha, total acumulado, promedio, mejor puntaje y rating compuesto.

El alcance del proyecto incluye:

- Detección facial en tiempo real con AR Foundation + ARCore.
- Subdivisión anatómica de la cavidad oral en 11 zonas con secuencia guiada.
- Penalización por pérdida de trackeo (pausa automática + recuperación de estado).
- Persistencia local en `Application.persistentDataPath/playerData.json`.
- Documentación académica asociada y protocolo de evaluación con odontopediatras.

## Arquitectura

```
┌──────────────────────────────────────────────────────────┐
│                      MenuScene                           │
│  · Hero panel (racha, puntaje, mensaje contextual)       │
│  · 3 cards de minijuego (chip de estado + botones)       │
│  · HistoryPanel (overlay con métricas y lista)           │
│  · MenuAudioManager (soundtrack en loop)                 │
└──────────────────────────────────────────────────────────┘
            │
            ├─► ARGame.unity            (BrushHeroes.ARGame)
            ├─► BrushingGame.unity      (BrushHeroes.BrushingGames)
            └─► Game.unity              (BrushHeroes.DentalFlossGame)
                              │
                              ▼
            ┌──────────────────────────────────────────────┐
            │  PlayerDataManager  (BrushHeroes.PlayerData) │
            │  · Singleton, JSON + PlayerPrefs             │
            │  · RecordSession(tipo, puntaje, duración…)   │
            │  · Evento OnDataChanged                      │
            └──────────────────────────────────────────────┘
```

El proyecto se organiza en **assembly definitions** independientes para asegurar tiempos de compilación rápidos y dependencias explícitas:

| Asmdef                          | Responsabilidad                                                |
| ------------------------------- | -------------------------------------------------------------- |
| `BrushHeroes.Core`              | MenuManager, navegación de escenas, scripts compartidos        |
| `BrushHeroes.PlayerData`        | Persistencia, API `RecordSession`, POCOs                       |
| `BrushHeroes.ARGame`            | Minijuego de cepillado en RA, ARFaceManager                    |
| `BrushHeroes.BrushingGames`     | Cepillado interactivo por zonas + dorso lingual                |
| `BrushHeroes.DentalFlossGame`   | Minijuego de hilo dental                                       |

## Minijuegos

### Cepillado AR (`ARGame`)

Detecta el rostro del jugador con la cámara frontal y proyecta bacterias sobre 11 zonas anatómicas (caras vestibulares y linguales, superficies oclusales y dorso lingual). El jugador limpia cada zona en una secuencia guiada de ~18 s por zona con animación de instrucción.

- `SessionManager`: ciclo de vida de sesión (eventos `OnSessionStarted`, `OnZoneComplete`, `OnSessionEnded`).
- `MouthZoneManager`: mapeo de zonas a 20 puntos de referencia en el `FacePrefab`.
- `BacteriaSpawner`: spawneo localizado por zona activa con ventana temporal.
- `VirtualBrushController`: detección de colisión en plano de cámara (`Vector3.ProjectOnPlane`).
- Pausa automática ante pérdida de trackeo y restauración de estado de bacterias.

### Cepillado interactivo (`BrushingGame`)

Secuencia de niveles 2D que cubren todas las caras de la dentición y el dorso lingual. Incluye `BrushingScoreManager` (puntaje acumulado) y `TongueGameManager.TongueGameCompleted` como señal canónica de fin de sesión, escuchada por `BrushingSessionRecorder` para persistir.

### Hilo dental (`DentalFlossGame`)

Mecánica de uso de hilo entre dientes contiguos con `GameManager.totalScore` y evento `GameEnded`. `FlossSessionRecorder` persiste cada sesión.

## Sistema de progreso

Cada minijuego se integra con `PlayerDataManager` mediante un *recorder* dedicado siguiendo un patrón plug-in:

```csharp
PlayerDataManager.Instance.RecordSession(
    tipo: MinigameTypes.Cepillado,
    puntaje: BrushingScoreManager.Instance.CurrentScore,
    duracionSegundos: Mathf.RoundToInt(Time.unscaledTime - _sessionStartTime),
    completada: true
);
```

La pantalla `HistoryPanel` resume por minijuego:

- **Racha**: días consecutivos con al menos una sesión.
- **Total**: suma de puntajes históricos.
- **Promedio** y **Mejor puntaje**.
- **Número de sesiones** y lista detallada (fecha, puntaje, duración).
- **Rating compuesto** (`¡Excelente!` / `¡Bien!` / `Regular` / `Por mejorar`).

Los datos viven en `Application.persistentDataPath/playerData.json` y se reflejan en la UI mediante `PlayerDataManager.OnDataChanged`.

## Requisitos

- **Unity Editor 2022.3.62f3** (LTS).
- **Android SDK 24+** (Android 7.0). ARCore requiere dispositivo certificado.
- **JDK 11** y NDK r23 (provistos por Unity Hub al instalar el módulo Android).
- IDE recomendado: Visual Studio 2022 o Rider 2024.

## Estructura del repositorio

```
Assets/
├── Core/
│   ├── Scenes/MenuScene.unity
│   └── Scripts/                    # MenuManager, performance monitor
├── Menu/
│   ├── Scripts/                    # HistoryPanel, GameCardUI, MenuAudioManager…
│   ├── Scripts/PlayerData/         # PlayerDataManager + POCOs (asmdef separado)
│   ├── Editor/                     # Herramientas de setup del menú
│   └── Assets/v2/                  # Sprites de UI
├── MiniGames/
│   ├── ARGame/
│   │   ├── Scripts/                # SessionManager, BacteriaSpawner, …
│   │   ├── Editor/                 # Scripts de slicing y setup
│   │   ├── Prefabs/FacePrefab.prefab
│   │   └── Scenes/ARGame.unity
│   ├── Brushing Games/
│   │   ├── Scripts/
│   │   └── Scenes/BrushingGame.unity
│   └── DentalFlossGame/
│       ├── Scripts/
│       └── Scenes/Game.unity
├── Tests/                          # Pruebas unitarias (BrushHeroes.ARGame.Tests)
└── Editor/
    └── MenuRevamp*.cs              # Setup idempotente de la escena de menú
```

## Compilación y ejecución

### Editor

1. Clonar el repositorio y abrir el proyecto con **Unity 2022.3.62f3**.
2. Abrir `Assets/Core/Scenes/MenuScene.unity`.
3. Cambiar la plataforma a **Android** (`File ▸ Build Settings`).
4. Verificar que ARCore esté habilitado en `Edit ▸ Project Settings ▸ XR Plug-in Management ▸ Android`.

### Build Android

```bash
# Desde el Editor:
File ▸ Build Settings ▸ Add Open Scenes ▸ Build
```

Las escenas deben incluirse en este orden:

1. `Assets/Core/Scenes/MenuScene.unity`
2. `Assets/MiniGames/ARGame/Scenes/ARGame.unity`
3. `Assets/MiniGames/Brushing Games/Scenes/BrushingGame.unity`
4. `Assets/MiniGames/DentalFlossGame/Scenes/Game.unity`

Configuración Android recomendada:

- Mínimo: API 24 — Objetivo: API 33.
- Scripting Backend: IL2CPP — Target Architectures: ARM64.
- Graphics API: OpenGLES3 + Vulkan.

## Pruebas

Las pruebas unitarias del minijuego AR viven bajo `Assets/Tests/` con el assembly `BrushHeroes.ARGame.Tests` (modo *EditMode*). Cubren:

- Selección de zona y avance de la máquina de estados (`SessionManager`).
- Cálculo de puntaje y descuentos por pérdida de trackeo.
- Spawneo de bacterias y reanudación tras pausa.

Ejecutar con `Window ▸ General ▸ Test Runner ▸ EditMode ▸ Run All`.

Además, el proyecto incluye un protocolo de evaluación heurística **QUIS** con odontopediatras como parte del documento de pruebas de la tesis.

## Convenciones de código

- C# 9 con `using` implícitos cuando aplique; nombres en `PascalCase` para tipos y `camelCase` para campos.
- Comentarios mínimos: solo se documenta el *por qué* cuando no es obvio.
- Cada minijuego se acopla al sistema de progreso vía un `SessionRecorder` propio; añadir un nuevo minijuego requiere únicamente crear ese recorder, no modificar `PlayerDataManager`.
- Scripts de Editor que mutan escenas viven en `Assets/Editor/` y son **idempotentes** (pueden re-ejecutarse sin duplicar objetos).

## Licencia

Proyecto académico desarrollado como trabajo de grado. Todos los derechos reservados al autor y a la Pontificia Universidad Javeriana. Uso fuera del contexto académico requiere autorización expresa.
