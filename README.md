
# PROJECT NEMESIS

### 2D Stealth Platformer | Game AI | Player Telemetry | Adaptive Gameplay Research

PROJECT NEMESIS is an experimental 2D stealth platformer developed with Unity and C#. The project explores enemy artificial intelligence, player behaviour analysis, telemetry collection, and adaptive gameplay systems.

Unlike traditional action platformers, the gameplay focuses on evasion, strategic movement, timing, and understanding enemy behaviour rather than combat.

## Project Status

**Active Development — Playable Prototype**

The core gameplay systems, enemy behaviour, and telemetry infrastructure have been implemented. Adaptive gameplay mechanics are currently being developed and evaluated.

---

## Key Features

### Core Gameplay

- 2D player movement and jumping.
- Platform-based level design.
- Non-combat, stealth-oriented gameplay.
- Environmental hazards.
- Death and respawn mechanics.
- Death counter and HUD.
- Camera tracking.
- Level completion system.

### Enemy Artificial Intelligence

Enemy behaviour is controlled through a state-based system.

- Patrol between designated points.
- Player detection and line-of-sight checks.
- Alert and warning states.
- Player pursuit.
- Search behaviour after losing sight of the player.
- Return to patrol.
- Ledge detection.
- Visual indicators for enemy awareness states.

### Player Telemetry

The telemetry system collects gameplay information for subsequent analysis.

- Player death count.
- Death reasons.
- Death positions.
- Attempt duration.
- Attempt tracking.
- Enemy-related gameplay events.
- JSON data export.
- CSV data export for spreadsheet-based analysis.

### NEMESIS Director

The NEMESIS Director is an experimental component intended to support adaptive gameplay based on player performance and collected telemetry.

The long-term objective is to investigate how gameplay systems can respond to individual player behaviour.

This component is currently under development. A trained machine learning model is not claimed as part of the current prototype.

---

## Enemy Behaviour Model

```mermaid
flowchart TD
    A[Patrol] --> B{Player Detected?}
    B -->|No| A
    B -->|Yes| C[Alert]
    C --> D[Chase]
    D --> E{Player Visible?}
    E -->|Yes| D
    E -->|No| F[Search]
    F --> G{Player Found?}
    G -->|Yes| D
    G -->|No| A
```

The enemy behaviour system explores finite state machine concepts, environmental awareness, and state transitions.

---

## Telemetry and Adaptive Gameplay Concept

```mermaid
flowchart TD
    A[Player Gameplay] --> B[Gameplay Events]
    B --> C[Telemetry Collection]
    C --> D[JSON and CSV Export]
    D --> E[Player Behaviour Analysis]
    E -.-> F[NEMESIS Director]
    F -.-> G[Adaptive Gameplay]
    G -.-> A
```

Solid connections represent the core telemetry workflow. Dashed connections represent the intended adaptive gameplay feedback loop under development.

---

## Technology Stack

| Technology | Purpose |
|---|---|
| Unity 6 | Game engine |
| C# | Gameplay and system logic |
| Finite State Machines | Enemy behaviour modelling |
| Unity Physics 2D | Movement and collision detection |
| Unity Input System | Player input |
| Universal Render Pipeline | 2D rendering |
| TextMesh Pro | HUD and interface text |
| JSON | Structured telemetry export |
| CSV | Gameplay data analysis |
| Git and GitHub | Version control |

---

## Project Structure

```text
Project-NEMESIS/
├── Assets/
│   ├── Scenes/
│   ├── Scripts/
│   │   ├── CameraFollow2D.cs
│   │   ├── EnemyPatrol.cs
│   │   ├── GameTelemetry.cs
│   │   ├── HUDController.cs
│   │   ├── LevelFinish.cs
│   │   ├── NemesisDirector.cs
│   │   ├── PlayerController.cs
│   │   └── PlayerDeath.cs
│   └── Settings/
├── Packages/
├── ProjectSettings/
└── .gitignore
```

## Core Components

| Component | Responsibility |
|---|---|
| PlayerController | Player movement and jumping |
| PlayerDeath | Death and respawn management |
| EnemyPatrol | Enemy behaviour and detection |
| GameTelemetry | Gameplay event collection and export |
| NemesisDirector | Experimental adaptive gameplay component |
| CameraFollow2D | Camera tracking |
| HUDController | Gameplay interface |
| LevelFinish | Level completion management |

---

## Getting Started

### Prerequisites

- Unity Hub
- Unity Editor 6000.6.5f1
- Git

### 1. Clone the Repository

```bash
git clone https://github.com/YukselTerlemezoglu/Project-NEMESIS.git
```

### 2. Open the Project

Add the cloned project directory to Unity Hub and open it using the compatible Unity Editor version.

Allow Unity to import assets and resolve package dependencies.

### 3. Run the Prototype

Open the following scene:

```text
Assets/Scenes/MainLevel.unity
```

Press Play in the Unity Editor.

---

## Technical Focus

This project demonstrates practical experience with:

- C# programming.
- Object-oriented software design.
- Game artificial intelligence.
- Finite state machines.
- Behaviour modelling.
- Event-driven gameplay systems.
- Data collection and telemetry.
- JSON and CSV data serialization.
- Gameplay debugging and iterative development.
- Version control.

---

## Development Roadmap

- [x] Player movement and jumping
- [x] Environmental hazards
- [x] Death and respawn system
- [x] HUD and death counter
- [x] JSON and CSV telemetry export
- [x] Enemy patrol system
- [x] Player detection and pursuit
- [x] Enemy search behaviour
- [x] Visual enemy awareness indicators
- [x] Camera tracking
- [x] Ledge detection
- [x] Playable prototype
- [ ] Expanded player behaviour analysis
- [ ] Adaptive difficulty evaluation
- [ ] Additional enemy types
- [ ] Expanded level design
- [ ] Gameplay balancing and testing

---

## Research Direction

The project investigates the relationship between player behaviour, gameplay telemetry, enemy decision-making, and adaptive gameplay.

Future development will focus on evaluating telemetry-driven adaptation and exploring additional artificial intelligence techniques.

---

## Third-Party Components

The project uses Unity packages and associated third-party assets.

Third-party components remain subject to their respective licences.

---

## Author

**Yüksel Terlemezoğlu**

Computer Engineering Student at Yozgat Bozok University.

Interested in Artificial Intelligence, Backend Development, Game AI, and Software Engineering.

- [GitHub](https://github.com/YukselTerlemezoglu)
- [LinkedIn](https://www.linkedin.com/in/yukselt/)
