using System;
using System.Linq;
using System.Windows;
using WF = System.Windows.Forms;

namespace ChurchProjection
{
    public partial class ScreenPickerWindow : Window
    {
        public WF.Screen? SelectedScreen { get; private set; }

        public ScreenPickerWindow()
        {
            InitializeComponent();
            LoadScreens();
        }

        void LoadScreens()
        {
            var screens = WF.Screen.AllScreens.Select((s, i) =>
            {
                var label = $"{i + 1}. {(s.Primary ? "[Primary] " : "")}{s.Bounds.Width}x{s.Bounds.Height} @{s.Bounds.X},{s.Bounds.Y}";
                return Tuple.Create(s, label);
            }).ToList();

            List.ItemsSource = screens;
            if (screens.Count > 0) List.SelectedIndex = 0;

            Hdr.Text = screens.Count <= 1
                ? "Only one display found. Switch Windows to 'Extend these displays' for multi-output."
                : "Pick a display:";
        }

        private void Refresh_Click(object sender, RoutedEventArgs e) => LoadScreens();

        private void Settings_Click(object sender, RoutedEventArgs e)
        {
            try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("ms-settings:display") { UseShellExecute = true }); }
            catch { }
        }

        private void Ok_Click(object sender, RoutedEventArgs e)
        {
            if (List.SelectedItem is Tuple<WF.Screen, string> item)
            {
                SelectedScreen = item.Item1;
                DialogResult = true;
            }
            else DialogResult = false;
        }

        private void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;
    }
}
