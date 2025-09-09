using System.Linq;
using System.Windows;
using ChurchProjection.Data;

namespace ChurchProjection
{
    public partial class SongPickerWindow : Window
    {
        public Song? SelectedSong { get; private set; }

        public SongPickerWindow()
        {
            InitializeComponent();
            LoadSongs();
        }

        private void LoadSongs()
        {
            try
            {
                using var db = new AppDbContext();
                var songs = db.Songs
                    .OrderBy(s => s.Title)
                    .Select(s => new Song { Id = s.Id, Title = s.Title })
                    .ToList();
                List.ItemsSource = songs;
                if (songs.Count > 0) List.SelectedIndex = 0;
            }
            catch
            {
                List.ItemsSource = null;
            }
        }

        private void Refresh_Click(object sender, RoutedEventArgs e) => LoadSongs();

        private void Ok_Click(object sender, RoutedEventArgs e)
        {
            if (List.SelectedItem is Song s)
            {
                SelectedSong = s;
                DialogResult = true;
            }
            else DialogResult = false;
        }

        private void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;
    }
}

