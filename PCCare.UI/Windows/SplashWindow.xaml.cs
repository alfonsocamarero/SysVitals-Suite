using System.Windows;

namespace PCCare.UI.Windows
{
    /// <summary>
    /// Ventana de presentación de SysVitals Suite.
    ///
    /// Muestra el estado de inicialización
    /// de los componentes de la aplicación.
    /// </summary>
    public partial class SplashWindow : Window
    {
        public SplashWindow()
        {
            InitializeComponent();
        }

        /// <summary>
        /// Actualiza el mensaje mostrado durante el arranque.
        /// </summary>
        public void SetStatus(string message)
        {
            TxtStartupStatus.Text = message;
        }
    }
}