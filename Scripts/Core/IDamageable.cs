namespace WorldDestroyer.Core
{
    /// <summary>
    /// Contrato para cualquier entidad que pueda recibir daño en el juego.
    /// 
    /// PRINCIPIO SOLID — ISP (Interface Segregation):
    /// Separado de IWeaponSystem para que los enemigos implementen IDamageable
    /// sin necesidad de implementar lógica de disparo.
    /// 
    /// PRINCIPIO SOLID — LSP (Liskov Substitution):
    /// El sistema de proyectiles siempre llama a TakeDamage() sobre IDamageable.
    /// No importa si el objetivo es un Demonio, un Hombre Lobo o el Boss final —
    /// el proyectil los trata de forma idéntica a través de esta interfaz.
    /// 
    /// Implementado por: Player, BaseEnemy, BossBase.
    /// </summary>
    public interface IDamageable
    {
        /// <summary>
        /// Salud actual de la entidad. Solo lectura desde el exterior.
        /// </summary>
        float CurrentHealth { get; }

        /// <summary>
        /// Salud máxima de la entidad.
        /// </summary>
        float MaxHealth { get; }

        /// <summary>
        /// Indica si la entidad sigue viva (CurrentHealth > 0).
        /// </summary>
        bool IsAlive { get; }

        /// <summary>
        /// Aplica daño a la entidad.
        /// Internamente notifica a HealthComponent que emite las señales correspondientes.
        /// </summary>
        /// <param name="amount">Cantidad de daño a aplicar. Debe ser positivo.</param>
        /// <param name="sourceTag">Etiqueta de la fuente de daño (ej: "Bullet", "Explosion", "DoT").</param>
        void TakeDamage(float amount, string sourceTag = "Unknown");

        /// <summary>
        /// Aplica curación a la entidad, sin superar MaxHealth.
        /// </summary>
        /// <param name="amount">Cantidad de vida a restaurar. Debe ser positivo.</param>
        void Heal(float amount);
    }
}
