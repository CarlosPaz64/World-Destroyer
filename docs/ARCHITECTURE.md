# Arquitectura Técnica — World Destroyer

## Stack

| Componente | Tecnología |
|---|---|
| Motor | Godot 4.6.stable.mono |
| Lenguaje | C# (.NET 9) |
| Plataforma principal | Android / iOS |
| Versión de control | Git + GitHub |

---

## Capas de Arquitectura

```
┌─────────────────────────────────────────────┐
│           PRESENTACIÓN (UI Layer)           │
│  HUDController · MainMenuUI · WorldSelectUI │
│  BrotherhoodUI · HallOfFameUI · ResultsUI   │
├─────────────────────────────────────────────┤
│          DOMINIO (Game Logic Layer)          │
│  GameManager · RunManager · EventBus        │
│  HordeManager · ChallengeTracker            │
│  PowerUpSystem · MetaProgressionSystem      │
├─────────────────────────────────────────────┤
│       INFRAESTRUCTURA (Data Layer)          │
│  SaveSystem · ResourceLoader · ObjectPool  │
│  HallOfFameManager · LocalizationManager   │
└─────────────────────────────────────────────┘
```

---

## Principios SOLID aplicados

### S — Single Responsibility
Cada clase hace una sola cosa:
- `PlayerController` → movimiento e input
- `HealthComponent` → gestión de vida
- `HordeManager` → spawning de enemigos
- `ChallengeTracker` → seguimiento de desafíos

### O — Open/Closed
- Nuevos enemigos: crear `.tres` de `EnemyStatData`. Sin tocar código.
- Nuevas armas: crear `.tres` de `WeaponData`. Sin tocar código.
- Nuevos power-ups: crear `.tres` de `PowerUpData`. Sin tocar código.

### L — Liskov Substitution
- Todo enemigo hereda de `BaseEnemy`. El `HordeManager` los trata igual.
- Todo arma implementa `IWeaponSystem`. `PlayerController` las trata igual.

### I — Interface Segregation
- `IWeaponSystem` → solo lo que necesita un arma
- `IDamageable` → solo lo que necesita recibir daño
- Sin interfaces "monolíticas"

### D — Dependency Inversion
- `PlayerController` depende de `IWeaponSystem`, no de `PlasmaGun`
- `HordeManager` depende de `EnemyStatData` (Resource), no de clases concretas

---

## EventBus — Comunicación entre sistemas

El `EventBus` es un Autoload Singleton que centraliza todas las señales del juego.
Evita dependencias directas entre sistemas.

```
EnemyKilled ──────────────→ ChallengeTracker (actualiza contadores)
                       ├──→ MetaProgressionSystem (añade créditos)
                       └──→ HUD (actualiza kill counter)

PlayerDied ────────────────→ RunManager (inicia Game Over)
                       └──→ HUD (oculta barra de vida)

ChallengeCompleted ────────→ UI (muestra notificación de recompensa)
                       └──→ SaveSystem (persiste el desbloqueo)
```

---

## Hall of Fame — Sistema Online/Offline

### Con internet
1. `HallOfFameManager` hace GET a `hall_of_fame.json` en GitHub
2. Parsea el JSON → lista de `DonorEntry` ordenada por monto
3. Guarda en caché local (`user://hall_of_fame_cache.json`)
4. La UI renderiza las tarjetas de comandantes

### Sin internet
1. `HallOfFameManager` detecta fallo o timeout (5 segundos)
2. Carga desde caché local si existe
3. Si no hay caché: muestra solo el rango local del jugador
4. UI muestra mensaje: "Modo Offline — Conecta para ver a los Comandantes"

### Actualizar el ranking (desarrollador)
1. Editar `hall_of_fame.json` en la raíz del repositorio
2. Hacer commit y push a `main`
3. El juego descargará el nuevo JSON en la próxima sesión con internet

---

## Object Pool — Rendimiento con hordas

Target: 60 FPS en dispositivos Android mid-range (2022+).

```
HordeManager._Ready():
  _demonPool = new ObjectPool<BaseEnemy>(demonScene, this, initialSize: 50)

Al spawnear un enemigo:
  BaseEnemy enemy = _demonPool.Get()   // O(1), sin GC
  enemy.Initialize(statData, wave)
  enemy.GlobalPosition = spawnPos

Cuando el enemigo muere:
  _demonPool.Return(this)              // O(1), sin GC
```

Pool por tipo de enemigo. Tamaños recomendados:
- Enemigos básicos: 80 unidades
- Enemigos de élite: 20 unidades
- Proyectiles: 150 unidades

---

## Sistema de Guardado

Archivo: `user://save_data.json`  
Formato: JSON (sin cifrado en desarrollo, considerar cifrado en producción)

```json
{
  "version": 1,
  "meta_progression": {
    "total_credits": 450,
    "upgrades_purchased": ["hp_bonus_1", "speed_bonus_1"]
  },
  "challenges": {
    "swamp_01": { "progress": 312, "completed": false },
    "swamp_02": { "progress": 4, "completed": false }
  },
  "unlocked_weapons": ["weapon_plasma_pistol", "grenade_plasma"],
  "player_brotherhood": {
    "rank": "Soldier",
    "displayName": "Soldado",
    "joinDate": ""
  }
}
```

---

## Convención de nombres en C#

| Elemento | Convención | Ejemplo |
|---|---|---|
| Clases | PascalCase | `HealthComponent` |
| Interfaces | IPascalCase | `IWeaponSystem` |
| Métodos | PascalCase | `TakeDamage()` |
| Propiedades públicas | PascalCase | `CurrentHealth` |
| Campos privados | _camelCase | `_currentHealth` |
| Constantes | UPPER_SNAKE | `MAX_POOL_SIZE` |
| Namespaces | `WorldDestroyer.{Capa}` | `WorldDestroyer.Systems` |

---

## Git Flow

```
main ────────────────────── releases etiquetados (v0.1, v0.2...)
  │
develop ─────────────────── integración continua
  │
  ├── feature/player-controller
  ├── feature/horde-manager
  ├── world/02-reptilian-swamp
  └── fix/health-component-null
```

## Commits

```
feat(player): add one-thumb joystick virtual
fix(health): guard clause prevents double death signal
docs(readme): update world table
perf(pool): prewarm 80 demon instances
refactor(weapons): extract IWeaponSystem interface
test(challenges): add swamp kill counter unit test
```
