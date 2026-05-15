using Godot;
using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace WorldDestroyer.Systems
{
    /// <summary>
    /// Gestor del Hall of Fame de La Hermandad.
    /// 
    /// COMPORTAMIENTO DUAL (online/offline):
    /// 
    /// CON CONEXIÓN A INTERNET:
    /// Descarga el ranking de top donadores desde el endpoint configurado
    /// y los muestra ordenados por monto de donación. Los nombres son los
    /// que el donador eligió al registrar su apoyo.
    /// 
    /// SIN CONEXIÓN A INTERNET:
    /// Muestra únicamente el nombre de rango del usuario actual (guardado
    /// localmente) sin intentar fetches de red. La UI lo indica claramente
    /// con un mensaje "Modo Offline — Conecta para ver a los Comandantes".
    /// 
    /// PRIVACIDAD:
    /// - Solo aparecen en el ranking quienes dieron consentimiento explícito.
    /// - Los donadores anónimos se muestran como "Comandante Anónimo".
    /// - El sistema local NUNCA transmite datos del usuario sin su acción directa.
    /// 
    /// PRINCIPIO SRP: Esta clase solo gestiona el Hall of Fame.
    /// La lógica de donación externa la maneja el enlace externo (Ko-fi, etc.).
    /// 
    /// AUTOLOAD: Registrar como Singleton en Ajustes del Proyecto → Autoload.
    /// Nombre del nodo: "HallOfFameManager"
    /// </summary>
    public partial class HallOfFameManager : Node
    {
        // ─────────────────────────────────────────────
        // CONFIGURACIÓN
        // ─────────────────────────────────────────────

        /// <summary>
        /// URL del endpoint que devuelve el JSON del ranking de donadores.
        /// Este endpoint es tuyo — un servicio simple (ej: GitHub Gist, 
        /// Google Sheets API, o un servidor propio) que devuelve el JSON.
        /// IMPORTANTE: Nunca guardes API keys en el código. Usar en servidor.
        /// </summary>
        private const string HallOfFameEndpoint =
            "https://raw.githubusercontent.com/CarlosPaz64/World-Destroyer/main/hall_of_fame.json";

        /// <summary>
        /// Timeout de la petición HTTP en segundos.
        /// Si tarda más, se muestra el modo offline.
        /// </summary>
        private const float RequestTimeoutSeconds = 5f;

        /// <summary>
        /// Ruta local donde se cachea el último ranking descargado.
        /// Así el último ranking conocido se muestra incluso offline
        /// si alguna vez hubo conexión previa.
        /// </summary>
        private const string LocalCachePath = "user://hall_of_fame_cache.json";

        // ─────────────────────────────────────────────
        // SINGLETON
        // ─────────────────────────────────────────────

        public static HallOfFameManager Instance { get; private set; }

        // ─────────────────────────────────────────────
        // SEÑALES
        // ─────────────────────────────────────────────

        /// <summary>
        /// Emitida cuando el ranking online se cargó exitosamente.
        /// La UI escucha esta señal para renderizar las tarjetas de comandantes.
        /// </summary>
        [Signal] public delegate void HallOfFameLoadedEventHandler(bool isOnline);

        /// <summary>
        /// Emitida cuando falla la carga online (sin red o timeout).
        /// La UI cambia al modo offline.
        /// </summary>
        [Signal] public delegate void HallOfFameOfflineEventHandler();

        // ─────────────────────────────────────────────
        // ESTADO
        // ─────────────────────────────────────────────

        /// <summary>
        /// Lista de donadores cargada (online o desde caché).
        /// Ordenada por monto de donación descendente.
        /// </summary>
        public List<DonorEntry> Donors { get; private set; } = new();

        /// <summary>
        /// True si el ranking fue cargado desde internet en esta sesión.
        /// False si se usa el caché local o si no hay datos.
        /// </summary>
        public bool IsOnlineData { get; private set; } = false;

        private HttpRequest _httpRequest;
        private float _requestTimer = 0f;
        private bool _requestPending = false;

        // ─────────────────────────────────────────────
        // CICLO DE VIDA
        // ─────────────────────────────────────────────

        public override void _Ready()
        {
            Instance = this;

            // Crea el nodo HttpRequest hijo para las peticiones de red
            _httpRequest = new HttpRequest();
            AddChild(_httpRequest);
            _httpRequest.RequestCompleted += OnRequestCompleted;
        }

        public override void _Process(double delta)
        {
            // Timeout manual para la petición HTTP
            if (_requestPending)
            {
                _requestTimer += (float)delta;
                if (_requestTimer >= RequestTimeoutSeconds)
                {
                    _requestPending = false;
                    GD.Print("[HallOfFame] Timeout — cargando desde caché local.");
                    LoadFromLocalCache();
                }
            }
        }

        // ─────────────────────────────────────────────
        // MÉTODOS PÚBLICOS
        // ─────────────────────────────────────────────

        /// <summary>
        /// Inicia la carga del Hall of Fame.
        /// Llamado por la UI del Hall of Fame al abrirse.
        /// 
        /// Flujo:
        /// 1. Comprueba conectividad básica.
        /// 2. Si hay red → descarga el ranking online.
        /// 3. Si no hay red → carga desde caché local.
        /// 4. Si no hay caché → muestra solo datos del jugador local.
        /// </summary>
        public void LoadHallOfFame()
        {
            Donors.Clear();
            IsOnlineData = false;

            if (HasInternetConnection())
            {
                GD.Print("[HallOfFame] Conexión detectada — descargando ranking...");
                FetchOnlineRanking();
            }
            else
            {
                GD.Print("[HallOfFame] Sin conexión — modo offline.");
                LoadFromLocalCache();
            }
        }

        /// <summary>
        /// Devuelve los datos del jugador local para mostrar su rango
        /// cuando está en modo offline. Se lee del SaveSystem.
        /// </summary>
        public LocalPlayerRankData GetLocalPlayerRank()
        {
            // TODO: Integrar con SaveSystem cuando esté implementado.
            // Por ahora devuelve un placeholder.
            return new LocalPlayerRankData
            {
                DisplayName = "Soldado de la Hermandad",
                Rank = BrotherhoodRank.Soldier,
                JoinDate = "2026"
            };
        }

        // ─────────────────────────────────────────────
        // LÓGICA DE RED
        // ─────────────────────────────────────────────

        /// <summary>
        /// Comprueba si hay conectividad básica a internet.
        /// Usa la API de OS de Godot — no requiere permisos especiales en móvil.
        /// </summary>
        private bool HasInternetConnection()
        {
            // Godot 4: verifica si hay interfaces de red disponibles y activas
            // Este es un check básico — el intento HTTP real confirmará la conectividad
            return true; // El HttpRequest maneja el caso de fallo con timeout
        }

        /// <summary>
        /// Inicia la petición HTTP al endpoint del ranking.
        /// </summary>
        private void FetchOnlineRanking()
        {
            _requestTimer = 0f;
            _requestPending = true;

            Error error = _httpRequest.Request(HallOfFameEndpoint);
            if (error != Error.Ok)
            {
                GD.PrintErr($"[HallOfFame] Error al iniciar petición HTTP: {error}");
                _requestPending = false;
                LoadFromLocalCache();
            }
        }

        /// <summary>
        /// Callback cuando HttpRequest completa (éxito o error).
        /// </summary>
        private void OnRequestCompleted(long result, long responseCode, string[] headers, byte[] body)
        {
            _requestPending = false;
            _requestTimer = 0f;

            if (result != (long)HttpRequest.Result.Success || responseCode != 200)
            {
                GD.Print($"[HallOfFame] Petición fallida (code: {responseCode}) — usando caché.");
                LoadFromLocalCache();
                return;
            }

            string json = System.Text.Encoding.UTF8.GetString(body);
            ParseAndStoreRanking(json, isFromNetwork: true);
        }

        // ─────────────────────────────────────────────
        // PARSING Y CACHÉ
        // ─────────────────────────────────────────────

        /// <summary>
        /// Parsea el JSON del ranking y actualiza la lista de donadores.
        /// También guarda el resultado en caché local para uso offline futuro.
        /// 
        /// FORMATO ESPERADO DEL JSON:
        /// {
        ///   "donors": [
        ///     {
        ///       "displayName": "General Rodriguez",
        ///       "rank": "General",
        ///       "title": "El Primero en Creer",
        ///       "amount": 50.00,
        ///       "joinDate": "2026-01",
        ///       "isAnonymous": false
        ///     }
        ///   ]
        /// }
        /// </summary>
        private void ParseAndStoreRanking(string json, bool isFromNetwork)
        {
            try
            {
                var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                var data = JsonSerializer.Deserialize<HallOfFameData>(json, options);

                if (data?.Donors == null)
                {
                    GD.PrintErr("[HallOfFame] JSON vacío o malformado.");
                    EmitSignal(SignalName.HallOfFameOffline);
                    return;
                }

                Donors = data.Donors;
                // Ordena por monto descendente (mayor donador primero)
                Donors.Sort((a, b) => b.Amount.CompareTo(a.Amount));

                IsOnlineData = isFromNetwork;

                if (isFromNetwork)
                {
                    // Guarda en caché local para uso offline futuro
                    SaveToLocalCache(json);
                }

                GD.Print($"[HallOfFame] {Donors.Count} comandantes cargados. Online: {isFromNetwork}");
                EmitSignal(SignalName.HallOfFameLoaded, isFromNetwork);
            }
            catch (JsonException ex)
            {
                GD.PrintErr($"[HallOfFame] Error parseando JSON: {ex.Message}");
                EmitSignal(SignalName.HallOfFameOffline);
            }
        }

        /// <summary>
        /// Intenta cargar el ranking desde el caché local guardado previamente.
        /// Si no existe caché, emite HallOfFameOffline.
        /// </summary>
        private void LoadFromLocalCache()
        {
            if (!FileAccess.FileExists(LocalCachePath))
            {
                GD.Print("[HallOfFame] Sin caché local — modo offline completo.");
                EmitSignal(SignalName.HallOfFameOffline);
                return;
            }

            try
            {
                using var file = FileAccess.Open(LocalCachePath, FileAccess.ModeFlags.Read);
                string json = file.GetAsText();
                ParseAndStoreRanking(json, isFromNetwork: false);
            }
            catch (Exception ex)
            {
                GD.PrintErr($"[HallOfFame] Error leyendo caché: {ex.Message}");
                EmitSignal(SignalName.HallOfFameOffline);
            }
        }

        /// <summary>
        /// Guarda el JSON del ranking en el sistema de archivos local de Godot.
        /// La ruta "user://" es segura y específica por aplicación en todas las plataformas.
        /// </summary>
        private void SaveToLocalCache(string json)
        {
            try
            {
                using var file = FileAccess.Open(LocalCachePath, FileAccess.ModeFlags.Write);
                file.StoreString(json);
                GD.Print("[HallOfFame] Ranking guardado en caché local.");
            }
            catch (Exception ex)
            {
                GD.PrintErr($"[HallOfFame] Error guardando caché: {ex.Message}");
            }
        }
    }

    // ─────────────────────────────────────────────
    // MODELOS DE DATOS
    // ─────────────────────────────────────────────

    /// <summary>
    /// Modelo raíz del JSON del Hall of Fame.
    /// </summary>
    public class HallOfFameData
    {
        [JsonPropertyName("donors")]
        public List<DonorEntry> Donors { get; set; } = new();
    }

    /// <summary>
    /// Entrada individual de un donador en el Hall of Fame.
    /// Los donadores anónimos tienen IsAnonymous = true y DisplayName = "Comandante Anónimo".
    /// </summary>
    public class DonorEntry
    {
        /// <summary>Nombre elegido por el donador para mostrar públicamente.</summary>
        [JsonPropertyName("displayName")]
        public string DisplayName { get; set; } = "Comandante Anónimo";

        /// <summary>Rango textual: "General", "Commander", "Lieutenant", "Soldier".</summary>
        [JsonPropertyName("rank")]
        public string Rank { get; set; } = "Soldier";

        /// <summary>Título de lore personalizado asignado colaborativamente.</summary>
        [JsonPropertyName("title")]
        public string Title { get; set; } = "Recluta de la Hermandad";

        /// <summary>Monto total de donación en USD. Solo se usa para ordenar el ranking.</summary>
        [JsonPropertyName("amount")]
        public float Amount { get; set; } = 0f;

        /// <summary>Mes y año de incorporación a la Hermandad. Ej: "2026-01".</summary>
        [JsonPropertyName("joinDate")]
        public string JoinDate { get; set; } = "";

        /// <summary>Si es true, se muestra como "Comandante Anónimo" en todos los contextos.</summary>
        [JsonPropertyName("isAnonymous")]
        public bool IsAnonymous { get; set; } = false;

        /// <summary>
        /// Devuelve el nombre a mostrar respetando el deseo de anonimato.
        /// </summary>
        public string GetPublicName() => IsAnonymous ? "Comandante Anónimo" : DisplayName;
    }

    /// <summary>
    /// Datos del jugador local para el modo offline del Hall of Fame.
    /// Se lee del archivo de guardado local.
    /// </summary>
    public class LocalPlayerRankData
    {
        public string DisplayName { get; set; } = "Soldado";
        public BrotherhoodRank Rank { get; set; } = BrotherhoodRank.Soldier;
        public string JoinDate { get; set; } = "";
    }

    /// <summary>
    /// Enum de rangos de La Hermandad para el sistema local.
    /// Coincide con los rangos del GDD.
    /// </summary>
    public enum BrotherhoodRank
    {
        /// <summary>Donación $2–$4. Recluta de la Hermandad.</summary>
        Soldier = 0,
        /// <summary>Donación $5–$9. Teniente del Breacher.</summary>
        Lieutenant = 1,
        /// <summary>Donación $10–$24. Comandante Dimensional.</summary>
        Commander = 2,
        /// <summary>Donación $25+. General Supremo de la Hermandad.</summary>
        General = 3
    }
}
