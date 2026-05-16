using Godot;
using WorldDestroyer.Core;
using WorldDestroyer.Systems;

namespace WorldDestroyer.Player
{
	/// <summary>
	/// Controlador principal del jugador para World Destroyer (2.5D top-down).
	/// 
	/// RESPONSABILIDADES (SRP):
	/// - Captura input táctil de un solo dedo (portrait/vertical, mobile-first).
	/// - Gestiona el movimiento del jugador en el plano XZ (mundo 3D top-down).
	/// - Delega el disparo automático a IWeaponSystem.
	/// - Delega la gestión de vida a HealthComponent.
	/// 
	/// NOTA 2.5D:
	/// El jugador se mueve en los ejes X y Z. El eje Y es la altura y no se modifica.
	/// El input táctil (coordenadas de pantalla 2D) se convierte a direcciones 3D XZ.
	/// </summary>
	public partial class PlayerController : CharacterBody3D, IDamageable
	{
		// ─────────────────────────────────────────────
		// PROPIEDADES EXPORTADAS (Inspector de Godot)
		// ─────────────────────────────────────────────

		/// <summary>Velocidad de movimiento en unidades por segundo.</summary>
		[Export] public float MoveSpeed { get; set; } = 5f;

		/// <summary>Activa el auto-disparo. Se desactiva en menús y cinemáticas.</summary>
		[Export] public bool AutoFireEnabled { get; set; } = true;

		/// <summary>Radio del joystick virtual en píxeles de pantalla.</summary>
		[Export] public float JoystickRadius { get; set; } = 80f;

		// ─────────────────────────────────────────────
		// DEPENDENCIAS INTERNAS
		// ─────────────────────────────────────────────

		private HealthComponent _health;
		private IWeaponSystem _weaponSystem;

		// ─────────────────────────────────────────────
		// ESTADO DEL INPUT TÁCTIL
		// Las coordenadas táctiles son siempre 2D (píxeles de pantalla)
		// ─────────────────────────────────────────────

		private Vector2 _touchStartPosition = Vector2.Zero;
		private int _activeTouchIndex = -1;
		private bool _isTouching = false;

		// ─────────────────────────────────────────────
		// ESTADO DE MOVIMIENTO
		// La dirección es 3D porque el jugador vive en el mundo 3D
		// ─────────────────────────────────────────────

		private Vector3 _moveDirection = Vector3.Zero;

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
			_health = GetNode<HealthComponent>("HealthComponent");
			_health.Died += OnPlayerDied;

			// WeaponSlot es opcional hasta que creemos el sistema de armas
			// _weaponSystem = GetNode<IWeaponSystem>("WeaponSlot");
			
			// Elimina cualquier efecto de gravedad en el motor de física
			MotionMode = MotionModeEnum.Floating;
		}

		public override void _PhysicsProcess(double delta)
		{
			ProcessMovement();

			if (AutoFireEnabled)
				ProcessAutoFire(delta);
		}

		public override void _Input(InputEvent inputEvent)
		{
			HandleTouchInput(inputEvent);
		}

		// ─────────────────────────────────────────────
		// MOVIMIENTO
		// ─────────────────────────────────────────────

		/// <summary>
		/// Aplica la dirección de movimiento al CharacterBody3D.
		/// Prioriza input táctil en móvil, usa teclado como fallback en PC.
		/// </summary>
		private void ProcessMovement()
		{
			Vector3 direction = _isTouching ? _moveDirection : GetKeyboardInput();
			
			// Preserva la velocidad Y actual (puede ser 0 en Floating, pero es la práctica correcta)
			float currentY = Velocity.Y;
			
			// Solo modifica X y Z — nunca Y
			Velocity = new Vector3(
				direction.X * MoveSpeed,
				currentY,
				direction.Z * MoveSpeed
			);
			
			MoveAndSlide();
			
			// Fuerza Y a 0 después del slide — elimina cualquier acumulación de física
			Velocity = new Vector3(Velocity.X, 0f, Velocity.Z);
			
			// Pin de posición Y como respaldo adicional
			Vector3 pos = GlobalPosition;
			pos.Y = 1f;
			GlobalPosition = pos;
			
		}
		/// <summary>
		/// Input de teclado para testing en el editor.
		/// Convierte el input 2D (X, Y de teclado) a 3D (X, 0, Z del mundo).
		/// </summary>
		private Vector3 GetKeyboardInput()
		{
			Vector2 input = Input.GetVector("ui_left", "ui_right", "ui_up", "ui_down");
			return new Vector3(input.X, 0f, input.Y);
		}

		// ─────────────────────────────────────────────
		// INPUT TÁCTIL — JOYSTICK VIRTUAL ONE-THUMB
		// ─────────────────────────────────────────────

		/// <summary>
		/// Joystick virtual de un solo dedo.
		/// El jugador toca y arrastra — el personaje sigue la dirección del arrastre.
		/// Las coordenadas táctiles son 2D (pantalla) y se convierten a 3D (mundo).
		/// </summary>
		private void HandleTouchInput(InputEvent inputEvent)
		{
			if (inputEvent is InputEventScreenTouch touchEvent)
			{
				if (touchEvent.Pressed && _activeTouchIndex == -1)
				{
					_activeTouchIndex = touchEvent.Index;
					_touchStartPosition = touchEvent.Position;
					_isTouching = true;
				}
				else if (!touchEvent.Pressed && touchEvent.Index == _activeTouchIndex)
				{
					_activeTouchIndex = -1;
					_isTouching = false;
					_moveDirection = Vector3.Zero;
				}
			}
			else if (inputEvent is InputEventScreenDrag dragEvent
					 && dragEvent.Index == _activeTouchIndex)
			{
				// dragDelta es 2D (píxeles de pantalla)
				Vector2 dragDelta = dragEvent.Position - _touchStartPosition;

				// Convierte a dirección 3D: X de pantalla → X del mundo, Y de pantalla → Z del mundo
				if (dragDelta.Length() > JoystickRadius)
				{
					Vector2 norm = dragDelta.Normalized();
					_moveDirection = new Vector3(norm.X, 0f, norm.Y);
				}
				else
				{
					_moveDirection = new Vector3(
						dragDelta.X / JoystickRadius,
						0f,
						dragDelta.Y / JoystickRadius
					);
				}
			}
		}

		// ─────────────────────────────────────────────
		// AUTO-DISPARO
		// ─────────────────────────────────────────────

		/// <summary>
		/// Delega el disparo al IWeaponSystem.
		/// En 3D top-down, el jugador siempre dispara hacia "adelante" (Vector3.Back
		/// porque en Godot 3D la cámara mira hacia -Z).
		/// </summary>
		private void ProcessAutoFire(double delta)
		{
			if (_weaponSystem == null) return;

			_weaponSystem.Update(delta);

			if (_weaponSystem.CanFire)
				_weaponSystem.Fire(GlobalPosition, Vector3.Back);
		}

		// ─────────────────────────────────────────────
		// IMPLEMENTACIÓN IDamageable
		// ─────────────────────────────────────────────

		public void TakeDamage(float amount, string sourceTag = "Unknown")
		{
			_health?.TakeDamage(amount, sourceTag);
			EventBus.Instance?.EmitSignal(EventBus.SignalName.PlayerDamaged, amount);
		}

		public void Heal(float amount)
		{
			_health?.Heal(amount);
			EventBus.Instance?.EmitSignal(EventBus.SignalName.PlayerHealed, amount);
		}

		// ─────────────────────────────────────────────
		// MANEJADORES DE SEÑALES
		// ─────────────────────────────────────────────

		private void OnPlayerDied()
		{
			AutoFireEnabled = false;
			_moveDirection = Vector3.Zero;
			Velocity = Vector3.Zero;
			EventBus.Instance?.EmitSignal(EventBus.SignalName.PlayerDied);
		}

		// ─────────────────────────────────────────────
		// META-PROGRESIÓN
		// ─────────────────────────────────────────────

		/// <summary>
		/// Aplica mejora permanente de velocidad desde la Tienda del Comandante.
		/// </summary>
		public void ApplySpeedUpgrade(float bonusSpeed)
		{
			MoveSpeed += bonusSpeed;
		}
	}
}
