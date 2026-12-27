using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

using PCCare.UI.Views;

namespace PCCare.UI
{
    public partial class MainWindow : Window
    {
        // Vistas de la aplicación.
        private readonly DashboardView _dashboardView;
        private readonly HardwareView _hardwareView;
        private readonly HistoryView _historyView;
        private readonly UsbHistoryView _usbHistoryView;

        // Colores del menú.
        private readonly Brush _selectedBackground =
            new SolidColorBrush(
                Color.FromRgb(40, 58, 85));

        private readonly Brush _normalBackground =
            Brushes.Transparent;

        private readonly Brush _selectedForeground =
            new SolidColorBrush(
                Color.FromRgb(96, 165, 250));

        private readonly Brush _normalForeground =
            new SolidColorBrush(
                Color.FromRgb(220, 229, 242));

        public MainWindow()
        {
            InitializeComponent();

            // Creamos las vistas.
            _dashboardView = new DashboardView();
            _hardwareView = new HardwareView();
            _historyView = new HistoryView();
            _usbHistoryView = new UsbHistoryView();
            // Pantalla inicial.
            NavigateToDashboard();

        }

        /// <summary>
        /// Restablece el aspecto de los botones del menú.
        /// </summary>
        private void ResetMenuSelection()
        {
            BtnDashboard.Background = _normalBackground;
            BtnDashboard.Foreground = _normalForeground;

            BtnHardware.Background = _normalBackground;
            BtnHardware.Foreground = _normalForeground;

            BtnHistory.Background = _normalBackground;
            BtnHistory.Foreground = _normalForeground;

            // Historial USB
            BtnUsbHistory.Background = _normalBackground;
            BtnUsbHistory.Foreground = _normalForeground;
        }


        /// <summary>
        /// Marca visualmente el botón seleccionado.
        /// </summary>
        private void SelectMenuButton(Button button)
        {
            ResetMenuSelection();

            button.Background = _selectedBackground;
            button.Foreground = _selectedForeground;
        }

        /// <summary>
        /// Muestra el Dashboard.
        /// </summary>
        private void NavigateToDashboard()
        {
            MainContent.Content = _dashboardView;

            SelectMenuButton(BtnDashboard);
        }

        /// <summary>
        /// Muestra el inventario de hardware.
        /// </summary>
        private void NavigateToHardware()
        {
            MainContent.Content = _hardwareView;

            SelectMenuButton(BtnHardware);
        }

        /// <summary>
        /// Evento del botón Panel principal.
        /// </summary>
        private void Dashboard_Click(
            object sender,
            RoutedEventArgs e)
        {
            NavigateToDashboard();
        }

        /// <summary>
        /// Evento del botón Información del equipo.
        /// </summary>
        private void Hardware_Click(
            object sender,
            RoutedEventArgs e)
        {
            NavigateToHardware();
        }

        /// <summary>
        /// Abre el historial de inventarios.
        /// </summary>
        private void History_Click(
            object sender,
            RoutedEventArgs e)
        {
            MainContent.Content = _historyView;

            SelectMenuButton(BtnHistory);
        }

        /// <summary>
        /// Abre el historial USB y selecciona
        /// su botón en el menú lateral.
        /// </summary>
        private void UsbHistory_Click(
            object sender,
            RoutedEventArgs e)
        {
            MainContent.Content = _usbHistoryView;

            SelectMenuButton(BtnUsbHistory);
        }

    }
}