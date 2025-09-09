using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;
using Microsoft.Win32;
using WF = System.Windows.Forms;
using ChurchProjection.Data;
using Microsoft.EntityFrameworkCore;

namespace ChurchProjection
{
  public partial class MainWindow : Window
  {
    // ---- minimal plumbing to avoid nulls ----
    public record PlanItem(string Type, string Title, string Payload);
    private readonly ObservableCollection<PlanItem> _plan = new();
    private readonly DispatcherTimer _tick = new() { Interval = TimeSpan.FromSeconds(1) };
    private DateTime? _endsAt;
    private readonly List<(ProjectionWindow Win, OutputRole Role, WF.Screen Screen)> _outputs = new();
    private string? _currentPlanPath;
    private bool _liveArmed;
    private List<string>? _currentSlides;
    private int _currentSlideIndex = -1;

    public MainWindow()
    {
      InitializeComponent();
      _plan.Add(new("Scripture","John 3:16","BIBLE:John 3:16"));
      Schedule.ItemsSource = _plan;
      _tick.Tick += (_, __) =>
      {
        if (_endsAt == null) return;
        var r = _endsAt.Value - DateTime.Now;
        var t = r <= TimeSpan.Zero ? "00:00" : $"{(int)r.TotalMinutes:00}:{r.Seconds:00}";
        foreach (var o in _outputs.Where(x => x.Role == OutputRole.Stage)) o.Win.UpdateStageTimer(t);
        if (r <= TimeSpan.Zero) _endsAt = null;
      };
      KeyDown += MainWindow_KeyDown;
      UpdateStatus();
    }

    // ---- helpers ----
    private void UpdateStatus()
    {
      var a = _outputs.Count(x => x.Role == OutputRole.Audience);
      var s = _outputs.Count(x => x.Role == OutputRole.Stage);
      var file = string.IsNullOrWhiteSpace(_currentPlanPath) ? "Unsaved" : System.IO.Path.GetFileName(_currentPlanPath);
      StatusOutputs.Text = $"{file} • Outputs: Audience[{a}], Stage[{s}]";
    }

    private void PushLive(string text, bool lowerThird)
    {
      foreach (var o in _outputs.Where(x => x.Role == OutputRole.Audience))
        if (lowerThird) o.Win.ShowAudienceLowerThird(text); else o.Win.ShowAudienceSlide(text);

      var next = "";
      var i = Schedule.SelectedIndex;
      if (i >= 0 && i < _plan.Count - 1) next = _plan[i + 1].Title;
      foreach (var o in _outputs.Where(x => x.Role == OutputRole.Stage))
        o.Win.UpdateStageText(text, next);
    }

    // ---- required handlers (stubs safe to keep) ----
    private void NewSchedule_Click(object s, RoutedEventArgs e)
    {
      _plan.Clear();
      _currentPlanPath = null;
      Schedule.ItemsSource = null; Schedule.ItemsSource = _plan;
      Preview.Text = "Preview";
      UpdateStatus();
    }

    private void NewSong_Click(object s, RoutedEventArgs e)
    {
      var editor = new SongEditorWindow();
      editor.Owner = this;
      if (editor.ShowDialog() == true)
      {
        try
        {
          using var db = new AppDbContext();
          editor.PersistTo(db);

          var song = editor.Song;
          _plan.Add(new("Song", song.Title, $"song:{song.Id}"));
          Schedule.ItemsSource = null; Schedule.ItemsSource = _plan;
        }
        catch (System.Exception ex)
        {
          MessageBox.Show(ex.Message, "Save Song", MessageBoxButton.OK, MessageBoxImage.Error);
        }
      }
    }

    private void NewPresentation_Click(object s, RoutedEventArgs e)
      => MessageBox.Show("Presentations coming soon.");

    private void AddSong_Click(object s, RoutedEventArgs e)
    {
      var picker = new SongPickerWindow { Owner = this };
      if (picker.ShowDialog() == true && picker.SelectedSong != null)
      {
        var song = picker.SelectedSong;
        _plan.Add(new("Song", song.Title, $"song:{song.Id}"));
        Schedule.ItemsSource = null; Schedule.ItemsSource = _plan;
      }
    }

    private void Open_Click(object s, RoutedEventArgs e)
    {
      var dlg = new OpenFileDialog { Filter = "Service Plan (*.cplan)|*.cplan|JSON (*.json)|*.json|All Files|*.*" };
      if (dlg.ShowDialog() != true) return;
      try
      {
        var json = System.IO.File.ReadAllText(dlg.FileName);
        var items = System.Text.Json.JsonSerializer.Deserialize<List<PlanItem>>(json,
                      new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? new();
        _plan.Clear(); foreach (var it in items) _plan.Add(it);
        Schedule.ItemsSource = null; Schedule.ItemsSource = _plan;
        _currentPlanPath = dlg.FileName;
        UpdateStatus();
      }
      catch (Exception ex) { MessageBox.Show(ex.Message, "Open", MessageBoxButton.OK, MessageBoxImage.Error); }
    }

    private void Save_Click(object s, RoutedEventArgs e)
    {
      if (string.IsNullOrWhiteSpace(_currentPlanPath))
      {
        var dlg = new SaveFileDialog { Filter = "Service Plan (*.cplan)|*.cplan|JSON (*.json)|*.json",
                                       FileName = $"Service_{DateTime.Now:yyyyMMdd}.cplan" };
        if (dlg.ShowDialog() != true) return;
        _currentPlanPath = dlg.FileName;
      }
      try
      {
        var json = System.Text.Json.JsonSerializer.Serialize(_plan.ToList(),
                    new System.Text.Json.JsonSerializerOptions { WriteIndented = true });
        System.IO.File.WriteAllText(_currentPlanPath!, json);
        UpdateStatus();
      }
      catch (Exception ex) { MessageBox.Show(ex.Message, "Save", MessageBoxButton.OK, MessageBoxImage.Error); }
    }

    private void AddOutput_Click(object s, RoutedEventArgs e)
    {
      if (WF.Screen.AllScreens.Length <= 1)
      {
        MessageBox.Show("Set Windows to 'Extend' to add a second display.", "No Secondary Display");
        return;
      }

      var rp = new RolePickerWindow { Owner = this };
      if (rp.ShowDialog() != true || rp.SelectedRole == null) return;
      var role = rp.SelectedRole.Value;

      var sp = new ScreenPickerWindow { Owner = this };
      if (sp.ShowDialog() != true || sp.SelectedScreen == null) return;
      var screen = sp.SelectedScreen!;

      var win = new ProjectionWindow(role);
      PlaceOnScreen(win, screen);
      win.Closed += (_, __) => { _outputs.RemoveAll(o => o.Win == win); UpdateStatus(); };
      win.Show();

      _outputs.Add((win, role, screen));
      UpdateStatus();
    }

    private static void PlaceOnScreen(Window w, WF.Screen screen)
    {
      var wa = screen.WorkingArea;
      w.WindowStyle = WindowStyle.None;
      w.WindowStartupLocation = WindowStartupLocation.Manual;
      w.Left = wa.Left; w.Top = wa.Top; w.Width = wa.Width; w.Height = wa.Height;
      w.WindowState = WindowState.Maximized;
      w.Topmost = true; w.ShowInTaskbar = false;
    }

    private void CloseAllOutputs_Click(object s, RoutedEventArgs e)
    {
      foreach (var o in _outputs.ToList()) o.Win.Close();
      _outputs.Clear();
      UpdateStatus();
    }

    private void Logo_Click(object s, RoutedEventArgs e)
    {
      var dlg = new OpenFileDialog { Filter = "Images|*.png;*.jpg;*.jpeg;*.bmp;*.gif|All Files|*.*" };
      if (dlg.ShowDialog() != true) return;
      foreach (var o in _outputs.Where(x => x.Role == OutputRole.Audience))
      {
        o.Win.SetBackgroundImage(dlg.FileName);
        o.Win.SetBlack(false);
        o.Win.ShowAudienceSlide("");
      }
    }

    private void Black_Click(object s, RoutedEventArgs e)
    {
      foreach (var o in _outputs.Where(x => x.Role == OutputRole.Audience))
      { o.Win.SetBlack(true); o.Win.ShowAudienceSlide(""); }
    }

    private void ClearLT_Click(object s, RoutedEventArgs e)
    {
      foreach (var o in _outputs.Where(x => x.Role == OutputRole.Audience))
      { o.Win.SetBlack(false); o.Win.ShowAudienceSlide(""); }
    }

    private void LiveToggle_Click(object s, RoutedEventArgs e)
      => _liveArmed = (LiveToggle.IsChecked == true);

    private void GoLive_Click(object s, RoutedEventArgs e)
      => PushLive(Preview.Text, AsLowerThird.IsChecked == true);

    private void SendQuick_Click(object s, RoutedEventArgs e)
    { Preview.Text = QuickText.Text; PushLive(Preview.Text, AsLowerThird.IsChecked == true); }

    private void TimerStart_Click(object s, RoutedEventArgs e)
    {
      if (int.TryParse(TimerMin.Text, out var m) && m >= 0)
      { _endsAt = DateTime.Now.AddMinutes(m); _tick.Start(); }
    }

    private void TimerStop_Click(object s, RoutedEventArgs e)
    { _endsAt = null; foreach (var o in _outputs.Where(x => x.Role == OutputRole.Stage)) o.Win.UpdateStageTimer(""); _tick.Stop(); }

    private void Schedule_DoubleClick(object s, MouseButtonEventArgs e)
    {
      if (Schedule.SelectedItem is PlanItem p)
      {
        if (string.Equals(p.Type, "Song", System.StringComparison.OrdinalIgnoreCase) &&
            p.Payload != null && p.Payload.StartsWith("song:"))
        {
          if (int.TryParse(p.Payload.Substring("song:".Length), out var id))
          {
            try
            {
              using var db = new AppDbContext();
              var song = db.Songs.Include(x => x.Parts).FirstOrDefault(x => x.Id == id);
              if (song != null)
              {
                _currentSlides = Services.SlideBuilder.BuildSlides(song);
                _currentSlideIndex = _currentSlides.Count > 0 ? 0 : -1;
                Preview.Text = _currentSlideIndex >= 0 ? _currentSlides[_currentSlideIndex] : p.Title;
                if (_liveArmed) PushLive(Preview.Text, AsLowerThird.IsChecked == true);
                return;
              }
            }
            catch (System.Exception ex)
            {
              MessageBox.Show(ex.Message, "Load Song", MessageBoxButton.OK, MessageBoxImage.Error);
            }
          }
        }

        // Default behavior for non-song items
        _currentSlides = null; _currentSlideIndex = -1;
        Preview.Text = p.Title;
        if (_liveArmed) PushLive(Preview.Text, AsLowerThird.IsChecked == true);
      }
    }

    private void PrevSlide_Click(object s, RoutedEventArgs e)
    {
      if (_currentSlides == null || _currentSlideIndex <= 0) return;
      _currentSlideIndex--;
      Preview.Text = _currentSlides[_currentSlideIndex];
      if (_liveArmed) PushLive(Preview.Text, AsLowerThird.IsChecked == true);
    }

    private void NextSlide_Click(object s, RoutedEventArgs e)
    {
      if (_currentSlides == null || _currentSlideIndex < 0) return;
      if (_currentSlideIndex >= _currentSlides.Count - 1) return;
      _currentSlideIndex++;
      Preview.Text = _currentSlides[_currentSlideIndex];
      if (_liveArmed) PushLive(Preview.Text, AsLowerThird.IsChecked == true);
    }

    private void MainWindow_KeyDown(object s, System.Windows.Input.KeyEventArgs e)
    {
      if (e.Key == Key.Space || e.Key == Key.Right) GoLive_Click(s, new RoutedEventArgs());
      else if (e.Key == Key.Up) PrevSlide_Click(s, new RoutedEventArgs());
      else if (e.Key == Key.Down) NextSlide_Click(s, new RoutedEventArgs());
      else if (e.Key == Key.B) Black_Click(s, new RoutedEventArgs());
      else if (e.Key == Key.Escape) ClearLT_Click(s, new RoutedEventArgs());
    }

    private void Preview_KeyDown(object s, System.Windows.Input.KeyEventArgs e)
      => MainWindow_KeyDown(s, e);
  }
}


