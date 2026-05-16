using Godot;

namespace WorldDestroyer.Systems
{
    /// <summary>
    /// Componente reutilizable de salud para cualquier entidad del juego.
    /// 
    /// PRINCIPIO SOLID — SRP (Single Responsibility):
    /// Esta clase SOLO gestiona la salud. No sabe quién es el portador,
    /// no maneja animaciones ni lógica de muerte — eso lo hacen los listeners
    /// de las señales que emite.
    /// 
    /// PRINCIPIO SOLID — OCP (Open/Closed):
    /// Para añadir comportamiento al recibir daño (ej: invencibilidad temporal,
    /// reducción de daño), no se modifica esta clase — se conecta a sus señales
    /// o se usa el campo DamageMultiplier desde el exterior.
    /// 
    /// USO EN ESCENA:
    /// 1. Añadir HealthComponent como nodo hijo de Player, Enemy o Boss.
    /// 2. Configurar MaxHealth desde el Inspector de Godot.
    /// 3. Conectar las señales DamageTaken, Died y Healed al nodo padre.
    /// 
    /// EJEMPLO:
    ///   _health = GetNode&lt;HealthComponent&gt;("HealthComponent");
    ///   _health.Died += OnDied;
    ///   _health.TakeDamage(25f, "Bullet");
    /// </summary>
    public partial class HealthComponent : Node
    {
        // ─────────────────────────────────────────────
        // SEÑALES
        // ─────────────────────────────────────────────

        /// <summary>
        /// Emitida cada vez que la entidad recibe daño (después de aplicarlo).
        /// Parámetros: amount — daño efectivo recibido. sourceTag — fuente del daño.
        /// </summary>
        [Signal] public delegate void DamageTakenEventHandler(float amount, string sourceTag);

        /// <summary>
        /// Emitida una única vez cuando CurrentHealth llega a 0.
        /// Conectar al método de muerte del nodo padre.
        /// </summary>
        [Signal] public delegate void DiedEventHandler();

        /// <summary>
        /// Emitida cada vez que la entidad recibe curación.
        /// Parámetros: amount — cantidad de vida restaurada.
        /// </summary>
        [Signal] public delegate void HealedEventHandler(float amount);

        /// <summary>
        /// Emitida cuando la salud cambia por cualquier razón (daño o curación).
        /// Útil para actualizar barras de vida en el HUD.
        /// Parámetros: current — vida actual. max — vida máxima.
        /// </summary>
        [Signal] public delegate void HealthChangedEventHandler(float current, float max);

        // ─────────────────────────────────────────────
        // PROPIEDADES EXPORTADAS (configurables en el Inspector)
        // ─────────────────────────────────────────────

        /// <summary>
        /// Salud máxima de la entidad. Se configura desde el Inspector o desde
        /// EnemyStatData al instanciar el enemigo.
        /// </summary>
        [Export] public float MaxHealth { get; set; } = 100f;

        /// <summary>
        /// Multiplicador de daño recibido. Usado por el power-up "Piel de Acero".
        /// 1.0 = daño normal. 0.65 = -35% daño (Piel de Acero I).
        /// Se resetea al terminar el run roguelite.
        /// </summary>
        [Export] public float DamageMultiplier { get; set; } = 1.0f;

        // ─────────────────────────────────────────────
        // ESTADO INTERNO
        // ─────────────────────────────────────────────

        private float _currentHealth;
        private bool _isDead = false;

        // ─────────────────────────────────────────────
        // PROPIEDADES PÚBLICAS (solo lectura desde el exterior)
        // ─────────────────────────────────────────────

        /// <summary>
        /// Salud actual. Se actualiza internamente mediante TakeDamage() y Heal().
        /// </summary>
        public float CurrentHealth => _currentHealth;

        /// <summary>
        /// True si la entidad ya ha muerto. Previene doble emisión de la señal Died.
        /// </summary>
        public bool IsDead => _isDead;

        /// <summary>
        /// Porcentaje de vida actual (0.0 a 1.0). Útil para barras de vida.
        /// </summary>
        public float HealthPercent => MaxHealth > 0f ? _currentHealth / MaxHealth : 0f;

        // ─────────────────────────────────────────────
        // CICLO DE VIDA DE GODOT
        // ─────────────────────────────────────────────

        public override void _Ready()
        {
            // Inicializa la salud al máximo al entrar a la escena
            Initialize(MaxHealth);
        }

        // ─────────────────────────────────────────────
        // MÉTODOS PÚBLICOS
        // ─────────────────────────────────────────────

        /// <summary>
        /// Inicializa o reinicia la salud con un nuevo valor máximo.
        /// Llamado al instanciar un enemigo desde EnemyStatData.
        /// </summary>
        /// <param name="maxHealth">Nueva salud máxima.</param>
        public void Initialize(float maxHealth)
        {
            MaxHealth = Mathf.Max(1f, maxHealth); // Mínimo 1 para evitar división por cero
            _currentHealth = MaxHealth;
            _isDead = false;
            DamageMultiplier = 1.0f;
        }

        /// <summary>
        /// Aplica daño a la entidad, respetando el DamageMultiplier activo.
        /// 
        /// GUARD CLAUSE (KISS): Si ya está muerta, ignora el daño silenciosamente.
        /// Esto evita que las hordas con múltiples proyectiles simultáneos
        /// emitan la señal Died más de una vez.
        /// </summary>
        /// <param name="amount">Daño base a aplicar. Debe ser positivo.</param>
        /// <param name="sourceTag">Fuente del daño para logs y efectos visuales.</param>
        public void TakeDamage(float amount, string sourceTag = "Unknown")
        {
            // Guard clauses — KISS
            if (_isDead) return;
            if (amount <= 0f) return;

            // Aplica multiplicador (power-ups de defensa, armadura, etc.)
            float effectiveDamage = amount * DamageMultiplier;
            _currentHealth = Mathf.Max(0f, _currentHealth - effectiveDamage);

            EmitSignal(SignalName.DamageTaken, effectiveDamage, sourceTag);
            EmitSignal(SignalName.HealthChanged, _currentHealth, MaxHealth);

            // Comprueba muerte después de emitir DamageTaken
            if (_currentHealth <= 0f)
            {
                _isDead = true;
                EmitSignal(SignalName.Died);
            }
        }

        /// <summary>
        /// Restaura salud sin superar MaxHealth.
        /// Usado por el power-up "Nano-Reparación" y items de curación.
        /// </summary>
        /// <param name="amount">Cantidad de vida a restaurar. Debe ser positivo.</param>
        public void Heal(float amount)
        {
            if (_isDead) return;
            if (amount <= 0f) return;

            float healed = Mathf.Min(amount, MaxHealth - _currentHealth);
            _currentHealth += healed;

            EmitSignal(SignalName.Healed, healed);
            EmitSignal(SignalName.HealthChanged, _currentHealth, MaxHealth);
        }

        /// <summary>
        /// Aumenta el MaxHealth permanentemente (mejora meta-progresión "HP Base").
        /// La vida actual se ajusta proporcionalmente.
        /// </summary>
        /// <param name="bonusHealth">HP adicional a añadir al máximo.</param>
        public void AddMaxHealth(float bonusHealth)
        {
            float previousPercent = HealthPercent;
            MaxHealth += bonusHealth;
            // Mantiene el mismo porcentaje de vida al aumentar el máximo
            _currentHealth = MaxHealth * previousPercent;
            EmitSignal(SignalName.HealthChanged, _currentHealth, MaxHealth);
        }

        /// <summary>
        /// Reinicia a la salud máxima. Llamado al iniciar un nuevo run roguelite.
        /// </summary>
        public void ResetToFull()
        {
            _currentHealth = MaxHealth;
            _isDead = false;
            DamageMultiplier = 1.0f;
            EmitSignal(SignalName.HealthChanged, _currentHealth, MaxHealth);
        }
    }
}
