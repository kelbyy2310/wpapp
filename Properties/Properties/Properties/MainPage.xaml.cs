using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using Microsoft.Phone.Controls;
using Windows.Storage;
using Windows.Storage.FileProperties;
using Windows.Storage.Search;

namespace FlacPlayerWP81
{
    public class TrackItem
    {
        public string Title { get; set; }
        public string Subtitle { get; set; }
        public StorageFile File { get; set; }
    }

    public partial class MainPage : PhoneApplicationPage
    {
        private ObservableCollection<TrackItem> _tracks = new ObservableCollection<TrackItem>();
        private DispatcherTimer _timer;
        private bool _isDraggingSlider = false;
        private int _currentIndex = -1;

        public MainPage()
        {
            InitializeComponent();
            LstTracks.ItemsSource = _tracks;

            _timer = new DispatcherTimer();
            _timer.Interval = TimeSpan.FromMilliseconds(500);
            _timer.Tick += Timer_Tick;

            Loaded += async (s, e) => await LoadMusicLibraryAsync();
        }

        private async Task LoadMusicLibraryAsync()
        {
            try
            {
                TxtStatus.Text = "Đang quét nhạc...";
                _tracks.Clear();

                // Lọc các định dạng lossless & phổ biến trong thư mục Music (máy + thẻ SD)
                var fileTypes = new List<string> { ".flac", ".wav", ".m4a", ".mp3" };
                var queryOptions = new QueryOptions(CommonFileQuery.OrderByName, fileTypes);
                queryOptions.FolderDepth = FolderDepth.Deep;

                StorageFileQueryResult queryResult = KnownFolders.MusicLibrary.CreateFileQueryWithOptions(queryOptions);
                IReadOnlyList<StorageFile> files = await queryResult.GetFilesAsync();

                foreach (StorageFile file in files)
                {
                    MusicProperties props = await file.Properties.GetMusicPropertiesAsync();
                    string title = string.IsNullOrWhiteSpace(props.Title)
                        ? Path.GetFileNameWithoutExtension(file.Name)
                        : props.Title;

                    string artist = string.IsNullOrWhiteSpace(props.Artist) ? "Unknown Artist" : props.Artist;
                    string ext = file.FileType.ToUpper().TrimStart('.');
                    uint kbps = props.Bitrate / 1000;

                    _tracks.Add(new TrackItem
                    {
                        Title = title,
                        Subtitle = string.Format("{0} • {1} ({2} kbps)", artist, ext, kbps),
                        File = file
                    });
                }

                TxtStatus.Text = string.Format("Thư viện ({0} bài)", _tracks.Count);
            }
            catch (Exception ex)
            {
                TxtStatus.Text = "Lỗi đọc thư viện";
                MessageBox.Show("Không thể truy cập thư mục Music: " + ex.Message);
            }
        }

        private async Task PlayTrackAtAsync(int index)
        {
            if (index < 0 || index >= _tracks.Count) return;

            _currentIndex = index;
            LstTracks.SelectedIndex = index;
            TrackItem item = _tracks[index];

            try
            {
                var stream = await item.File.OpenAsync(FileAccessMode.Read);
                Player.SetSource(stream.AsStreamForRead());
                Player.Play();

                TxtNowPlaying.Text = item.Title;
                TxtAudioInfo.Text = item.Subtitle;
                BtnPlayPause.Content = "PAUSE";
                _timer.Start();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Không phát được file này: " + ex.Message);
            }
        }

        private async void LstTracks_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (LstTracks.SelectedIndex >= 0 && LstTracks.SelectedIndex != _currentIndex)
            {
                await PlayTrackAtAsync(LstTracks.SelectedIndex);
            }
        }

        private void BtnPlayPause_Click(object sender, RoutedEventArgs e)
        {
            if (_currentIndex == -1 && _tracks.Count > 0)
            {
                _ = PlayTrackAtAsync(0);
                return;
            }

            if (Player.CurrentState == System.Windows.Media.MediaElementState.Playing)
            {
                Player.Pause();
                BtnPlayPause.Content = "PLAY";
            }
            else
            {
                Player.Play();
                BtnPlayPause.Content = "PAUSE";
            }
        }

        private async void BtnPrev_Click(object sender, RoutedEventArgs e)
        {
            if (_tracks.Count == 0) return;
            int prev = (_currentIndex - 1 + _tracks.Count) % _tracks.Count;
            await PlayTrackAtAsync(prev);
        }

        private async void BtnNext_Click(object sender, RoutedEventArgs e)
        {
            if (_tracks.Count == 0) return;
            int next = (_currentIndex + 1) % _tracks.Count;
            await PlayTrackAtAsync(next);
        }

        private async void BtnRefresh_Click(object sender, RoutedEventArgs e)
        {
            await LoadMusicLibraryAsync();
        }

        private void Player_MediaOpened(object sender, RoutedEventArgs e)
        {
            if (Player.NaturalDuration.HasTimeSpan)
            {
                TimeSpan total = Player.NaturalDuration.TimeSpan;
                SliderProgress.Maximum = total.TotalSeconds;
                TxtTotalTime.Text = total.ToString(@"mm\:ss");
            }
        }

        private async void Player_MediaEnded(object sender, RoutedEventArgs e)
        {
            if (_tracks.Count > 0)
            {
                int next = (_currentIndex + 1) % _tracks.Count;
                await PlayTrackAtAsync(next);
            }
        }

        private void Player_MediaFailed(object sender, ExceptionRoutedEventArgs e)
        {
            TxtAudioInfo.Text = "Lỗi giải mã định dạng file";
            BtnPlayPause.Content = "PLAY";
        }

        private void Timer_Tick(object sender, EventArgs e)
        {
            if (!_isDraggingSlider && Player.NaturalDuration.HasTimeSpan)
            {
                TimeSpan pos = Player.Position;
                SliderProgress.Value = pos.TotalSeconds;
                TxtCurrentTime.Text = pos.ToString(@"mm\:ss");
            }
        }

        private void Slider_ManipulationStarted(object sender, ManipulationStartedEventArgs e)
        {
            _isDraggingSlider = true;
        }

        private void Slider_ManipulationCompleted(object sender, ManipulationCompletedEventArgs e)
        {
            Player.Position = TimeSpan.FromSeconds(SliderProgress.Value);
            _isDraggingSlider = false;
        }
    }
}
