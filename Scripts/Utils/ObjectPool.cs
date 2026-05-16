using Godot;
using System;
using System.Collections.Generic;

namespace WorldDestroyer.Utils
{
<<<<<<< HEAD
	/// <summary>
	/// Pool genérico de objetos para reutilizar nodos de Godot sin instanciar/destruir.
	/// 
	/// PROBLEMA QUE RESUELVE:
	/// En World Destroyer hay hordas de hasta 200 enemigos simultáneos.
	/// Instanciar y destruir nodos en cada oleada genera:
	/// - GC pressure (Garbage Collector de .NET pausando el juego)
	/// - Stutters visibles en móvil de gama media
	/// 
	/// SOLUCIÓN:
	/// Pre-instanciar N nodos al inicio del run y reciclarlos.
	/// Un enemigo "muerto" no se destruye — se desactiva y vuelve al pool.
	/// La próxima oleada lo "renacienta" reposicionándolo y reseteando sus stats.
	/// 
	/// PRINCIPIO KISS:
	/// API mínima: Get() para obtener del pool, Return() para devolver.
	/// 
	/// USO:
	///   // En HordeManager._Ready():
	///   _demonPool = new ObjectPool&lt;BaseEnemy&gt;(demonScene, parentNode, initialSize: 50);
	///
	///   // Al spawnear un enemigo:
	///   BaseEnemy enemy = _demonPool.Get();
	///   enemy.Initialize(statData, waveNumber);
	///   enemy.GlobalPosition = spawnPosition;
	///
	///   // Cuando el enemigo muere (en BaseEnemy.OnDied()):
	///   _demonPool.Return(this);
	/// </summary>
	/// <typeparam name="T">Tipo del nodo a poolear. Debe heredar de Node.</typeparam>
	public class ObjectPool<T> where T : Node2D
	{
		// ─────────────────────────────────────────────
		// ESTADO
		// ─────────────────────────────────────────────

		private readonly PackedScene _scene;
		private readonly Node _parent;
		private readonly Queue<T> _available = new();
		private readonly HashSet<T> _inUse = new();
		private readonly int _maxSize;

		// ─────────────────────────────────────────────
		// PROPIEDADES PÚBLICAS
		// ─────────────────────────────────────────────

		/// <summary>Número de objetos actualmente en uso (fuera del pool).</summary>
		public int ActiveCount => _inUse.Count;

		/// <summary>Número de objetos disponibles en el pool.</summary>
		public int AvailableCount => _available.Count;

		/// <summary>Total de objetos gestionados por este pool (activos + disponibles).</summary>
		public int TotalCount => _inUse.Count + _available.Count;

		// ─────────────────────────────────────────────
		// CONSTRUCTOR
		// ─────────────────────────────────────────────

		/// <summary>
		/// Crea un nuevo ObjectPool y pre-instancia los objetos iniciales.
		/// </summary>
		/// <param name="scene">PackedScene del objeto a poolear.</param>
		/// <param name="parent">Nodo padre donde se añadirán las instancias.</param>
		/// <param name="initialSize">Número de instancias a pre-crear. Recomendado: 50 por tipo de enemigo.</param>
		/// <param name="maxSize">Límite máximo del pool. Evita consumo excesivo de memoria.</param>
		public ObjectPool(PackedScene scene, Node parent, int initialSize = 50, int maxSize = 200)
		{
			_scene = scene ?? throw new ArgumentNullException(nameof(scene));
			_parent = parent ?? throw new ArgumentNullException(nameof(parent));
			_maxSize = maxSize;

			// Pre-instancia los objetos iniciales
			Prewarm(initialSize);
		}

		// ─────────────────────────────────────────────
		// API PÚBLICA
		// ─────────────────────────────────────────────

		/// <summary>
		/// Obtiene un objeto del pool, listo para ser usado.
		/// Si el pool está vacío y no se ha alcanzado el máximo, crea uno nuevo.
		/// Si se alcanzó el máximo, devuelve null — el HordeManager debe manejarlo.
		/// </summary>
		/// <returns>Instancia disponible del tipo T, o null si el pool está lleno.</returns>
		public T Get()
		{
			T instance;

			if (_available.Count > 0)
			{
				instance = _available.Dequeue();
			}
			else if (TotalCount < _maxSize)
			{
				// Expande el pool dinámicamente si hay margen
				instance = InstantiateNew();
				GD.Print($"[ObjectPool<{typeof(T).Name}>] Expansión dinámica. Total: {TotalCount + 1}");
			}
			else
			{
				GD.PrintErr($"[ObjectPool<{typeof(T).Name}>] Pool lleno ({_maxSize}). Considera aumentar maxSize.");
				return null;
			}

			// Activa el objeto antes de entregarlo
			instance.SetProcess(true);
			instance.SetPhysicsProcess(true);
			instance.Visible = true;

			_inUse.Add(instance);
			return instance;
		}

		/// <summary>
		/// Devuelve un objeto al pool para ser reutilizado.
		/// Desactiva el objeto sin destruirlo — sin GC, sin stutter.
		/// </summary>
		/// <param name="instance">La instancia a devolver. Debe haber sido obtenida con Get().</param>
		public void Return(T instance)
		{
			if (instance == null) return;
			if (!_inUse.Contains(instance))
			{
				GD.PrintErr($"[ObjectPool] Intentando devolver un objeto que no está en uso: {instance.Name}");
				return;
			}

			// Desactiva el objeto sin destruirlo
			instance.SetProcess(false);
			instance.SetPhysicsProcess(false);
			instance.Visible = false;

			// Mueve fuera de la pantalla para evitar colisiones fantasma
			if (instance is Node2D node2D)
				node2D.GlobalPosition = new Vector2(-9999f, -9999f);

			_inUse.Remove(instance);
			_available.Enqueue(instance);
		}

		/// <summary>
		/// Devuelve TODOS los objetos activos al pool.
		/// Usado al terminar un run (Game Over o victoria) para limpiar la escena.
		/// </summary>
		public void ReturnAll()
		{
			// Copia a lista temporal porque Return() modifica _inUse
			var activeList = new List<T>(_inUse);
			foreach (var instance in activeList)
				Return(instance);

			GD.Print($"[ObjectPool<{typeof(T).Name}>] ReturnAll() completado. Disponibles: {_available.Count}");
		}

		/// <summary>
		/// Destruye todos los objetos del pool y libera memoria.
		/// Llamado solo al cambiar de escena completamente (no entre runs).
		/// </summary>
		public void Dispose()
		{
			ReturnAll();

			while (_available.Count > 0)
			{
				T instance = _available.Dequeue();
				instance.QueueFree();
			}
		}

		// ─────────────────────────────────────────────
		// MÉTODOS PRIVADOS
		// ─────────────────────────────────────────────

		/// <summary>
		/// Pre-crea N instancias del pool en estado desactivado.
		/// Se ejecuta una sola vez en el constructor.
		/// </summary>
		private void Prewarm(int count)
		{
			for (int i = 0; i < count; i++)
			{
				T instance = InstantiateNew();
				Return(instance); // Empieza en el pool (desactivado)
			}

			GD.Print($"[ObjectPool<{typeof(T).Name}>] Prewarm completado. {count} objetos listos.");
		}

		/// <summary>
		/// Instancia un nuevo objeto desde la PackedScene y lo añade al nodo padre.
		/// </summary>
		private T InstantiateNew()
		{
			var node = _scene.Instantiate<T>();
			_parent.AddChild(node);
			return node;
		}
	}
=======
    /// <summary>
    /// Pool genérico de objetos para reutilizar nodos de Godot sin instanciar/destruir.
    /// 
    /// PROBLEMA QUE RESUELVE:
    /// En World Destroyer hay hordas de hasta 200 enemigos simultáneos.
    /// Instanciar y destruir nodos en cada oleada genera:
    /// - GC pressure (Garbage Collector de .NET pausando el juego)
    /// - Stutters visibles en móvil de gama media
    /// 
    /// SOLUCIÓN:
    /// Pre-instanciar N nodos al inicio del run y reciclarlos.
    /// Un enemigo "muerto" no se destruye — se desactiva y vuelve al pool.
    /// La próxima oleada lo "renacienta" reposicionándolo y reseteando sus stats.
    /// 
    /// PRINCIPIO KISS:
    /// API mínima: Get() para obtener del pool, Return() para devolver.
    /// 
    /// USO:
    ///   // En HordeManager._Ready():
    ///   _demonPool = new ObjectPool&lt;BaseEnemy&gt;(demonScene, parentNode, initialSize: 50);
    ///
    ///   // Al spawnear un enemigo:
    ///   BaseEnemy enemy = _demonPool.Get();
    ///   enemy.Initialize(statData, waveNumber);
    ///   enemy.GlobalPosition = spawnPosition;
    ///
    ///   // Cuando el enemigo muere (en BaseEnemy.OnDied()):
    ///   _demonPool.Return(this);
    /// </summary>
    /// <typeparam name="T">Tipo del nodo a poolear. Debe heredar de Node.</typeparam>
    public class ObjectPool<T> where T : Node
    {
        // ─────────────────────────────────────────────
        // ESTADO
        // ─────────────────────────────────────────────

        private readonly PackedScene _scene;
        private readonly Node _parent;
        private readonly Queue<T> _available = new();
        private readonly HashSet<T> _inUse = new();
        private readonly int _maxSize;

        // ─────────────────────────────────────────────
        // PROPIEDADES PÚBLICAS
        // ─────────────────────────────────────────────

        /// <summary>Número de objetos actualmente en uso (fuera del pool).</summary>
        public int ActiveCount => _inUse.Count;

        /// <summary>Número de objetos disponibles en el pool.</summary>
        public int AvailableCount => _available.Count;

        /// <summary>Total de objetos gestionados por este pool (activos + disponibles).</summary>
        public int TotalCount => _inUse.Count + _available.Count;

        // ─────────────────────────────────────────────
        // CONSTRUCTOR
        // ─────────────────────────────────────────────

        /// <summary>
        /// Crea un nuevo ObjectPool y pre-instancia los objetos iniciales.
        /// </summary>
        /// <param name="scene">PackedScene del objeto a poolear.</param>
        /// <param name="parent">Nodo padre donde se añadirán las instancias.</param>
        /// <param name="initialSize">Número de instancias a pre-crear. Recomendado: 50 por tipo de enemigo.</param>
        /// <param name="maxSize">Límite máximo del pool. Evita consumo excesivo de memoria.</param>
        public ObjectPool(PackedScene scene, Node parent, int initialSize = 50, int maxSize = 200)
        {
            _scene = scene ?? throw new ArgumentNullException(nameof(scene));
            _parent = parent ?? throw new ArgumentNullException(nameof(parent));
            _maxSize = maxSize;

            // Pre-instancia los objetos iniciales
            Prewarm(initialSize);
        }

        // ─────────────────────────────────────────────
        // API PÚBLICA
        // ─────────────────────────────────────────────

        /// <summary>
        /// Obtiene un objeto del pool, listo para ser usado.
        /// Si el pool está vacío y no se ha alcanzado el máximo, crea uno nuevo.
        /// Si se alcanzó el máximo, devuelve null — el HordeManager debe manejarlo.
        /// </summary>
        /// <returns>Instancia disponible del tipo T, o null si el pool está lleno.</returns>
        public T Get()
        {
            T instance;

            if (_available.Count > 0)
            {
                instance = _available.Dequeue();
            }
            else if (TotalCount < _maxSize)
            {
                // Expande el pool dinámicamente si hay margen
                instance = InstantiateNew();
                GD.Print($"[ObjectPool<{typeof(T).Name}>] Expansión dinámica. Total: {TotalCount + 1}");
            }
            else
            {
                GD.PrintErr($"[ObjectPool<{typeof(T).Name}>] Pool lleno ({_maxSize}). Considera aumentar maxSize.");
                return null;
            }

            // Activa el objeto antes de entregarlo
            instance.SetProcess(true);
            instance.SetPhysicsProcess(true);
            instance.Visible = true;

            _inUse.Add(instance);
            return instance;
        }

        /// <summary>
        /// Devuelve un objeto al pool para ser reutilizado.
        /// Desactiva el objeto sin destruirlo — sin GC, sin stutter.
        /// </summary>
        /// <param name="instance">La instancia a devolver. Debe haber sido obtenida con Get().</param>
        public void Return(T instance)
        {
            if (instance == null) return;
            if (!_inUse.Contains(instance))
            {
                GD.PrintErr($"[ObjectPool] Intentando devolver un objeto que no está en uso: {instance.Name}");
                return;
            }

            // Desactiva el objeto sin destruirlo
            instance.SetProcess(false);
            instance.SetPhysicsProcess(false);
            instance.Visible = false;

            // Mueve fuera de la pantalla para evitar colisiones fantasma
            if (instance is Node2D node2D)
                node2D.GlobalPosition = new Vector2(-9999f, -9999f);

            _inUse.Remove(instance);
            _available.Enqueue(instance);
        }

        /// <summary>
        /// Devuelve TODOS los objetos activos al pool.
        /// Usado al terminar un run (Game Over o victoria) para limpiar la escena.
        /// </summary>
        public void ReturnAll()
        {
            // Copia a lista temporal porque Return() modifica _inUse
            var activeList = new List<T>(_inUse);
            foreach (var instance in activeList)
                Return(instance);

            GD.Print($"[ObjectPool<{typeof(T).Name}>] ReturnAll() completado. Disponibles: {_available.Count}");
        }

        /// <summary>
        /// Destruye todos los objetos del pool y libera memoria.
        /// Llamado solo al cambiar de escena completamente (no entre runs).
        /// </summary>
        public void Dispose()
        {
            ReturnAll();

            while (_available.Count > 0)
            {
                T instance = _available.Dequeue();
                instance.QueueFree();
            }
        }

        // ─────────────────────────────────────────────
        // MÉTODOS PRIVADOS
        // ─────────────────────────────────────────────

        /// <summary>
        /// Pre-crea N instancias del pool en estado desactivado.
        /// Se ejecuta una sola vez en el constructor.
        /// </summary>
        private void Prewarm(int count)
        {
            for (int i = 0; i < count; i++)
            {
                T instance = InstantiateNew();
                Return(instance); // Empieza en el pool (desactivado)
            }

            GD.Print($"[ObjectPool<{typeof(T).Name}>] Prewarm completado. {count} objetos listos.");
        }

        /// <summary>
        /// Instancia un nuevo objeto desde la PackedScene y lo añade al nodo padre.
        /// </summary>
        private T InstantiateNew()
        {
            var node = _scene.Instantiate<T>();
            _parent.AddChild(node);
            return node;
        }
    }
>>>>>>> 6e50d2c991f1bc3e66f6144f43bbdc37a0515c20
}
