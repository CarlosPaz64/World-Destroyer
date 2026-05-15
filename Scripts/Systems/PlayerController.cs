using Godot;
using WorldDestroyer.Core;
using WorldDestroyer.Systems;

namespace WorldDestroyer.Player
{
    /// <summary>
    /// Controlador principal del jugador para World Destroyer.
    /// 
    /// RESPONSABILIDADES (SRP):
    /// - Captura input táctil de un solo dedo (portrait/vertical, mobile-first).
    /// - Gestiona el movimiento del jugador en la pantalla.
    /// - Delega el disparo automático a IWeaponSystem (no contiene lógica de armas).
    /// - Delega la gestión de vida a HealthComponent.
    /// 
    /// NO ES RESPONSABILIDAD DE ESTA CLASE:
    /// - La lógica de qué arma dispara ni cómo.
    /// - El cálculo de daño recibido.
    /// - La detección de colisiones con proyectiles enemigos.
    /// 
    /// CONFIGURACIÓN EN EL EDITOR DE GODOT:
    /// 1. Asignar un nodo HealthComponent como hijo con nombre "HealthComponent".
    /// 2. Asignar un nodo que implemente IWeaponSystem como hijo con nombre "WeaponSlot".
    /// 3. Configurar MoveSpeed, ScreenMargin y AutoFireEnabled desde el Inspector.
    /// 
    /// INPUT TÁCTIL (one-thumb):
    /// El jugador toca y arrastra en cualquier parte de la pantalla.
    /// El personaje se mueve en la dirección del arrastre relativo al punto de toque inicial.
    /// El radio del joystick virtual es configurable desde el Inspector.
    /// </summary>
    public partial class PlayerController : CharacterBody2D, IDamageable
    {
        // ─────────────────────────────────────────────
        // PROPIEDADES EXPORTADAS (Inspector de Godot)
        // ─────────────────────────────────────────────

        /// <summary>
        /// Velocidad de movimiento en píxeles por segundo.
        /// Valor base: 300. La meta-progresión puede incrementarlo.
        /// </summary>
        [Export] public float MoveSpeed { get; set; } = 300f;

        /// <summary>
        /// Margen mínimo de la pantalla que el jugador no puede cruzar (en píxeles).
        /// Evita que el jugador salga del área de juego.
        /// </summary>
        [Export] public float ScreenMargin { get; set; } = 32f;

        /// <summary>
        /// Activa el sistema de auto-disparo. True por defecto.
        /// Se desactiva durante cinemáticas o selección de power-up.
        /// </summary>
        [Export] public bool AutoFireEnabled { get; set; } = true;

        /// <summary>
        /// Radio del joystick virtual en píxeles.
        /// El movimiento es proporcional a la distancia del dedo al punto de origen.
        /// </summary>
        [Export] public float JoystickRadius { get; set; } = 80f;

        // ─────────────────────────────────────────────
        // DEPENDENCIAS INTERNAS (inyectadas en _Ready)
        // ─────────────────────────────────────────────

        private HealthComponent _health;
        private IWeaponSystem _weaponSystem;

        // ─────────────────────────────────────────────
        // ESTADO DEL INPUT TÁCTIL
        // ─────────────────────────────────────────────

        private Vector2 _touchStartPosition = Vector2.Zero;
        private int _activeTouchIndex = -1; // -1 = sin toque activo
        private bool _isTouching = false;

        // ─────────────────────────────────────────────
        // ESTADO DE MOVIMIENTO
        // ─────────────────────────────────────────────

        private Vector2 _moveDirection = Vector2.Zero;
        private Rect2 _screenBounds;

        // ─────────────────────────────────────────────
        // IMPLEMENTACIÓN IDamageable
        // ─────────────────────────────────────────────

        public float CurrentHealth => _health?.CurrentHealth ?? 0f;
        public float MaxHealth => _health?.MaxHealth ?? 0f;
        public bool IsAlive => _health != null && !_health.IsDead;

        // ─────────────────────────────────────────────
        // CICLO DE VIDA DE GODOT
        // ─────────────────────────────────────────────

        public override void _Ready()
        {
            // Obtiene dependencias de nodos hijos (inversión de dependencias)
            _health = GetNode<HealthComponent>("HealthComponent");
            _weaponSystem = GetNode<IWeaponSystem>("WeaponSlot");

            // Conecta la señal de muerte al manejador local
            _health.Died += OnPlayerDied;

            // Calcula los límites de la pantalla una sola vez
            UpdateScreenBounds();
        }

        public override void _PhysicsProcess(double delta)
        {
            // El orden importa: primero mover, luego disparar
            ProcessMovement();
            ClampToScreenBounds();

            if (AutoFireEnabled)
                ProcessAutoFire(delta);
        }

        public override void _Input(InputEvent inputEvent)
        {
            // Procesa eventos táctiles para el joystick virtual
            HandleTouchInput(inputEvent);
        }

        // ─────────────────────────────────────────────
        // MOVIMIENTO
        // ─────────────────────────────────────────────

        /// <summary>
        /// Aplica la dirección de movimiento calculada desde el input táctil o teclado.
        /// Usa MoveAndSlide() de CharacterBody2D para resolver colisiones con el entorno.
        /// </summary>
        private void ProcessMovement()
        {
            // Prioridad: táctil en móvil, teclado/gamepad en PC (fallback de desarrollo)
            Vector2 direction = _isTouching ? _moveDirection : GetKeyboardInput();
            Velocity = direction * MoveSpeed;
            MoveAndSlide();
        }

        /// <summary>
        /// Fallback de input por teclado para testing en el editor de Godot.
        /// No afecta el build final en móvil.
        /// </summary>
        private Vector2 GetKeyboardInput()
        {
            return Input.GetVector("ui_left", "ui_right", "ui_up", "ui_down");
        }

        /// <summary>
        /// Mantiene al jugador dentro de los límites visibles de la pantalla.
        /// Llamado después de MoveAndSlide() para corregir la posición.
        /// </summary>
        private void ClampToScreenBounds()
        {
            Vector2 pos = GlobalPosition;
            pos.X = Mathf.Clamp(pos.X, _screenBounds.Position.X, _screenBounds.End.X);
            pos.Y = Mathf.Clamp(pos.Y, _screenBounds.Position.Y, _screenBounds.End.Y);
            GlobalPosition = pos;
        }

        // ─────────────────────────────────────────────
        // INPUT TÁCTIL — JOYSTICK VIRTUAL ONE-THUMB
        // ─────────────────────────────────────────────

        /// <summary>
        /// Procesa eventos táctiles para implementar el joystick virtual de un dedo.
        /// 
        /// Lógica:
        /// - Al presionar: registra el punto de inicio del joystick.
        /// - Al arrastrar: calcula la dirección relativa al punto de inicio.
        /// - Al soltar: detiene el movimiento.
        /// 
        /// Solo rastrea el PRIMER dedo que toca la pantalla (índice 0).
        /// Dedos adicionales (para habilidades futuras) se manejarán en otro sistema.
        /// </summary>
        private void HandleTouchInput(InputEvent inputEvent)
        {
            if (inputEvent is InputEventScreenTouch touchEvent)
            {
                if (touchEvent.Pressed && _activeTouchIndex == -1)
                {
                    // Inicio del toque — registra posición de referencia del joystick
                    _activeTouchIndex = touchEvent.Index;
                    _touchStartPosition = touchEvent.Position;
                    _isTouching = true;
                }
                else if (!touchEvent.Pressed && touchEvent.Index == _activeTouchIndex)
                {
                    // Fin del toque — detiene el movimiento
                    _activeTouchIndex = -1;
                    _isTouching = false;
                    _moveDirection = Vector2.Zero;
                }
            }
            else if (inputEvent is InputEventScreenDrag dragEvent && dragEvent.Index == _activeTouchIndex)
            {
                // Arrastre activo — calcula dirección del joystick virtual
                Vector2 dragDelta = dragEvent.Position - _touchStartPosition;

                // Normaliza dentro del radio del joystick para movimiento proporcional
                if (dragDelta.Length() > JoystickRadius)
                    _moveDirection = dragDelta.Normalized();
                else
                    _moveDirection = dragDelta / JoystickRadius;
            }
        }

        // ─────────────────────────────────────────────
        // AUTO-DISPARO
        // ─────────────────────────────────────────────

        /// <summary>
        /// Delegación del disparo al IWeaponSystem.
        /// 
        /// PRINCIPIO SRP: PlayerController NO sabe nada del arma.
        /// Solo le dice "dispara hacia arriba" y el sistema de armas
        /// decide qué proyectil lanzar, a qué velocidad y con qué daño.
        /// 
        /// Dirección: siempre hacia arriba en el espacio local (pantalla portrait).
        /// El sistema de armas puede modificar esta dirección (ej: disparo triple).
        /// </summary>
        private void ProcessAutoFire(double delta)
        {
            if (_weaponSystem == null) return;

            _weaponSystem.Update(delta);

            if (_weaponSystem.CanFire)
                _weaponSystem.Fire(GlobalPosition, Vector2.Up);
        }

        // ─────────────────────────────────────────────
        // IMPLEMENTACIÓN IDamageable
        // ─────────────────────────────────────────────

        /// <inheritdoc/>
        public void TakeDamage(float amount, string sourceTag = "Unknown")
        {
            _health?.TakeDamage(amount, sourceTag);

            // Notifica al EventBus para que el HUD actualice la barra de vida
            EventBus.Instance?.EmitSignal(EventBus.SignalName.PlayerDamaged, amount);
        }

        /// <inheritdoc/>
        public void Heal(float amount)
        {
            _health?.Heal(amount);
            EventBus.Instance?.EmitSignal(EventBus.SignalName.PlayerHealed, amount);
        }

        // ─────────────────────────────────────────────
        // MANEJADORES DE SEÑALES
        // ─────────────────────────────────────────────

        /// <summary>
        /// Responde a la muerte del jugador.
        /// Desactiva el movimiento, el auto-disparo y notifica al EventBus.
        /// La lógica de Game Over la maneja RunManager al escuchar PlayerDied.
        /// </summary>
        private void OnPlayerDied()
        {
            AutoFireEnabled = false;
            _moveDirection = Vector2.Zero;
            Velocity = Vector2.Zero;

            EventBus.Instance?.EmitSignal(EventBus.SignalName.PlayerDied);
        }

        // ─────────────────────────────────────────────
        // UTILIDADES
        // ─────────────────────────────────────────────

        /// <summary>
        /// Calcula los límites de pantalla en coordenadas de mundo.
        /// Se recalcula al cambiar la resolución o rotación del dispositivo.
        /// </summary>
        private void UpdateScreenBounds()
        {
            var viewport = GetViewport();
            if (viewport == null) return;

            Vector2 screenSize = viewport.GetVisibleRect().Size;
            _screenBounds = new Rect2(
                ScreenMargin,
                ScreenMargin,
                screenSize.X - ScreenMargin * 2f,
                screenSize.Y - ScreenMargin * 2f
            );
        }

        /// <summary>
        /// Aplica una mejora permanente de velocidad desde la meta-progresión.
        /// Llamado por MetaProgressionSystem al comprar "Velocidad de Movimiento".
        /// </summary>
        /// <param name="bonusSpeed">Velocidad adicional en píxeles por segundo.</param>
        public void ApplySpeedUpgrade(float bonusSpeed)
        {
            MoveSpeed += bonusSpeed;
        }
    }
}
