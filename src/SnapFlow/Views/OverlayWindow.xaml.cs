using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using SnapFlow.Models;
using SnapFlow.ViewModels;

namespace SnapFlow.Views;

public partial class OverlayWindow : Window
{
    private readonly OverlayViewModel _viewModel;
    private readonly Dictionary<string, Button> _zoneButtons = new();

    public OverlayWindow(OverlayViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        DataContext = _viewModel;

        _viewModel.CloseRequested += (s, e) => Close();
        _viewModel.PropertyChanged += ViewModel_PropertyChanged;

        Loaded += OverlayWindow_Loaded;
        ZoneCanvas.SizeChanged += ZoneCanvas_SizeChanged;
    }

    private void ZoneCanvas_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        if (_viewModel.CurrentState == OverlayState.AssigningWindows && _viewModel.SelectedLayout != null)
        {
            RenderZones();
        }
    }

    private async void OverlayWindow_Loaded(object sender, RoutedEventArgs e)
    {
        await _viewModel.InitializeAsync();
        UpdateVisibility(); // Set initial visibility state
        RenderLayoutPreviews();
    }

    private void ViewModel_PropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(OverlayViewModel.CurrentState))
        {
            UpdateVisibility();
        }
        else if (e.PropertyName == nameof(OverlayViewModel.Assignments))
        {
            UpdateZoneAssignments();
        }
    }

    private void UpdateVisibility()
    {
        if (_viewModel.CurrentState == OverlayState.SelectingLayout)
        {
            LayoutSelectionPanel.Visibility = Visibility.Visible;
            WindowAssignmentPanel.Visibility = Visibility.Collapsed;
        }
        else
        {
            LayoutSelectionPanel.Visibility = Visibility.Collapsed;
            WindowAssignmentPanel.Visibility = Visibility.Visible;

            // Defer zone rendering until the panel is measured
            Dispatcher.BeginInvoke(new Action(() =>
            {
                RenderZones();
            }), System.Windows.Threading.DispatcherPriority.Loaded);
        }
    }

    private void RenderLayoutPreviews()
    {
        // Delay to ensure ItemsControl is populated
        Dispatcher.BeginInvoke(new Action(() =>
        {
            foreach (var item in LayoutsItemsControl.Items)
            {
                if (item is Layout layout)
                {
                    var container = LayoutsItemsControl.ItemContainerGenerator.ContainerFromItem(item) as ContentPresenter;
                    if (container != null)
                    {
                        var canvas = FindVisualChild<Canvas>(container);
                        var border = FindVisualChild<Border>(container);
                        if (canvas != null && border != null)
                        {
                            RenderLayoutPreview(canvas, layout, border.ActualWidth, border.ActualHeight);
                        }
                    }
                }
            }
        }), System.Windows.Threading.DispatcherPriority.Loaded);
    }

    private void RenderLayoutPreview(Canvas canvas, Layout layout, double width, double height)
    {
        canvas.Children.Clear();

        foreach (var zone in layout.Zones)
        {
            var rect = new Rectangle
            {
                Width = zone.Width * width - 4,
                Height = zone.Height * height - 4,
                Fill = new SolidColorBrush(Color.FromArgb(100, 0, 122, 204)),
                Stroke = new SolidColorBrush(Color.FromRgb(0, 122, 204)),
                StrokeThickness = 1,
                RadiusX = 2,
                RadiusY = 2
            };

            Canvas.SetLeft(rect, zone.X * width + 2);
            Canvas.SetTop(rect, zone.Y * height + 2);
            canvas.Children.Add(rect);
        }
    }

    private void RenderZones()
    {
        ZoneCanvas.Children.Clear();
        _zoneButtons.Clear();

        if (_viewModel.SelectedLayout == null)
            return;

        var canvasWidth = ZoneCanvas.ActualWidth;
        var canvasHeight = ZoneCanvas.ActualHeight;

        // Don't render if canvas has no dimensions yet
        if (canvasWidth <= 0 || canvasHeight <= 0)
            return;

        foreach (var zone in _viewModel.SelectedLayout.Zones)
        {
            var button = new Button
            {
                Width = zone.Width * canvasWidth - 8,
                Height = zone.Height * canvasHeight - 8,
                Tag = zone,
                Background = new SolidColorBrush(Color.FromArgb(68, 45, 45, 48)),
                BorderBrush = new SolidColorBrush(Color.FromRgb(63, 63, 70)),
                BorderThickness = new Thickness(2),
                Cursor = Cursors.Hand
            };

            var content = new StackPanel
            {
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center
            };

            content.Children.Add(new TextBlock
            {
                Text = zone.Name,
                FontSize = 16,
                FontWeight = FontWeights.SemiBold,
                Foreground = Brushes.White,
                HorizontalAlignment = HorizontalAlignment.Center
            });

            content.Children.Add(new TextBlock
            {
                Text = "Empty - select window from list",
                FontSize = 12,
                Foreground = new SolidColorBrush(Color.FromRgb(158, 158, 158)),
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 4, 0, 0),
                Name = "HintText"
            });

            button.Content = content;

            button.Click += ZoneButton_Click;
            button.MouseEnter += ZoneButton_MouseEnter;
            button.MouseLeave += ZoneButton_MouseLeave;

            Canvas.SetLeft(button, zone.X * canvasWidth + 4);
            Canvas.SetTop(button, zone.Y * canvasHeight + 4);

            ZoneCanvas.Children.Add(button);
            _zoneButtons[zone.Id] = button;
        }
    }

    private void UpdateZoneAssignments()
    {
        foreach (var assignment in _viewModel.Assignments)
        {
            if (_zoneButtons.TryGetValue(assignment.ZoneId, out var button))
            {
                var content = button.Content as StackPanel;
                if (content?.Children.Count >= 2)
                {
                    var hintText = content.Children[1] as TextBlock;
                    if (hintText != null)
                    {
                        if (assignment.WindowInfo != null)
                        {
                            // Truncate title if too long
                            var title = assignment.WindowInfo.Title;
                            if (title.Length > 40)
                                title = title.Substring(0, 37) + "...";
                            hintText.Text = $"{assignment.WindowInfo.ProcessName}: {title}\n(Click to clear)";
                            hintText.Foreground = Brushes.White;
                            hintText.TextAlignment = TextAlignment.Center;
                            button.Background = new SolidColorBrush(Color.FromArgb(100, 0, 122, 204));
                        }
                        else
                        {
                            hintText.Text = "Empty - select window from list";
                            hintText.Foreground = new SolidColorBrush(Color.FromRgb(158, 158, 158));
                            button.Background = new SolidColorBrush(Color.FromArgb(68, 45, 45, 48));
                        }
                    }
                }
            }
        }
    }

    private void LayoutTile_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button button && button.Tag is Layout layout)
        {
            _viewModel.SelectLayoutCommand.Execute(layout);
        }
    }

    private void ZoneButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button button && button.Tag is LayoutZone zone)
        {
            // Clicking a zone toggles its assignment (clears if assigned)
            _viewModel.ToggleZoneAssignmentCommand.Execute(zone);
        }
    }

    private void WindowListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (e.AddedItems.Count > 0 && e.AddedItems[0] is WindowInfo window)
        {
            _viewModel.SelectWindowCommand.Execute(window);
            // Clear selection so same item can be selected again if cleared
            WindowListBox.SelectedItem = null;
        }
    }

    private void ZoneButton_MouseEnter(object sender, MouseEventArgs e)
    {
        if (sender is Button button)
        {
            button.Background = new SolidColorBrush(Color.FromArgb(102, 0, 122, 204));
            button.BorderBrush = new SolidColorBrush(Color.FromRgb(0, 122, 204));
        }
    }

    private void ZoneButton_MouseLeave(object sender, MouseEventArgs e)
    {
        if (sender is Button button && button.Tag is LayoutZone zone)
        {
            var assignment = _viewModel.Assignments.FirstOrDefault(a => a.ZoneId == zone.Id);
            if (assignment?.WindowInfo != null)
            {
                button.Background = new SolidColorBrush(Color.FromArgb(100, 0, 122, 204));
            }
            else
            {
                button.Background = new SolidColorBrush(Color.FromArgb(68, 45, 45, 48));
            }
            button.BorderBrush = new SolidColorBrush(Color.FromRgb(63, 63, 70));
        }
    }

    private void ApplyButton_Click(object sender, RoutedEventArgs e)
    {
        _viewModel.ApplyLayoutCommand.Execute(null);
    }

    private void BackButton_Click(object sender, RoutedEventArgs e)
    {
        _viewModel.CancelCommand.Execute(null);
    }

    private void Background_MouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.OriginalSource == sender)
        {
            _viewModel.CancelCommand.Execute(null);
        }
    }

    private void Window_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            _viewModel.CancelCommand.Execute(null);
            e.Handled = true;
        }
    }

    private T? FindVisualChild<T>(DependencyObject parent) where T : DependencyObject
    {
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);
            if (child is T found)
                return found;

            var result = FindVisualChild<T>(child);
            if (result != null)
                return result;
        }
        return null;
    }
}
