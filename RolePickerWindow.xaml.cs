using System.Windows;

namespace ChurchProjection
{
    public partial class RolePickerWindow : Window
    {
        public OutputRole? SelectedRole { get; private set; }

        public RolePickerWindow()
        {
            InitializeComponent();
            RoleCombo.SelectedIndex = 0;
        }

        private void Ok_Click(object sender, RoutedEventArgs e)
        {
            if (RoleCombo.SelectedItem is System.Windows.Controls.ComboBoxItem cbi)
            {
                SelectedRole = (cbi.Content?.ToString() == "Stage") ? OutputRole.Stage : OutputRole.Audience;
                DialogResult = true;
            }
            else DialogResult = false;
        }
        private void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;
    }
}
