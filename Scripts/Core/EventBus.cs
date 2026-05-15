using Godot;

namespace WorldDestroyer.Core
{
    /// <summary>
    /// Bus de eventos global para comunicación desacoplada entre sistemas.
    /// 
    /// PRINCIPIO SOLID — OCP (Open/Closed):
    /// Para añadir un nuevo evento, simplemente se declara aquí una nueva señal.
    /// No es necesario modificar los sistemas existentes.
    /// 
    /// PATRÓN DE DISEÑO — Event Bus / Mediator:
    /// Evita dependencias directas entre sistemas. Por ejemplo:
    /// - HordeManager no necesita referencia a ChallengeTracker.
    /// - Cuando un enemigo muere, emite EventBus.EnemyKilled.
    /// - ChallengeTracker escucha esa señal y actualiza el progreso.
    /// 
    /// USO:
    ///   EventBus.Instance.EmitSignal(EventBus.SignalName.EnemyKilled, "Reptilian", 1);
    ///   EventBus.Instance.EnemyKilled += OnEnemyKilled;
    /// 
    /// AUTOLOAD: Registrar como Singleton en Proyecto → Ajustes del Proyecto → Autoload.
    /// Nombre del nodo: "EventBus"
    /// </summary>
    public partial class EventBus : Node
    {
        // ─────────────────────────────────────────────
        // SINGLETON
        // ─────────────────────────────────────────────

        /// <summary>
        /// Instancia global del EventBus. Disponible desde cualquier script
        /// gracias al Autoload de Godot.
        /// </summary>
        public static EventBus Instance { get; private set; }

        public override void _Ready()
        {
            Instance = this;
        }

        // ─────────────────────────────────────────────
        // SEÑALES — JUGADOR
        // ─────────────────────────────────────────────

        /// <summary>
        /// Emitida cuando el jugador recibe daño.
        /// Parámetros: amount (float) — cantidad de daño recibido.
        /// </summary>
        [Signal] public delegate void PlayerDamagedEventHandler(float amount);

        /// <summary>
        /// Emitida cuando el jugador muere. Inicia la secuencia de Game Over.
        /// </summary>
        [Signal] public delegate void PlayerDiedEventHandler();

        /// <summary>
        /// Emitida cuando el jugador se cura.
        /// Parámetros: amount (float) — cantidad de vida restaurada.
        /// </summary>
        [Signal] public delegate void PlayerHealedEventHandler(float amount);

        // ─────────────────────────────────────────────
        // SEÑALES — ENEMIGOS Y HORDAS
        // ─────────────────────────────────────────────

        /// <summary>
        /// Emitida cuando cualquier enemigo muere.
        /// Parámetros: enemyTag (string) — WorldTag del enemigo (ej: "Reptilian").
        ///             creditReward (int) — créditos que otorga al jugador.
        /// Escuchada por: ChallengeTracker, MetaProgressionSystem, HUD.
        /// </summary>
        [Signal] public delegate void EnemyKilledEventHandler(string enemyTag, int creditReward);

        /// <summary>
        /// Emitida cuando comienza una nueva oleada.
        /// Parámetros: waveNumber (int) — número de oleada actual.
        /// </summary>
        [Signal] public delegate void WaveStartedEventHandler(int waveNumber);

        /// <summary>
        /// Emitida cuando se completa una oleada.
        /// Parámetros: waveNumber (int) — número de oleada completada.
        /// </summary>
        [Signal] public delegate void WaveCompletedEventHandler(int waveNumber);

        // ─────────────────────────────────────────────
        // SEÑALES — BOSS
        // ─────────────────────────────────────────────

        /// <summary>
        /// Emitida cuando el Boss final de un mundo aparece.
        /// Parámetros: bossName (string) — nombre del boss.
        /// </summary>
        [Signal] public delegate void BossSpawnedEventHandler(string bossName);

        /// <summary>
        /// Emitida cuando el Boss final es derrotado.
        /// Parámetros: worldIndex (int) — índice del mundo (1–6).
        /// </summary>
        [Signal] public delegate void BossDefeatedEventHandler(int worldIndex);

        // ─────────────────────────────────────────────
        // SEÑALES — SISTEMA ROGUELITE
        // ─────────────────────────────────────────────

        /// <summary>
        /// Emitida cuando el jugador debe elegir un Power-up (cada 3 oleadas).
        /// Parámetros: options (PowerUpData[]) — 3 opciones aleatorias.
        /// </summary>
        [Signal] public delegate void PowerUpSelectionRequestedEventHandler();

        /// <summary>
        /// Emitida cuando el jugador selecciona un Power-up.
        /// Parámetros: powerUpId (string) — ID del power-up elegido.
        /// </summary>
        [Signal] public delegate void PowerUpSelectedEventHandler(string powerUpId);

        // ─────────────────────────────────────────────
        // SEÑALES — DESAFÍOS
        // ─────────────────────────────────────────────

        /// <summary>
        /// Emitida cuando un desafío se completa.
        /// Parámetros: challengeId (string) — ID del desafío completado.
        ///             rewardId (string) — ID de la recompensa desbloqueada.
        /// </summary>
        [Signal] public delegate void ChallengeCompletedEventHandler(string challengeId, string rewardId);

        // ─────────────────────────────────────────────
        // SEÑALES — PROGRESIÓN
        // ─────────────────────────────────────────────

        /// <summary>
        /// Emitida cuando el jugador gana créditos de combate.
        /// Parámetros: amount (int) — créditos ganados.
        ///             totalCredits (int) — total acumulado del jugador.
        /// </summary>
        [Signal] public delegate void CreditsEarnedEventHandler(int amount, int totalCredits);

        /// <summary>
        /// Emitida cuando se compra una mejora permanente en la Tienda del Comandante.
        /// Parámetros: upgradeId (string) — ID de la mejora comprada.
        /// </summary>
        [Signal] public delegate void PermanentUpgradePurchasedEventHandler(string upgradeId);

        // ─────────────────────────────────────────────
        // SEÑALES — GESTIÓN DE RUN
        // ─────────────────────────────────────────────

        /// <summary>
        /// Emitida cuando comienza un nuevo run roguelite.
        /// Parámetros: worldIndex (int) — mundo seleccionado.
        /// </summary>
        [Signal] public delegate void RunStartedEventHandler(int worldIndex);

        /// <summary>
        /// Emitida cuando termina un run (muerte del jugador o victoria).
        /// Parámetros: wasVictory (bool) — true si completó el mundo.
        ///             totalKills (int) — enemigos eliminados en el run.
        ///             wavesCleared (int) — oleadas completadas.
        ///             creditsEarned (int) — créditos ganados en el run.
        /// </summary>
        [Signal] public delegate void RunEndedEventHandler(bool wasVictory, int totalKills, int wavesCleared, int creditsEarned);
    }
}
