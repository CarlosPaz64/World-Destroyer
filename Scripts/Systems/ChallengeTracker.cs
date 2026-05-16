using Godot;
using System.Collections.Generic;
<<<<<<< HEAD
using WorldDestroyer.Core;

namespace WorldDestroyer.Systems
{
	/// <summary>
	/// Sistema de seguimiento de desafíos por mundo.
	/// 
	/// RESPONSABILIDAD (SRP):
	/// Escucha el EventBus, actualiza contadores de kills por tipo de enemigo
	/// y detecta cuándo se completa un desafío para emitir la recompensa.
	/// 
	/// FLUJO:
	/// 1. Al matar un enemigo → EventBus emite EnemyKilled(worldTag, credits)
	/// 2. ChallengeTracker recibe la señal y actualiza el contador del desafío activo
	/// 3. Si se alcanza el objetivo → emite ChallengeCompleted y desbloquea la recompensa
	/// 4. El SaveSystem persiste el progreso entre sesiones
	/// 
	/// EJEMPLO DE DESAFÍO:
	///   ChallengeId: "swamp_challenge_01"
	///   Descripción: "Elimina 450 Reptilianos en El Pantano"
	///   WorldTag: "Swamp"
	///   TargetCount: 450
	///   RewardId: "weapon_plasma_rifle_xr7"
	/// 
	/// AUTOLOAD: Registrar como Singleton en Ajustes del Proyecto → Autoload.
	/// Nombre del nodo: "ChallengeTracker"
	/// </summary>
	public partial class ChallengeTracker : Node
	{
		// ─────────────────────────────────────────────
		// SINGLETON
		// ─────────────────────────────────────────────

		public static ChallengeTracker Instance { get; private set; }

		// ─────────────────────────────────────────────
		// DATOS DE DESAFÍOS (definidos en código por ahora,
		// migrar a Resources en fase de producción)
		// ─────────────────────────────────────────────

		/// <summary>
		/// Todos los desafíos del juego definidos estáticamente.
		/// El progreso se persiste en el SaveSystem.
		/// </summary>
		private readonly List<ChallengeDefinition> _allChallenges = new()
		{
			// ═══════ MUNDO 1: EL INFIERNO CARMESÍ ═══════
			new ChallengeDefinition("hell_01", "Hell",
				"Elimina 500 Demonios Menores", 500, "grenade_plasma"),
			new ChallengeDefinition("hell_02", "Hell",
				"Sobrevive 20 oleadas sin recibir daño", 20, "upgrade_steel_skin_1",
				ChallengeType.WavesSurvivedNoDamage),
			new ChallengeDefinition("hell_03", "Hell",
				"Derrota al Archidemon en menos de 90 segundos", 1, "skin_infernal_armor",
				ChallengeType.BossSpeedKill),

			// ═══════ MUNDO 2: EL PANTANO REPTILIANO ═══════
			new ChallengeDefinition("swamp_01", "Swamp",
				"Elimina 450 Reptilianos en El Pantano", 450, "weapon_plasma_rifle_xr7"),
			new ChallengeDefinition("swamp_02", "Swamp",
				"Completa 10 runs sin usar granadas", 10, "grenade_acid",
				ChallengeType.RunsWithoutGrenades),
			new ChallengeDefinition("swamp_03", "Swamp",
				"Mata 50 Reptilianos de élite (escamosos rojos)", 50, "skin_reptile_camo",
				ChallengeType.EliteKills),

			// ═══════ MUNDO 3: LA ESTEPA DE LOS LOBOS ═══════
			new ChallengeDefinition("steppe_01", "Steppe",
				"Elimina 600 Hombres Lobo", 600, "ammo_silver_bullets"),
			new ChallengeDefinition("steppe_02", "Steppe",
				"Sobrevive la Oleada Lunar (horda triple x2)", 2, "weapon_lunar_shotgun",
				ChallengeType.SpecialWaveSurvived),
			new ChallengeDefinition("steppe_03", "Steppe",
				"Derrota a Fenrir-X sin usar power-ups de HP", 1, "skin_lunar_hunter",
				ChallengeType.BossNoHealKill),

			// ═══════ MUNDO 4: LAS CAVERNAS ALIENÍGENAS ═══════
			new ChallengeDefinition("cave_01", "Cave",
				"Elimina 300 Trabajadores + 100 Soldados alienígenas", 400, "weapon_proton_cannon"),
			new ChallengeDefinition("cave_02", "Cave",
				"Destruye 15 Nidos alienígenas en 1 run", 15, "grenade_emp",
				ChallengeType.SpecialObjectDestroyed),
			new ChallengeDefinition("cave_03", "Cave",
				"Completa 5 runs en las Cavernas sin morir", 5, "skin_space_commander",
				ChallengeType.PerfectRuns),

			// ═══════ MUNDO 5: LA NECRÓPOLIS ZOMBIE ═══════
			new ChallengeDefinition("necropolis_01", "Necropolis",
				"Elimina 800 Zombies (acumulativo)", 800, "weapon_hellfire_flamethrower"),
			new ChallengeDefinition("necropolis_02", "Necropolis",
				"Sobrevive la Marea Zombie (30+ oleadas seguidas)", 30, "grenade_antipersonnel",
				ChallengeType.WavesSurvived),
			new ChallengeDefinition("necropolis_03", "Necropolis",
				"Mata 100 Zombies Mutantes de un solo golpe", 100, "skin_necro_exoskeleton",
				ChallengeType.OneHitKills),

			// ═══════ MUNDO 6: EL VACÍO SUPREMO ═══════
			new ChallengeDefinition("void_01", "Void",
				"Completa los 5 mundos en la misma sesión", 5, "weapon_divine_reaper",
				ChallengeType.WorldsInSession),
			new ChallengeDefinition("void_02", "Void",
				"Derrota al Dios del Vacío Aethon", 1, "title_void_breacher",
				ChallengeType.BossKill),
			new ChallengeDefinition("void_03", "Void",
				"Derrota a Aethon en dificultad LEGENDARIA", 1, "skin_divine_golden_armor",
				ChallengeType.LegendaryBossKill),
		};

		// ─────────────────────────────────────────────
		// ESTADO DE PROGRESO
		// ─────────────────────────────────────────────

		/// <summary>
		/// Progreso actual de cada desafío. Key: challengeId, Value: progreso actual.
		/// Se persiste en SaveSystem.
		/// </summary>
		private Dictionary<string, int> _progress = new();

		/// <summary>
		/// Set de IDs de desafíos ya completados. Se persiste en SaveSystem.
		/// Un desafío completado no puede "descompletarse".
		/// </summary>
		private HashSet<string> _completedChallenges = new();

		// ─────────────────────────────────────────────
		// CICLO DE VIDA
		// ─────────────────────────────────────────────

		public override void _Ready()
		{
			Instance = this;
			InitializeProgress();
			SubscribeToEvents();
		}

		public override void _ExitTree()
		{
			UnsubscribeFromEvents();
		}

		// ─────────────────────────────────────────────
		// MÉTODOS PÚBLICOS
		// ─────────────────────────────────────────────

		/// <summary>
		/// Devuelve el progreso actual de un desafío (0 a TargetCount).
		/// </summary>
		public int GetProgress(string challengeId)
		{
			return _progress.TryGetValue(challengeId, out int p) ? p : 0;
		}

		/// <summary>
		/// Devuelve si un desafío ya fue completado.
		/// </summary>
		public bool IsCompleted(string challengeId)
		{
			return _completedChallenges.Contains(challengeId);
		}

		/// <summary>
		/// Devuelve todos los desafíos de un mundo específico.
		/// Usado por la UI de Selección de Mundo para mostrar el progreso.
		/// </summary>
		public List<ChallengeDefinition> GetChallengesForWorld(string worldTag)
		{
			return _allChallenges.FindAll(c => c.WorldTag == worldTag);
		}

		// ─────────────────────────────────────────────
		// LISTENERS DE EVENTOS
		// ─────────────────────────────────────────────

		private void SubscribeToEvents()
		{
			var bus = EventBus.Instance;
			if (bus == null) return;

			bus.EnemyKilled += OnEnemyKilled;
			bus.WaveCompleted += OnWaveCompleted;
			bus.BossDefeated += OnBossDefeated;
			bus.RunEnded += OnRunEnded;
		}

		private void UnsubscribeFromEvents()
		{
			var bus = EventBus.Instance;
			if (bus == null) return;

			bus.EnemyKilled -= OnEnemyKilled;
			bus.WaveCompleted -= OnWaveCompleted;
			bus.BossDefeated -= OnBossDefeated;
			bus.RunEnded -= OnRunEnded;
		}

		/// <summary>
		/// Responde al kill de un enemigo. Actualiza todos los desafíos de tipo Kill
		/// que correspondan al WorldTag del enemigo.
		/// </summary>
		private void OnEnemyKilled(string worldTag, int creditReward)
		{
			foreach (var challenge in _allChallenges)
			{
				if (challenge.WorldTag != worldTag) continue;
				if (challenge.Type != ChallengeType.Kill) continue;
				if (_completedChallenges.Contains(challenge.Id)) continue;

				IncrementProgress(challenge, 1);
			}
		}

		private void OnWaveCompleted(int waveNumber)
		{
			// TODO: Actualizar desafíos de tipo WavesSurvived y WavesSurvivedNoDamage
		}

		private void OnBossDefeated(int worldIndex)
		{
			// TODO: Actualizar desafíos de tipo BossKill correspondientes al mundo
		}

		private void OnRunEnded(bool wasVictory, int totalKills, int wavesCleared, int creditsEarned)
		{
			// TODO: Actualizar desafíos de tipo RunsWithoutGrenades y PerfectRuns
		}

		// ─────────────────────────────────────────────
		// LÓGICA INTERNA
		// ─────────────────────────────────────────────

		private void InitializeProgress()
		{
			foreach (var challenge in _allChallenges)
			{
				if (!_progress.ContainsKey(challenge.Id))
					_progress[challenge.Id] = 0;
			}
			// TODO: Cargar progreso guardado desde SaveSystem
		}

		private void IncrementProgress(ChallengeDefinition challenge, int amount)
		{
			_progress[challenge.Id] = Mathf.Min(
				_progress[challenge.Id] + amount,
				challenge.TargetCount
			);

			if (_progress[challenge.Id] >= challenge.TargetCount)
				CompleteChallenge(challenge);
		}

		private void CompleteChallenge(ChallengeDefinition challenge)
		{
			if (_completedChallenges.Contains(challenge.Id)) return;

			_completedChallenges.Add(challenge.Id);
			GD.Print($"[ChallengeTracker] ¡Desafío completado! {challenge.Description} → Recompensa: {challenge.RewardId}");

			EventBus.Instance?.EmitSignal(
				EventBus.SignalName.ChallengeCompleted,
				challenge.Id,
				challenge.RewardId
			);

			// TODO: Persistir en SaveSystem
		}
	}

	// ─────────────────────────────────────────────
	// MODELOS
	// ─────────────────────────────────────────────

	/// <summary>Tipos de condición de un desafío.</summary>
	public enum ChallengeType
	{
		Kill,                   // Matar N enemigos del worldTag
		EliteKills,             // Matar N enemigos de élite
		WavesSurvived,          // Sobrevivir N oleadas
		WavesSurvivedNoDamage,  // Sobrevivir N oleadas sin recibir daño
		BossKill,               // Derrotar al boss del mundo
		BossSpeedKill,          // Derrotar al boss en tiempo límite
		BossNoHealKill,         // Derrotar al boss sin usar curación
		LegendaryBossKill,      // Derrotar al boss en dificultad Legendaria
		RunsWithoutGrenades,    // Completar N runs sin usar granadas
		PerfectRuns,            // Completar N runs sin morir
		SpecialWaveSurvived,    // Sobrevivir una oleada especial (lunar, etc.)
		SpecialObjectDestroyed, // Destruir N objetos especiales (nidos, etc.)
		OneHitKills,            // Matar N enemigos de un solo golpe
		WorldsInSession,        // Completar N mundos en la misma sesión
	}

	/// <summary>
	/// Definición inmutable de un desafío.
	/// </summary>
	public class ChallengeDefinition
	{
		public string Id { get; }
		public string WorldTag { get; }
		public string Description { get; }
		public int TargetCount { get; }
		public string RewardId { get; }
		public ChallengeType Type { get; }

		public ChallengeDefinition(string id, string worldTag, string description,
			int targetCount, string rewardId, ChallengeType type = ChallengeType.Kill)
		{
			Id = id;
			WorldTag = worldTag;
			Description = description;
			TargetCount = targetCount;
			RewardId = rewardId;
			Type = type;
		}
	}
=======

namespace WorldDestroyer.Systems
{
    /// <summary>
    /// Sistema de seguimiento de desafíos por mundo.
    /// 
    /// RESPONSABILIDAD (SRP):
    /// Escucha el EventBus, actualiza contadores de kills por tipo de enemigo
    /// y detecta cuándo se completa un desafío para emitir la recompensa.
    /// 
    /// FLUJO:
    /// 1. Al matar un enemigo → EventBus emite EnemyKilled(worldTag, credits)
    /// 2. ChallengeTracker recibe la señal y actualiza el contador del desafío activo
    /// 3. Si se alcanza el objetivo → emite ChallengeCompleted y desbloquea la recompensa
    /// 4. El SaveSystem persiste el progreso entre sesiones
    /// 
    /// EJEMPLO DE DESAFÍO:
    ///   ChallengeId: "swamp_challenge_01"
    ///   Descripción: "Elimina 450 Reptilianos en El Pantano"
    ///   WorldTag: "Swamp"
    ///   TargetCount: 450
    ///   RewardId: "weapon_plasma_rifle_xr7"
    /// 
    /// AUTOLOAD: Registrar como Singleton en Ajustes del Proyecto → Autoload.
    /// Nombre del nodo: "ChallengeTracker"
    /// </summary>
    public partial class ChallengeTracker : Node
    {
        // ─────────────────────────────────────────────
        // SINGLETON
        // ─────────────────────────────────────────────

        public static ChallengeTracker Instance { get; private set; }

        // ─────────────────────────────────────────────
        // DATOS DE DESAFÍOS (definidos en código por ahora,
        // migrar a Resources en fase de producción)
        // ─────────────────────────────────────────────

        /// <summary>
        /// Todos los desafíos del juego definidos estáticamente.
        /// El progreso se persiste en el SaveSystem.
        /// </summary>
        private readonly List<ChallengeDefinition> _allChallenges = new()
        {
            // ═══════ MUNDO 1: EL INFIERNO CARMESÍ ═══════
            new ChallengeDefinition("hell_01", "Hell",
                "Elimina 500 Demonios Menores", 500, "grenade_plasma"),
            new ChallengeDefinition("hell_02", "Hell",
                "Sobrevive 20 oleadas sin recibir daño", 20, "upgrade_steel_skin_1",
                ChallengeType.WavesSurvivedNoDamage),
            new ChallengeDefinition("hell_03", "Hell",
                "Derrota al Archidemon en menos de 90 segundos", 1, "skin_infernal_armor",
                ChallengeType.BossSpeedKill),

            // ═══════ MUNDO 2: EL PANTANO REPTILIANO ═══════
            new ChallengeDefinition("swamp_01", "Swamp",
                "Elimina 450 Reptilianos en El Pantano", 450, "weapon_plasma_rifle_xr7"),
            new ChallengeDefinition("swamp_02", "Swamp",
                "Completa 10 runs sin usar granadas", 10, "grenade_acid",
                ChallengeType.RunsWithoutGrenades),
            new ChallengeDefinition("swamp_03", "Swamp",
                "Mata 50 Reptilianos de élite (escamosos rojos)", 50, "skin_reptile_camo",
                ChallengeType.EliteKills),

            // ═══════ MUNDO 3: LA ESTEPA DE LOS LOBOS ═══════
            new ChallengeDefinition("steppe_01", "Steppe",
                "Elimina 600 Hombres Lobo", 600, "ammo_silver_bullets"),
            new ChallengeDefinition("steppe_02", "Steppe",
                "Sobrevive la Oleada Lunar (horda triple x2)", 2, "weapon_lunar_shotgun",
                ChallengeType.SpecialWaveSurvived),
            new ChallengeDefinition("steppe_03", "Steppe",
                "Derrota a Fenrir-X sin usar power-ups de HP", 1, "skin_lunar_hunter",
                ChallengeType.BossNoHealKill),

            // ═══════ MUNDO 4: LAS CAVERNAS ALIENÍGENAS ═══════
            new ChallengeDefinition("cave_01", "Cave",
                "Elimina 300 Trabajadores + 100 Soldados alienígenas", 400, "weapon_proton_cannon"),
            new ChallengeDefinition("cave_02", "Cave",
                "Destruye 15 Nidos alienígenas en 1 run", 15, "grenade_emp",
                ChallengeType.SpecialObjectDestroyed),
            new ChallengeDefinition("cave_03", "Cave",
                "Completa 5 runs en las Cavernas sin morir", 5, "skin_space_commander",
                ChallengeType.PerfectRuns),

            // ═══════ MUNDO 5: LA NECRÓPOLIS ZOMBIE ═══════
            new ChallengeDefinition("necropolis_01", "Necropolis",
                "Elimina 800 Zombies (acumulativo)", 800, "weapon_hellfire_flamethrower"),
            new ChallengeDefinition("necropolis_02", "Necropolis",
                "Sobrevive la Marea Zombie (30+ oleadas seguidas)", 30, "grenade_antipersonnel",
                ChallengeType.WavesSurvived),
            new ChallengeDefinition("necropolis_03", "Necropolis",
                "Mata 100 Zombies Mutantes de un solo golpe", 100, "skin_necro_exoskeleton",
                ChallengeType.OneHitKills),

            // ═══════ MUNDO 6: EL VACÍO SUPREMO ═══════
            new ChallengeDefinition("void_01", "Void",
                "Completa los 5 mundos en la misma sesión", 5, "weapon_divine_reaper",
                ChallengeType.WorldsInSession),
            new ChallengeDefinition("void_02", "Void",
                "Derrota al Dios del Vacío Aethon", 1, "title_void_breacher",
                ChallengeType.BossKill),
            new ChallengeDefinition("void_03", "Void",
                "Derrota a Aethon en dificultad LEGENDARIA", 1, "skin_divine_golden_armor",
                ChallengeType.LegendaryBossKill),
        };

        // ─────────────────────────────────────────────
        // ESTADO DE PROGRESO
        // ─────────────────────────────────────────────

        /// <summary>
        /// Progreso actual de cada desafío. Key: challengeId, Value: progreso actual.
        /// Se persiste en SaveSystem.
        /// </summary>
        private Dictionary<string, int> _progress = new();

        /// <summary>
        /// Set de IDs de desafíos ya completados. Se persiste en SaveSystem.
        /// Un desafío completado no puede "descompletarse".
        /// </summary>
        private HashSet<string> _completedChallenges = new();

        // ─────────────────────────────────────────────
        // CICLO DE VIDA
        // ─────────────────────────────────────────────

        public override void _Ready()
        {
            Instance = this;
            InitializeProgress();
            SubscribeToEvents();
        }

        public override void _ExitTree()
        {
            UnsubscribeFromEvents();
        }

        // ─────────────────────────────────────────────
        // MÉTODOS PÚBLICOS
        // ─────────────────────────────────────────────

        /// <summary>
        /// Devuelve el progreso actual de un desafío (0 a TargetCount).
        /// </summary>
        public int GetProgress(string challengeId)
        {
            return _progress.TryGetValue(challengeId, out int p) ? p : 0;
        }

        /// <summary>
        /// Devuelve si un desafío ya fue completado.
        /// </summary>
        public bool IsCompleted(string challengeId)
        {
            return _completedChallenges.Contains(challengeId);
        }

        /// <summary>
        /// Devuelve todos los desafíos de un mundo específico.
        /// Usado por la UI de Selección de Mundo para mostrar el progreso.
        /// </summary>
        public List<ChallengeDefinition> GetChallengesForWorld(string worldTag)
        {
            return _allChallenges.FindAll(c => c.WorldTag == worldTag);
        }

        // ─────────────────────────────────────────────
        // LISTENERS DE EVENTOS
        // ─────────────────────────────────────────────

        private void SubscribeToEvents()
        {
            var bus = EventBus.Instance;
            if (bus == null) return;

            bus.EnemyKilled += OnEnemyKilled;
            bus.WaveCompleted += OnWaveCompleted;
            bus.BossDefeated += OnBossDefeated;
            bus.RunEnded += OnRunEnded;
        }

        private void UnsubscribeFromEvents()
        {
            var bus = EventBus.Instance;
            if (bus == null) return;

            bus.EnemyKilled -= OnEnemyKilled;
            bus.WaveCompleted -= OnWaveCompleted;
            bus.BossDefeated -= OnBossDefeated;
            bus.RunEnded -= OnRunEnded;
        }

        /// <summary>
        /// Responde al kill de un enemigo. Actualiza todos los desafíos de tipo Kill
        /// que correspondan al WorldTag del enemigo.
        /// </summary>
        private void OnEnemyKilled(string worldTag, int creditReward)
        {
            foreach (var challenge in _allChallenges)
            {
                if (challenge.WorldTag != worldTag) continue;
                if (challenge.Type != ChallengeType.Kill) continue;
                if (_completedChallenges.Contains(challenge.Id)) continue;

                IncrementProgress(challenge, 1);
            }
        }

        private void OnWaveCompleted(int waveNumber)
        {
            // TODO: Actualizar desafíos de tipo WavesSurvived y WavesSurvivedNoDamage
        }

        private void OnBossDefeated(int worldIndex)
        {
            // TODO: Actualizar desafíos de tipo BossKill correspondientes al mundo
        }

        private void OnRunEnded(bool wasVictory, int totalKills, int wavesCleared, int creditsEarned)
        {
            // TODO: Actualizar desafíos de tipo RunsWithoutGrenades y PerfectRuns
        }

        // ─────────────────────────────────────────────
        // LÓGICA INTERNA
        // ─────────────────────────────────────────────

        private void InitializeProgress()
        {
            foreach (var challenge in _allChallenges)
            {
                if (!_progress.ContainsKey(challenge.Id))
                    _progress[challenge.Id] = 0;
            }
            // TODO: Cargar progreso guardado desde SaveSystem
        }

        private void IncrementProgress(ChallengeDefinition challenge, int amount)
        {
            _progress[challenge.Id] = Mathf.Min(
                _progress[challenge.Id] + amount,
                challenge.TargetCount
            );

            if (_progress[challenge.Id] >= challenge.TargetCount)
                CompleteChallenge(challenge);
        }

        private void CompleteChallenge(ChallengeDefinition challenge)
        {
            if (_completedChallenges.Contains(challenge.Id)) return;

            _completedChallenges.Add(challenge.Id);
            GD.Print($"[ChallengeTracker] ¡Desafío completado! {challenge.Description} → Recompensa: {challenge.RewardId}");

            EventBus.Instance?.EmitSignal(
                EventBus.SignalName.ChallengeCompleted,
                challenge.Id,
                challenge.RewardId
            );

            // TODO: Persistir en SaveSystem
        }
    }

    // ─────────────────────────────────────────────
    // MODELOS
    // ─────────────────────────────────────────────

    /// <summary>Tipos de condición de un desafío.</summary>
    public enum ChallengeType
    {
        Kill,                   // Matar N enemigos del worldTag
        EliteKills,             // Matar N enemigos de élite
        WavesSurvived,          // Sobrevivir N oleadas
        WavesSurvivedNoDamage,  // Sobrevivir N oleadas sin recibir daño
        BossKill,               // Derrotar al boss del mundo
        BossSpeedKill,          // Derrotar al boss en tiempo límite
        BossNoHealKill,         // Derrotar al boss sin usar curación
        LegendaryBossKill,      // Derrotar al boss en dificultad Legendaria
        RunsWithoutGrenades,    // Completar N runs sin usar granadas
        PerfectRuns,            // Completar N runs sin morir
        SpecialWaveSurvived,    // Sobrevivir una oleada especial (lunar, etc.)
        SpecialObjectDestroyed, // Destruir N objetos especiales (nidos, etc.)
        OneHitKills,            // Matar N enemigos de un solo golpe
        WorldsInSession,        // Completar N mundos en la misma sesión
    }

    /// <summary>
    /// Definición inmutable de un desafío.
    /// </summary>
    public class ChallengeDefinition
    {
        public string Id { get; }
        public string WorldTag { get; }
        public string Description { get; }
        public int TargetCount { get; }
        public string RewardId { get; }
        public ChallengeType Type { get; }

        public ChallengeDefinition(string id, string worldTag, string description,
            int targetCount, string rewardId, ChallengeType type = ChallengeType.Kill)
        {
            Id = id;
            WorldTag = worldTag;
            Description = description;
            TargetCount = targetCount;
            RewardId = rewardId;
            Type = type;
        }
    }
>>>>>>> 6e50d2c991f1bc3e66f6144f43bbdc37a0515c20
}
