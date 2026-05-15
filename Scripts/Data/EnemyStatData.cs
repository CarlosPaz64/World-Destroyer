using Godot;

namespace WorldDestroyer.Data
{
    /// <summary>
    /// Resource de Godot para definir las estadísticas de cada tipo de enemigo.
    /// 
    /// PRINCIPIO SOLID — SRP (Single Responsibility):
    /// Esta clase SOLO contiene datos. Cero lógica, cero comportamiento.
    /// El comportamiento del enemigo está en BaseEnemy.cs.
    /// 
    /// PRINCIPIO SOLID — OCP (Open/Closed):
    /// Para añadir un nuevo tipo de enemigo, se crea un nuevo archivo .tres
    /// desde el Editor de Godot con los valores deseados. NO se modifica código.
    /// 
    /// CÓMO CREAR UN NUEVO ENEMIGO EN EL EDITOR:
    /// 1. Sistema de Archivos → Click derecho en Resources/Enemies/
    /// 2. "Nuevo Recurso" → Seleccionar EnemyStatData
    /// 3. Nombrar el archivo: ej. "reptilian_soldier.tres"
    /// 4. Rellenar todos los campos desde el Inspector
    /// 5. El HordeManager cargará el .tres automáticamente
    /// 
    /// MUNDOS Y SUS WorldTag:
    ///   "Hell"      → Mundo 1: El Infierno Carmesí
    ///   "Swamp"     → Mundo 2: El Pantano Reptiliano
    ///   "Steppe"    → Mundo 3: La Estepa de los Lobos
    ///   "Cave"      → Mundo 4: Las Cavernas Alienígenas
    ///   "Necropolis"→ Mundo 5: La Necrópolis Zombie
    ///   "Void"      → Mundo 6: El Vacío Supremo (todos los tags)
    /// </summary>
    [GlobalClass]
    public partial class EnemyStatData : Resource
    {
        // ─────────────────────────────────────────────
        // IDENTIFICACIÓN
        // ─────────────────────────────────────────────

        /// <summary>
        /// Nombre del enemigo para mostrar en UI y logs.
        /// Ejemplo: "Reptilian Soldier", "Demon Grunt", "Zombie Mutant"
        /// </summary>
        [Export] public string EnemyName { get; set; } = "Unknown Enemy";

        /// <summary>
        /// Identificador único del tipo de enemigo. Usado por ChallengeTracker.
        /// Ejemplo: "reptilian_soldier", "demon_grunt", "alpha_werewolf"
        /// Sin espacios ni caracteres especiales.
        /// </summary>
        [Export] public string EnemyId { get; set; } = "unknown_enemy";

        /// <summary>
        /// Mundo al que pertenece este enemigo.
        /// Valores válidos: "Hell", "Swamp", "Steppe", "Cave", "Necropolis", "Void"
        /// Usado por ChallengeTracker para contar kills por mundo.
        /// </summary>
        [Export] public string WorldTag { get; set; } = "Unknown";

        // ─────────────────────────────────────────────
        // ESTADÍSTICAS DE COMBATE
        // ─────────────────────────────────────────────

        /// <summary>
        /// Puntos de vida máximos del enemigo.
        /// Los enemigos de élite tienen aprox. 3x el HP base.
        /// Los sub-bosses tienen aprox. 10x el HP base del tipo.
        /// </summary>
        [Export] public float MaxHealth { get; set; } = 50f;

        /// <summary>
        /// Velocidad de movimiento en píxeles por segundo.
        /// Referencia: jugador base = 300 px/s.
        /// Enemigos lentos: 80–120. Rápidos: 200–280. Élite: 320+.
        /// </summary>
        [Export] public float MoveSpeed { get; set; } = 100f;

        /// <summary>
        /// Daño que inflige al jugador por contacto directo.
        /// El jugador base tiene 100 HP. Un hit normal = 10-20 daño.
        /// </summary>
        [Export] public float ContactDamage { get; set; } = 10f;

        /// <summary>
        /// Daño del ataque a distancia (si el enemigo tiene uno).
        /// 0 si el enemigo solo hace daño por contacto.
        /// </summary>
        [Export] public float ProjectileDamage { get; set; } = 0f;

        /// <summary>
        /// Radio de detección del jugador en píxeles.
        /// El enemigo comienza a perseguir al jugador dentro de este radio.
        /// </summary>
        [Export] public float DetectionRange { get; set; } = 400f;

        /// <summary>
        /// Radio de ataque cuerpo a cuerpo en píxeles.
        /// El enemigo inflige daño al jugador cuando está dentro de este radio.
        /// </summary>
        [Export] public float AttackRange { get; set; } = 40f;

        // ─────────────────────────────────────────────
        // RECOMPENSAS
        // ─────────────────────────────────────────────

        /// <summary>
        /// Créditos de combate que otorga al ser eliminado.
        /// Se acumulan para la Tienda del Comandante (meta-progresión).
        /// Básico: 1–3. Élite: 10–20. Sub-boss: 50. Boss: 200.
        /// </summary>
        [Export] public int CreditReward { get; set; } = 1;

        /// <summary>
        /// Puntos de experiencia de run (para escalar la dificultad interna del run).
        /// No se persisten entre runs — son solo para el RunManager.
        /// </summary>
        [Export] public int RunXpReward { get; set; } = 1;

        // ─────────────────────────────────────────────
        // SISTEMA DE DESAFÍOS
        // ─────────────────────────────────────────────

        /// <summary>
        /// Si es true, las kills de este enemigo cuentan para los desafíos del mundo.
        /// Los enemies de tutorial o decorativos tienen esto en false.
        /// </summary>
        [Export] public bool CountsForWorldChallenge { get; set; } = true;

        /// <summary>
        /// Si es true, este enemigo es de tipo ÉLITE y cuenta para el desafío
        /// de "matar N enemigos de élite" del mundo correspondiente.
        /// </summary>
        [Export] public bool IsEliteEnemy { get; set; } = false;

        // ─────────────────────────────────────────────
        // ESCALADO DE DIFICULTAD
        // ─────────────────────────────────────────────

        /// <summary>
        /// Multiplicador de HP aplicado por cada oleada completada.
        /// Ejemplo: 1.05 = los enemigos tienen +5% HP por cada oleada.
        /// Mantener cercano a 1.0 para una curva de dificultad justa.
        /// </summary>
        [Export] public float HealthScalingPerWave { get; set; } = 1.05f;

        /// <summary>
        /// Multiplicador de daño aplicado por cada oleada completada.
        /// </summary>
        [Export] public float DamageScalingPerWave { get; set; } = 1.03f;

        // ─────────────────────────────────────────────
        // VISUAL Y AUDIO
        // ─────────────────────────────────────────────

        /// <summary>
        /// Ruta al sprite sheet del enemigo dentro del proyecto Godot.
        /// Ejemplo: "res://Assets/Art/Enemies/reptilian_soldier.png"
        /// </summary>
        [Export] public string SpritePath { get; set; } = "";

        /// <summary>
        /// Color de tinte aplicado sobre el sprite. Útil para variantes de élite
        /// sin necesidad de sprites adicionales. Color.White = sin tinte.
        /// </summary>
        [Export] public Color TintColor { get; set; } = Colors.White;

        // ─────────────────────────────────────────────
        // MÉTODOS DE UTILIDAD
        // ─────────────────────────────────────────────

        /// <summary>
        /// Calcula el HP escalado para una oleada específica.
        /// Usado por HordeManager al instanciar enemigos.
        /// </summary>
        /// <param name="waveNumber">Número de oleada actual (base 1).</param>
        /// <returns>HP con el escalado de oleada aplicado.</returns>
        public float GetScaledHealth(int waveNumber)
        {
            return MaxHealth * Mathf.Pow(HealthScalingPerWave, waveNumber - 1);
        }

        /// <summary>
        /// Calcula el daño de contacto escalado para una oleada específica.
        /// </summary>
        public float GetScaledContactDamage(int waveNumber)
        {
            return ContactDamage * Mathf.Pow(DamageScalingPerWave, waveNumber - 1);
        }
    }
}
