using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using OasisBot.Manager.Models;

namespace OasisBot.Manager.Views
{
    public partial class MapPage : UserControl
    {
        private readonly string profile;
        private MapSettings last;
        private bool available;
        private bool busy;
        private bool hydrating;
        private bool initialized;
        private string mapFrameToken;

        public event Action<string, bool> OptionRequested;
        public event Action<int> ViewTypeRequested;
        public event Action<string, float, float, string> ActionRequested;
        public event Action OriginalRequested;

        public MapPage(string profile)
        {
            InitializeComponent();
            this.profile = profile;
            ProfileText.Text = profile;
            SetSettings(null);
            initialized = true;
        }

        public void SetSettings(MapSettings value)
        {
            last = value;
            available = value != null;
            ContentGrid.IsEnabled = available && !busy && (value?.profileLoaded ?? false);
            ContentGrid.Opacity = !available ? 0.45 : busy ? 0.72 : value.profileLoaded ? 1.0 : 0.55;
            if (value == null)
            {
                MapImage.Source = null;
                mapFrameToken = null;
                EntitiesGrid.ItemsSource = null;
                RegionText.Text = "—";
                PositionText.Text = "—";
                SectorText.Text = "—";
                EntityText.Text = "0";
                EntitiesStatus.Text = "No entity data yet.";
                MapPlaceholder.Visibility = Visibility.Visible;
                SetConnectionState(false, false, "DISCONNECTED", "Map bridge unavailable for this profile.");
                return;
            }

            hydrating = true;
            try
            {
                ViewTypeCombo.SelectedIndex = Math.Clamp(value.viewType, 0, 6);
                CollisionCheck.IsChecked = value.collisionDetection;
                AutoUniqueCheck.IsChecked = value.autoSelectUnique;
            }
            finally
            {
                hydrating = false;
            }

            RegionText.Text = string.IsNullOrWhiteSpace(value.regionName) ? "—" : value.regionName;
            RegionText.ToolTip = value.regionName;
            PositionText.Text = string.IsNullOrWhiteSpace(value.position) ? "—" : value.position;
            SectorText.Text = value.playerReady ? $"{value.sectorX} × {value.sectorY}" + (value.isDungeon ? " • Dungeon" : "") : "—";
            EntityText.Text = value.entityCount.ToString("N0");
            EntitiesStatus.Text = value.entitiesTruncated
                ? $"Showing the nearest 1,000 of {value.entityCount:N0} entities."
                : $"{value.entityCount:N0} entities • {value.uniqueCount:N0} unique";
            EntitiesGrid.ItemsSource = value.entities ?? Array.Empty<MapEntityInfo>();
            ResetNavMeshButton.IsEnabled = value.debugMode && value.navMeshReady;

            if (!value.playerReady)
            {
                MapImage.Source = null;
                mapFrameToken = null;
                MapPlaceholder.Visibility = Visibility.Visible;
                SetConnectionState(true, busy, busy ? "WORKING" : "WAITING", "Connect and enter the game to render the minimap.");
            }
            else
            {
                SetConnectionState(true, busy, busy ? "WORKING" : "CONNECTED",
                    $"{value.regionName} • {value.entityCount:N0} entities • {value.uniqueCount:N0} unique");
            }
        }

        public void SetBusy(bool value)
        {
            busy = value;
            if (!value && available && last != null)
            {
                SetSettings(last);
                return;
            }
            ContentGrid.IsEnabled = available && !value && (last?.profileLoaded ?? false);
            ContentGrid.Opacity = value || !available ? 0.55 : 1.0;
        }

        public void SetMapImage(string base64Png, string frameToken)
        {
            mapFrameToken = null;
            if (string.IsNullOrWhiteSpace(base64Png) || string.IsNullOrWhiteSpace(frameToken))
            {
                MapImage.Source = null;
                MapPlaceholder.Visibility = Visibility.Visible;
                return;
            }
            try
            {
                var bytes = Convert.FromBase64String(base64Png);
                using var stream = new MemoryStream(bytes);
                var image = new BitmapImage();
                image.BeginInit();
                image.CacheOption = BitmapCacheOption.OnLoad;
                image.StreamSource = stream;
                image.EndInit();
                image.Freeze();
                MapImage.Source = image;
                mapFrameToken = frameToken;
                MapPlaceholder.Visibility = Visibility.Collapsed;
            }
            catch
            {
                MapImage.Source = null;
                MapPlaceholder.Visibility = Visibility.Visible;
            }
        }

        public void SetResult(string value, bool isError = false)
        {
            Result.Text = value ?? string.Empty;
            Result.Foreground = new SolidColorBrush(isError ? Color.FromRgb(0xFB, 0x71, 0x85) : Color.FromRgb(0xA7, 0xB7, 0xD0));
        }

        private void SetConnectionState(bool connected, bool working, string state, string detail)
        {
            StatusDot.Background = new SolidColorBrush(!connected ? Color.FromRgb(0xFB, 0xBF, 0x24)
                : working ? Color.FromRgb(0xFB, 0xBF, 0x24) : Color.FromRgb(0x34, 0xD3, 0x99));
            ConnectionText.Text = state;
            ConnectionText.Foreground = new SolidColorBrush(connected ? Color.FromRgb(0x34, 0xD3, 0x99) : Color.FromRgb(0xFB, 0xBF, 0x24));
            ConnectionDetail.Text = detail;
        }

        private void Refresh_Click(object sender, RoutedEventArgs e) => ActionRequested?.Invoke("refresh", 0, 0, null);
        private void Original_Click(object sender, RoutedEventArgs e) => OriginalRequested?.Invoke();
        private void ResetNavMesh_Click(object sender, RoutedEventArgs e) => ActionRequested?.Invoke("resetNavMesh", 0, 0, null);

        private void ViewTypeCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (initialized && !hydrating && ViewTypeCombo.SelectedIndex >= 0)
                ViewTypeRequested?.Invoke(ViewTypeCombo.SelectedIndex);
        }

        private void Option_Changed(object sender, RoutedEventArgs e)
        {
            if (hydrating || sender is not CheckBox check || !check.IsChecked.HasValue)
                return;
            if (check == CollisionCheck)
                OptionRequested?.Invoke("collisionDetection", check.IsChecked.Value);
            else if (check == AutoUniqueCheck)
                OptionRequested?.Invoke("autoSelectUnique", check.IsChecked.Value);
        }

        private void MapImage_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (MapImage.Source is not BitmapSource source || source.PixelWidth <= 0 || source.PixelHeight <= 0)
                return;
            var frameToken = mapFrameToken;
            if (string.IsNullOrEmpty(frameToken)) return;
            var point = e.GetPosition(MapImage);
            var scale = Math.Min(MapImage.ActualWidth / source.PixelWidth, MapImage.ActualHeight / source.PixelHeight);
            if (scale <= 0)
                return;
            var renderedWidth = source.PixelWidth * scale;
            var renderedHeight = source.PixelHeight * scale;
            var offsetX = (MapImage.ActualWidth - renderedWidth) / 2;
            var offsetY = (MapImage.ActualHeight - renderedHeight) / 2;
            if (point.X < offsetX || point.Y < offsetY || point.X > offsetX + renderedWidth || point.Y > offsetY + renderedHeight)
                return;
            var normalizedX = (float)((point.X - offsetX) / renderedWidth);
            var normalizedY = (float)((point.Y - offsetY) / renderedHeight);
            var owner = Window.GetWindow(this);
            var answer = MessageBox.Show(owner, "Move the character to this map point?", "Confirm map movement",
                MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (answer == MessageBoxResult.Yes)
                ActionRequested?.Invoke("moveTo", normalizedX, normalizedY, frameToken);
        }
    }
}
