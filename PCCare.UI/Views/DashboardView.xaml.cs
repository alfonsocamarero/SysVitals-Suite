using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

using PCCare.Hardware.Models;
using PCCare.Hardware.Services;

namespace PCCare.UI.Views
{
    /// <summary>
    /// Panel principal de PC Care Manager.
    ///
    /// Muestra la información básica del ordenador.
    /// </summary>
    public partial class DashboardView : UserControl
    {
        // Servicio encargado de consultar el hardware.
        private readonly HardwareDetector _hardwareDetector;

        public DashboardView()
        {
            InitializeComponent();

            // Creamos el detector.
            _hardwareDetector = new HardwareDetector();

            // Ejecutaremos la detección cuando
            // el control se haya cargado.
            Loaded += DashboardView_Loaded;
        }

        /// <summary>
        /// Se ejecuta cuando el Dashboard aparece en pantalla.
        /// </summary>
        private async void DashboardView_Loaded(
            object sender,
            RoutedEventArgs e)
        {
            // Evitamos ejecutar el análisis varias veces
            // si WPF vuelve a cargar el control.
            Loaded -= DashboardView_Loaded;

            await LoadHardwareInformationAsync();
        }

        /// <summary>
        /// Obtiene la información del hardware
        /// sin bloquear la interfaz gráfica.
        /// </summary>
        private async Task LoadHardwareInformationAsync()
        {
            try
            {
                // Mostramos el estado inicial.
                TxtOperatingSystem.Text = "Detectando...";
                TxtProcessor.Text = "Detectando...";
                TxtMemory.Text = "Detectando...";
                TxtGraphics.Text = "Detectando...";

                // Ejecutamos las consultas WMI
                // en un hilo de trabajo.
                HardwareInfo info = await Task.Run(
                    () => _hardwareDetector.Detect());

                // Al finalizar Task.Run, la continuación
                // vuelve al hilo de la interfaz WPF.
                UpdateHardwareInformation(info);
            }
            catch (Exception ex)
            {
                TxtOperatingSystem.Text = "Error";
                TxtProcessor.Text = "Error";
                TxtMemory.Text = "Error";
                TxtGraphics.Text = "Error";

                MessageBox.Show(
                    $"No se ha podido obtener la información del hardware.\n\n{ex.Message}",
                    "PC Care Manager",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
            }
        }

        /// <summary>
        /// Actualiza las tarjetas del Dashboard
        /// con la información obtenida.
        /// </summary>
        private void UpdateHardwareInformation(HardwareInfo info)
        {
            // Sistema operativo
            TxtOperatingSystem.Text = info.OperatingSystem;

            // Procesador
            TxtProcessor.Text = info.Processor;

            // Memoria RAM
            if (info.TotalMemoryBytes > 0)
            {
                double memoryGB =
                    info.TotalMemoryBytes / 1024.0 / 1024.0 / 1024.0;

                TxtMemory.Text = $"{memoryGB:F1} GB";
            }
            else
            {
                TxtMemory.Text = "No disponible";
            }

            // Tarjeta gráfica
            TxtGraphics.Text = info.GraphicsCard;
        }
    }
}