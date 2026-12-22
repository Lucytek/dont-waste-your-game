using System;
using System.Threading.Tasks;
using System.Windows.Media;
using System.Windows.Threading;

namespace DontWasteYourGame.Window;

/// <summary>La finestra dell'applicazione. Il contenuto è in MainViewModel.</summary>
public partial class MainWindow : System.Windows.Window
{
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMinutes(5) };

    public MainWindow(MainViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
        SourceInitialized += (_, _) => TitleBar.Paint(this, ((SolidColorBrush)FindResource("SurfaceBrush")).Color);
        Loaded += async (_, _) => await Task.WhenAll(viewModel.RefreshAsync(), viewModel.CheckNewVersionAsync());
        _timer.Tick += async (_, _) => await viewModel.KeepFreshAsync();
        _timer.Start();
    }
}
