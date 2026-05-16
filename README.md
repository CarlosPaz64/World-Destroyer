# ⚔ WORLD DESTROYER

> *"They shattered our world. Now we breach theirs."*

**World Destroyer** es un shooter vertical Roguelite de un solo dedo desarrollado en **Godot 4.6 C#**, donde un súper soldado se infiltra en dimensiones demoníacas, reptilianas, de hombres lobo, alienígenas y zombie para recuperar lo que nos arrebataron.

---

## 🎮 Características principales

- **Roguelite puro** — cada run es única con power-ups aleatorios
- **6 Dimensiones** — mundos con enemigos, lore y bosses únicos
- **Sistema de Desafíos** — desbloquea armas superando retos de habilidad, no comprando
- **Auto-disparo** — control de una mano (portrait/vertical), ideal para móvil
- **100% Offline** — jugable sin conexión a internet
- **Cero Pay-to-Win** — todo el progreso depende de tu habilidad

## 🌍 Los 6 Mundos

| # | Mundo | Enemigos | Boss |
|---|-------|----------|------|
| 1 | El Infierno Carmesí | Demonios | Archidemon Malphas |
| 2 | El Pantano Reptiliano | Reptilianos | Gran Lagarto Krix |
| 3 | La Estepa de los Lobos | Hombres Lobo | El Alfa Fenrir-X |
| 4 | Las Cavernas Alienígenas | Aliens | La Reina Xyrath |
| 5 | La Necrópolis Zombie | No-Muertos | Liche Mortex |
| 6 | El Vacío Supremo | TODOS | Dios del Vacío Aethon |

---

## 🏗 Stack Técnico

| Tecnología | Versión |
|---|---|
| Motor | Godot 4.6.stable.mono |
| Lenguaje | C# (.NET 9) |
| Plataforma principal | Android / iOS |
| Plataformas secundarias | Windows / macOS / Linux / Web |
| Control de versiones | Git + GitHub |

## 📁 Estructura del Proyecto

```
WorldDestroyer/
├── Scenes/
│   ├── Player/         # PlayerController, WeaponSlot
│   ├── Enemies/        # BaseEnemy + tipos por mundo
│   ├── Bosses/         # BossBase + implementaciones
│   ├── UI/             # HUD, Menús, Brotherhood UI, Hall of Fame
│   └── Worlds/         # Las 6 escenas dimensionales
├── Scripts/
│   ├── Core/           # Interfaces, GameManager, EventBus
│   ├── Systems/        # WeaponSystem, HordeManager, ChallengeTracker
│   ├── Data/           # Resources: EnemyStatData, WeaponData, etc.
│   └── Utils/          # ObjectPool<T>, Extensions, SaveSystem
├── Resources/
│   ├── Enemies/        # .tres por tipo de enemigo
│   ├── Weapons/        # .tres por arma
│   ├── PowerUps/       # .tres por power-up
│   ├── Challenges/     # .tres por desafío
│   └── Skins/          # .tres por skin cosmética
├── Assets/
│   ├── Art/            # Sprites, UI, efectos visuales
│   └── Audio/          # Música y SFX por mundo
└── docs/               # Documentación técnica adicional
```

---

## ⚙ Requisitos para desarrollo

- [Godot 4.6 Mono](https://godotengine.org/download/) (versión con soporte C#)
- [.NET SDK 9.0](https://dotnet.microsoft.com/download)
- Git

## 🚀 Cómo abrir el proyecto

```bash
# 1. Clona el repositorio
git clone https://github.com/CarlosPaz64/World-Destroyer.git

# 2. Abre Godot 4.6 Mono
# 3. Click en "Import" y selecciona la carpeta WorldDestroyer/
# 4. El editor generará automáticamente los archivos de importación
```

---

## ✦ The Brotherhood — La Hermandad

World Destroyer es un proyecto **100% independiente**, desarrollado sin inversores ni publisher. Si el juego te da momentos de victoria y quieres apoyar al desarrollador, puedes hacerlo de forma completamente voluntaria.

**No hay pay-to-win. No hay anuncios. No hay presión.**

Los donadores reciben reconocimiento simbólico en el **Hall of Fame** dentro del juego y skins cosméticas exclusivas — sin ninguna ventaja de gameplay.

---

## 📜 Convención de ramas (Git Flow)

```
main        → Producción estable (releases etiquetados)
develop     → Integración continua
feature/*   → feature/player-controller
fix/*       → fix/health-component-null
world/*     → world/02-reptilian-swamp
docs/*      → docs/readme-update
```

## 📝 Convención de commits

```
feat(player): add one-thumb movement controller
fix(health): guard clause for zero damage edge case
docs(readme): add world table
perf(horde): increase object pool to 200 units
refactor(weapons): extract IWeaponSystem interface
```

---

## 📄 Licencia

Este proyecto es de código cerrado durante desarrollo activo.  
© 2026 CarlosPaz64 — Todos los derechos reservados.
