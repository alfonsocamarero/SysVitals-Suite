using System;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Windows;

using PCCare.Data.Database;
using PCCare.UI.Windows;

namespace PCCare.UI
{
    /// <summary>
    /// Punto de entrada de SysVitals Suite.
    ///
    /// Gestiona:
    /// - Pantalla de presentación.
    /// - Inicialización de SQLite.
    /// - Apertura de la ventana principal.
    /// - Cierre controlado de la aplicación.
    /// </summary>
    public partial class App : Application
    {
        // Tiempo mínimo de presentación del Splash.
        private const int MinimumSplashTimeMs = 2000;

        /// <summary>
        /// Se ejecuta cuando arranca la aplicación.
        /// </summary>
        protected override async void OnStartup(
            StartupEventArgs e)
        {
            base.OnStartup(e);

            // Evitamos que WPF cierre automáticamente
            // la aplicación durante el cambio de ventanas.
            ShutdownMode = ShutdownMode.OnExplicitShutdown;

            SplashWindow? splash = null;

            try
            {
                // ==========================================
                // 1. MOSTRAR SPLASH
                // ==========================================

                Stopwatch startupTimer = Stopwatch.StartNew();

                splash = new SplashWindow();

                MainWindow = splash;

                splash.Show();

                // Permitimos que WPF procese el dibujo.
                await Task.Yield();

                // ==========================================
                // 2. INICIALIZAR SQLITE
                // ==========================================

                splash.SetStatus(
                    "Inicializando base de datos...");

                DatabaseManager database = new();

                // Ejecutamos la inicialización fuera
                // del hilo de la interfaz.
                await Task.Run(
                    () => database.InitializeAsync()
                                  .GetAwaiter()
                                  .GetResult());

                // ==========================================
                // 3. PREPARAR INTERFAZ
                // ==========================================

                splash.SetStatus(
                    "Preparando SysVitals Suite...");

                await Task.Yield();

                // ==========================================
                // 4. RESPETAR TIEMPO MÍNIMO
                // ==========================================

                long elapsedMs = startupTimer.ElapsedMilliseconds;

                int remainingMs = (int)Math.Max(
                    0,
                    MinimumSplashTimeMs - elapsedMs);

                if (remainingMs > 0)
                {
                    splash.SetStatus(
                        "Iniciando SysVitals Suite...");

                    await Task.Delay(remainingMs);
                }

                // ==========================================
                // 5. MOSTRAR VENTANA PRINCIPAL
                // ==========================================

                PCCare.UI.MainWindow mainWindow = new();

                mainWindow.Title = "SysVitals Suite";

                MainWindow = mainWindow;

                ShutdownMode = ShutdownMode.OnMainWindowClose;

                mainWindow.Show();

                // ==========================================
                // 6. CERRAR SPLASH
                // ==========================================

                splash.Close();
            }
            catch (Exception ex)
            {
                // Mostramos toda la cadena de excepciones
                // para facilitar el diagnóstico.
                string errorDetails = ex.ToString();

                Debug.WriteLine(errorDetails);

                MessageBox.Show(
                    "No se ha podido iniciar SysVitals Suite.\n\n" +
                    errorDetails,
                    "Error de inicialización",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);

                Shutdown();
            }
        }
    }
}
