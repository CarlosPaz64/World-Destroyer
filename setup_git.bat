@echo off
REM ============================================================
REM setup_git.bat — World Destroyer
REM Ejecutar UNA SOLA VEZ desde la carpeta raíz del proyecto Godot
REM ============================================================

echo.
echo ============================================================
echo   WORLD DESTROYER — Configuracion de Git + GitHub
echo ============================================================
echo.

REM Verifica que Git esté instalado
git --version >nul 2>&1
IF %ERRORLEVEL% NEQ 0 (
    echo [ERROR] Git no encontrado. Instala Git desde https://git-scm.com
    pause
    exit /b 1
)

REM Inicializa el repositorio Git
echo [1/6] Inicializando repositorio Git...
git init
echo.

REM Configura la rama principal como 'main'
echo [2/6] Configurando rama principal como 'main'...
git checkout -b main
echo.

REM Añade todos los archivos del proyecto
echo [3/6] Añadiendo archivos del proyecto...
git add .
echo.

REM Primer commit
echo [4/6] Creando commit inicial...
git commit -m "feat(init): initial World Destroyer project structure

- Godot 4.6 Mono + C# (.NET 9)
- Core interfaces: IWeaponSystem, IDamageable
- EventBus (Autoload singleton con todas las senales del juego)
- HealthComponent (SRP, compatible con hordas)
- PlayerController (one-thumb joystick virtual, auto-fire)
- EnemyStatData (Godot Resource, OCP)
- HallOfFameManager (online/offline con cache local)
- ChallengeTracker (18 desafios en 6 mundos)
- ObjectPool<T> (rendimiento con hordas masivas)
- hall_of_fame.json (ranking de donadores en GitHub)
- Documentacion completa: README + ARCHITECTURE.md
- .gitignore optimizado para Godot 4 + C#"
echo.

REM Conecta al repositorio remoto en GitHub
echo [5/6] Conectando con GitHub...
git remote add origin https://github.com/CarlosPaz64/World-Destroyer.git
echo.

REM Sube el código a GitHub
echo [6/6] Subiendo codigo a GitHub...
git push -u origin main
echo.

echo ============================================================
echo   Listo! Tu proyecto esta en GitHub:
echo   https://github.com/CarlosPaz64/World-Destroyer
echo ============================================================
echo.
pause
