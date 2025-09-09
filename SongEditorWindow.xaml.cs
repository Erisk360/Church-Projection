using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using ChurchProjection.Data;
using Microsoft.EntityFrameworkCore;

namespace ChurchProjection
{
    public partial class SongEditorWindow : Window
    {
        public Song Song { get; private set; }
        ObservableCollection<SongPart> _parts = new();

        public SongEditorWindow(Song? existing = null)
        {
            InitializeComponent();
            Song = existing ?? new Song();

            TitleBox.Text = Song.Title;
            AuthorBox.Text = Song.Author;
            LangBox.Text = string.IsNullOrWhiteSpace(Song.Language) ? "en" : Song.Language;

            var ordered = Song.Parts.OrderBy(p => p.Order).ToList();
            _parts = new ObservableCollection<SongPart>(ordered);
            PartsList.ItemsSource = _parts;
            if (_parts.Count > 0) PartsList.SelectedIndex = 0;
        }

        void AddPart_Click(object sender, RoutedEventArgs e)
        {
            var p = new SongPart { PartType = SongPartType.Verse, Label = "V1", Order = _parts.Count + 1, Text = "" };
            _parts.Add(p);
            PartsList.SelectedItem = p;
        }

        void PartsList_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            if (PartsList.SelectedItem is SongPart p)
            {
                var item = TypeBox.Items.Cast<System.Windows.Controls.ComboBoxItem>()
                    .FirstOrDefault(i => (string)i.Content == p.PartType.ToString());
                TypeBox.SelectedItem = item ?? TypeBox.Items[0];
                LabelBox.Text = p.Label;
                LyricsBox.Text = p.Text;
            }
        }

        void Save_Click(object sender, RoutedEventArgs e)
        {
            Song.Title = TitleBox.Text.Trim();
            Song.Author = AuthorBox.Text.Trim();
            Song.Language = LangBox.Text.Trim();

            if (PartsList.SelectedItem is SongPart cur)
            {
                cur.Text = LyricsBox.Text;
                if (TypeBox.SelectedItem is System.Windows.Controls.ComboBoxItem cbi &&
                    Enum.TryParse<SongPartType>(cbi.Content?.ToString(), out var t))
                    cur.PartType = t;
                cur.Label = LabelBox.Text.Trim();
            }

            for (int i = 0; i < _parts.Count; i++) _parts[i].Order = i + 1;

            DialogResult = true;
        }

        void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;

        void Up_Click(object sender, RoutedEventArgs e)
        {
            if (PartsList.SelectedIndex > 0)
            {
                var idx = PartsList.SelectedIndex;
                var item = _parts[idx];
                _parts.RemoveAt(idx);
                _parts.Insert(idx - 1, item);
                PartsList.SelectedIndex = idx - 1;
            }
        }

        void Down_Click(object sender, RoutedEventArgs e)
        {
            if (PartsList.SelectedIndex >= 0 && PartsList.SelectedIndex < _parts.Count - 1)
            {
                var idx = PartsList.SelectedIndex;
                var item = _parts[idx];
                _parts.RemoveAt(idx);
                _parts.Insert(idx + 1, item);
                PartsList.SelectedIndex = idx + 1;
            }
        }

        void Delete_Click(object sender, RoutedEventArgs e)
        {
            if (PartsList.SelectedItem is SongPart p)
            {
                var i = PartsList.SelectedIndex;
                _parts.Remove(p);
                if (_parts.Count > 0) PartsList.SelectedIndex = Math.Max(0, i - 1);
                LyricsBox.Clear(); LabelBox.Clear();
            }
        }

        public void PersistTo(DbContext db)
        {
            Song.Parts = _parts.ToList();
            if (Song.Id == 0) db.Add(Song);
            else db.Update(Song);
            db.SaveChanges();
        }
    }
}
