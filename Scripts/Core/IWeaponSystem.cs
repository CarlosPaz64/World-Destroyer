using Godot;

namespace WorldDestroyer.Core
{
<<<<<<< HEAD
	/// <summary>
	/// Contrato principal para cualquier sistema de armas del juego.
	/// 
	/// PRINCIPIO SOLID — ISP (Interface Segregation):
	/// Esta interfaz define ÚNICAMENTE las operaciones esenciales de un arma.
	/// Cualquier arma concreta (pistola, rifle, lanzallamas) implementa esta interfaz
	/// sin verse forzada a implementar métodos que no le corresponden.
	/// 
	/// PRINCIPIO SOLID — DIP (Dependency Inversion):
	/// PlayerController depende de IWeaponSystem, nunca de una clase concreta.
	/// Esto permite intercambiar armas sin modificar el controlador del jugador.
	/// </summary>
	public interface IWeaponSystem
	{
		/// <summary>
		/// Indica si el arma está lista para disparar (cooldown terminado).
		/// </summary>
		bool CanFire { get; }

		/// <summary>
		/// Indica si el arma está actualmente activa/equipada.
		/// </summary>
		bool IsActive { get; }

		/// <summary>
		/// Nombre del arma para mostrar en UI y logs.
		/// </summary>
		string WeaponName { get; }

		/// <summary>
		/// Ejecuta el disparo del arma en la posición y dirección dadas.
		/// Llamado por el sistema de auto-disparo del PlayerController.
		/// </summary>
		/// <param name="origin">Posición de origen del proyectil (boca del arma).</param>
		/// <param name="direction">Dirección normalizada del disparo.</param>
		void Fire(Vector3 origin, Vector3 direction);

		/// <summary>
		/// Actualiza el estado interno del arma (cooldown, animaciones).
		/// Llamado cada frame desde _PhysicsProcess del portador.
		/// </summary>
		/// <param name="delta">Tiempo transcurrido desde el último frame en segundos.</param>
		void Update(double delta);

		/// <summary>
		/// Resetea el estado del arma al inicio de un nuevo run roguelite.
		/// Limpia munición, cooldowns y modificadores temporales de power-ups.
		/// </summary>
		void Reset();
	}
=======
    /// <summary>
    /// Contrato principal para cualquier sistema de armas del juego.
    /// 
    /// PRINCIPIO SOLID — ISP (Interface Segregation):
    /// Esta interfaz define ÚNICAMENTE las operaciones esenciales de un arma.
    /// Cualquier arma concreta (pistola, rifle, lanzallamas) implementa esta interfaz
    /// sin verse forzada a implementar métodos que no le corresponden.
    /// 
    /// PRINCIPIO SOLID — DIP (Dependency Inversion):
    /// PlayerController depende de IWeaponSystem, nunca de una clase concreta.
    /// Esto permite intercambiar armas sin modificar el controlador del jugador.
    /// </summary>
    public interface IWeaponSystem
    {
        /// <summary>
        /// Indica si el arma está lista para disparar (cooldown terminado).
        /// </summary>
        bool CanFire { get; }

        /// <summary>
        /// Indica si el arma está actualmente activa/equipada.
        /// </summary>
        bool IsActive { get; }

        /// <summary>
        /// Nombre del arma para mostrar en UI y logs.
        /// </summary>
        string WeaponName { get; }

        /// <summary>
        /// Ejecuta el disparo del arma en la posición y dirección dadas.
        /// Llamado por el sistema de auto-disparo del PlayerController.
        /// </summary>
        /// <param name="origin">Posición de origen del proyectil (boca del arma).</param>
        /// <param name="direction">Dirección normalizada del disparo.</param>
        void Fire(Vector2 origin, Vector2 direction);

        /// <summary>
        /// Actualiza el estado interno del arma (cooldown, animaciones).
        /// Llamado cada frame desde _PhysicsProcess del portador.
        /// </summary>
        /// <param name="delta">Tiempo transcurrido desde el último frame en segundos.</param>
        void Update(double delta);

        /// <summary>
        /// Resetea el estado del arma al inicio de un nuevo run roguelite.
        /// Limpia munición, cooldowns y modificadores temporales de power-ups.
        /// </summary>
        void Reset();
    }
>>>>>>> 6e50d2c991f1bc3e66f6144f43bbdc37a0515c20
}
