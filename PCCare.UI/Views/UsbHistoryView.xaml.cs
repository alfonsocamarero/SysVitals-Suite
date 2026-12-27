using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

using PCCare.Data.Database;
using PCCare.Data.Repositories;

namespace PCCare.UI.Views
{
    /// <summary>
    /// Consulta el registro histórico USB.
    /// </summary>
    public partial class UsbHistoryView : UserControl
    {
        private readonly UsbDeviceRepository _repository;

        private List<UsbDeviceRecord> _devices = new();

        // Dispositivo seleccionado en el historial.
        private UsbDeviceRecord? _selectedDevice;

        public UsbHistoryView()
        {
            InitializeComponent();

            DatabaseManager database = new();

            _repository = new UsbDeviceRepository(database);

            Loaded += UsbHistoryView_Loaded;
        }

        /// <summary>
        /// Actualiza el panel de detalles USB.
        /// </summary>
        private void ShowSelectedDevice()
        {
            if (_selectedDevice == null)
            {
                TxtDeviceTitle.Text =
                    "Selecciona un dispositivo USB";

                TxtDeviceManufacturer.Text = string.Empty;
                TxtDeviceVidPid.Text = string.Empty;
                TxtDeviceStatus.Text = string.Empty;
                TxtDeviceFirstSeen.Text = string.Empty;
                TxtDeviceLastSeen.Text = string.Empty;
                TxtDeviceDays.Text = string.Empty;

                ChkKeepAlways.IsChecked = false;
                ChkIgnoreWarnings.IsChecked = false;

                BtnSavePreferences.IsEnabled = false;

                TxtMaintenanceRecommendation.Text =
                    "Selecciona un dispositivo para consultar su estado.";

                return;
            }

            UsbDeviceRecord device = _selectedDevice;

            TxtMaintenanceRecommendation.Text =
                device.MaintenanceDescription;

            TxtDeviceTitle.Text = device.DeviceName;

            TxtDeviceManufacturer.Text =
                string.IsNullOrWhiteSpace(device.Manufacturer)
                    ? "No disponible"
                    : device.Manufacturer;

            TxtDeviceVidPid.Text =
                device.VendorProductId;

            TxtDeviceStatus.Text =
                device.StatusText;

            TxtDeviceFirstSeen.Text =
                device.FirstSeenLocal.ToString(
                    "dd/MM/yyyy HH:mm:ss");

            TxtDeviceLastSeen.Text =
                device.LastSeenLocal.ToString(
                    "dd/MM/yyyy HH:mm:ss");

            TxtDeviceDays.Text =
                device.DaysSinceLastSeen.ToString();

            ChkKeepAlways.IsChecked =
                device.KeepAlways;

            ChkIgnoreWarnings.IsChecked =
                device.IgnoreWarnings;

            BtnSavePreferences.IsEnabled = true;
        }

        /// <summary>
        /// Guarda las preferencias del dispositivo seleccionado.
        /// </summary>
        private async void BtnSavePreferences_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (_selectedDevice == null)
                return;

            BtnSavePreferences.IsEnabled = false;

            try
            {
                bool keepAlways =
                    ChkKeepAlways.IsChecked == true;

                bool ignoreWarnings =
                    ChkIgnoreWarnings.IsChecked == true;

                bool updated =
                    await _repository.UpdatePreferencesAsync(
                        _selectedDevice.UsbDeviceId,
                        keepAlways,
                        ignoreWarnings);

                if (!updated)
                {
                    MessageBox.Show(
                        "No se ha podido actualizar el dispositivo.",
                        "SysVitals Suite",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);

                    return;
                }

                // Actualizamos el modelo en memoria.
                _selectedDevice.KeepAlways = keepAlways;

                _selectedDevice.IgnoreWarnings = ignoreWarnings;

                // Actualizamos la recomendación visible.
                ShowSelectedDevice();

                // Recalculamos los filtros y el resumen.
                ApplyFilter();

                MessageBox.Show(
                    "Preferencias guardadas correctamente.",
                    "SysVitals Suite",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    ex.Message,
                    "SysVitals Suite",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
            finally
            {
                BtnSavePreferences.IsEnabled =
                    _selectedDevice != null;
            }
        }

        private async void UsbHistoryView_Loaded(
            object sender,
            RoutedEventArgs e)
        {
            Loaded -= UsbHistoryView_Loaded;

            await LoadDevicesAsync();
        }

        private async void BtnRefresh_Click(
            object sender,
            RoutedEventArgs e)
        {
            await LoadDevicesAsync();
        }

        private async Task LoadDevicesAsync()
        {
            BtnRefresh.IsEnabled = false;

            try
            {
                _devices = await _repository.GetDevicesAsync();

                ApplyFilter();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    ex.Message,
                    "SysVitals Suite",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
            finally
            {
                BtnRefresh.IsEnabled = true;
            }
        }

        private void Filter_Checked(
            object sender,
            RoutedEventArgs e)
        {
            if (!IsLoaded)
                return;

            ApplyFilter();
        }

        private void ApplyFilter()
        {
            IEnumerable<UsbDeviceRecord> filtered = _devices;

            if (FilterPresent.IsChecked == true)
            {
                filtered = filtered.Where(d => d.IsPresent);
            }
            else if (FilterMissing.IsChecked == true)
            {
                filtered = filtered.Where(d => !d.IsPresent);
            }
            else if (FilterReview.IsChecked == true)
            {
                filtered = filtered.Where(d => d.RequiresReview);
            }

            List<UsbDeviceRecord> visible = filtered.ToList();

            GridUsbDevices.ItemsSource = visible;

            TxtSummary.Text =
                $"Dispositivos conocidos: {_devices.Count} | " +
                $"Conectados: {_devices.Count(d => d.IsPresent)} | " +
                $"Ausentes: {_devices.Count(d => !d.IsPresent)} | " +
                $"Requieren revisión: {_devices.Count(d => d.RequiresReview)}";
        }

        /// <summary>
        /// Muestra los detalles del dispositivo seleccionado.
        /// </summary>
        private void GridUsbDevices_SelectionChanged(
            object sender,
            SelectionChangedEventArgs e)
        {
            _selectedDevice =
                GridUsbDevices.SelectedItem as UsbDeviceRecord;

            ShowSelectedDevice();
        }
    }
}