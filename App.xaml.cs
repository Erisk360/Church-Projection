using System.Windows;
using ChurchProjection.Data;

namespace ChurchProjection
{
    public partial class App : Application
    {
        private void OnStartup(object sender, StartupEventArgs e)
        {
            DbInitializer.Ensure();
            var op = new MainWindow();
            op.Show();
        }
    }
}
