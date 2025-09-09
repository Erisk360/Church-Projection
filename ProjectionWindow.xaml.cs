using System;
using System.IO;
using System.Windows;
using System.Windows.Media.Imaging;

namespace ChurchProjection
{
  public enum OutputRole { Audience, Stage }

  public partial class ProjectionWindow : Window
  {
    public OutputRole Role { get; private set; }

    public ProjectionWindow(OutputRole role)
    {
      InitializeComponent();
      SetRole(role);
    }

    public void SetRole(OutputRole role)
    {
      Role = role;
      AudienceRoot.Visibility = role == OutputRole.Audience ? Visibility.Visible : Visibility.Collapsed;
      StageRoot.Visibility    = role == OutputRole.Stage    ? Visibility.Visible : Visibility.Collapsed;
    }

    // ===== Audience =====
    public void ShowAudienceSlide(string text)
    {
      Dispatcher.Invoke(() =>
      {
        SlideText.Text = text ?? string.Empty;
        LowerThird.Visibility = Visibility.Collapsed;
      });
    }

    public void ShowAudienceLowerThird(string text)
    {
      Dispatcher.Invoke(() =>
      {
        SlideText.Text = string.Empty;
        LTText.Text = text ?? string.Empty;
        LowerThird.Visibility = Visibility.Visible;
      });
    }

    public void ClearAudience()
    {
      Dispatcher.Invoke(() =>
      {
        SlideText.Text = string.Empty;
        LowerThird.Visibility = Visibility.Collapsed;
      });
    }

    public void SetBackgroundImage(string? path)
    {
      Dispatcher.Invoke(() =>
      {
        if (!string.IsNullOrWhiteSpace(path) && File.Exists(path))
        {
          try
          {
            var bmp = new BitmapImage();
            bmp.BeginInit();
            bmp.CacheOption = BitmapCacheOption.OnLoad; // prevent file locks
            bmp.UriSource = new Uri(path, UriKind.Absolute);
            bmp.EndInit();
            BgImage.Source = bmp;
            BgImage.Visibility = Visibility.Visible;
          }
          catch
          {
            BgImage.Source = null;
            BgImage.Visibility = Visibility.Collapsed;
          }
        }
        else
        {
          BgImage.Source = null;
          BgImage.Visibility = Visibility.Collapsed;
        }
      });
    }

    public void SetBlack(bool on)
    {
      Dispatcher.Invoke(() =>
      {
        BlackOverlay.Opacity = on ? 1.0 : 0.0;
      });
    }

    // ===== Stage =====
    public void UpdateStageText(string current, string next)
    {
      Dispatcher.Invoke(() =>
      {
        StageCurrent.Text = current ?? string.Empty;
        StageNext.Text = next ?? string.Empty;
      });
    }

    public void UpdateStageTimer(string text)
    {
      Dispatcher.Invoke(() =>
      {
        StageTimer.Text = text ?? string.Empty;
      });
    }
  }
}
