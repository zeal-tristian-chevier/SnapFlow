using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using SnapFlow.ViewModels;

namespace SnapFlow.Views;

public partial class LayoutEditorWindow : Window
{
    private readonly LayoutEditorViewModel _viewModel;
    private bool _isDrawing;
    private Point _drawStartPoint;
    private Rectangle? _drawingRect;
    private readonly Dictionary<string, Rectangle> _zoneRectangles = new();

    public LayoutEditorWindow(LayoutEditorViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        DataContext = _viewModel;

        _viewModel.CloseRequested += (s, e) => Close();
        _viewModel.PropertyChanged += ViewModel_PropertyChanged;
        _viewModel.Zones.CollectionChanged += Zones_CollectionChanged;

        Loaded += LayoutEditorWindow_Loaded;
        SizeChanged += LayoutEditorWindow_SizeChanged;
    }

    private async void LayoutEditorWindow_Loaded(object sender, RoutedEventArgs e)
    {
        await _viewModel.LoadSettingsAsync();
        RenderGrid();
        RenderZones();
        UpdateInstructionsVisibility();
    }

    private void LayoutEditorWindow_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        RenderGrid();
        RenderZones();
    }

    private void ViewModel_PropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(LayoutEditorViewModel.GridSize) ||
            e.PropertyName == nameof(LayoutEditorViewModel.ShowGrid))
        {
            RenderGrid();
        }
        else if (e.PropertyName == nameof(LayoutEditorViewModel.SelectedZone))
        {
            UpdateZoneSelection();
        }
    }

    private void Zones_CollectionChanged(object? sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
    {
        RenderZones();
        UpdateInstructionsVisibility();
    }

    private void UpdateInstructionsVisibility()
    {
        InstructionsPanel.Visibility = _viewModel.Zones.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private void RenderGrid()
    {
        // Remove old grid lines
        var gridLines = EditorCanvas.Children.OfType<Line>().Where(l => l.Tag?.ToString() == "grid").ToList();
        foreach (var line in gridLines)
        {
            EditorCanvas.Children.Remove(line);
        }

        if (!_viewModel.ShowGrid)
            return;

        var width = EditorCanvas.ActualWidth;
        var height = EditorCanvas.ActualHeight;
        var gridSize = _viewModel.GridSize;

        var cellWidth = width / gridSize;
        var cellHeight = height / gridSize;

        var gridBrush = new SolidColorBrush(Color.FromArgb(40, 255, 255, 255));

        // Vertical lines
        for (int i = 1; i < gridSize; i++)
        {
            var line = new Line
            {
                X1 = i * cellWidth,
                Y1 = 0,
                X2 = i * cellWidth,
                Y2 = height,
                Stroke = gridBrush,
                StrokeThickness = 1,
                Tag = "grid"
            };
            EditorCanvas.Children.Insert(0, line);
        }

        // Horizontal lines
        for (int i = 1; i < gridSize; i++)
        {
            var line = new Line
            {
                X1 = 0,
                Y1 = i * cellHeight,
                X2 = width,
                Y2 = i * cellHeight,
                Stroke = gridBrush,
                StrokeThickness = 1,
                Tag = "grid"
            };
            EditorCanvas.Children.Insert(0, line);
        }
    }

    private void RenderZones()
    {
        // Remove old zone rectangles
        var oldRects = EditorCanvas.Children.OfType<Rectangle>().Where(r => r.Tag?.ToString()?.StartsWith("zone:") == true).ToList();
        foreach (var rect in oldRects)
        {
            EditorCanvas.Children.Remove(rect);
        }

        // Remove old zone labels
        var oldLabels = EditorCanvas.Children.OfType<TextBlock>().Where(t => t.Tag?.ToString()?.StartsWith("label:") == true).ToList();
        foreach (var label in oldLabels)
        {
            EditorCanvas.Children.Remove(label);
        }

        _zoneRectangles.Clear();

        var width = EditorCanvas.ActualWidth;
        var height = EditorCanvas.ActualHeight;

        foreach (var zone in _viewModel.Zones)
        {
            var rect = new Rectangle
            {
                Width = zone.Width * width,
                Height = zone.Height * height,
                Fill = new SolidColorBrush(Color.FromArgb(100, 0, 122, 204)),
                Stroke = zone == _viewModel.SelectedZone
                    ? new SolidColorBrush(Color.FromRgb(0, 122, 204))
                    : new SolidColorBrush(Color.FromRgb(63, 63, 70)),
                StrokeThickness = zone == _viewModel.SelectedZone ? 3 : 2,
                RadiusX = 4,
                RadiusY = 4,
                Tag = $"zone:{zone.Id}",
                Cursor = Cursors.Hand
            };

            rect.MouseLeftButtonDown += ZoneRect_MouseLeftButtonDown;

            Canvas.SetLeft(rect, zone.X * width);
            Canvas.SetTop(rect, zone.Y * height);
            EditorCanvas.Children.Add(rect);
            _zoneRectangles[zone.Id] = rect;

            // Add label
            var label = new TextBlock
            {
                Text = zone.Name,
                Foreground = Brushes.White,
                FontWeight = FontWeights.SemiBold,
                Tag = $"label:{zone.Id}"
            };

            Canvas.SetLeft(label, zone.X * width + 8);
            Canvas.SetTop(label, zone.Y * height + 8);
            EditorCanvas.Children.Add(label);
        }
    }

    private void UpdateZoneSelection()
    {
        foreach (var kvp in _zoneRectangles)
        {
            var isSelected = _viewModel.SelectedZone?.Id == kvp.Key;
            kvp.Value.Stroke = isSelected
                ? new SolidColorBrush(Color.FromRgb(0, 122, 204))
                : new SolidColorBrush(Color.FromRgb(63, 63, 70));
            kvp.Value.StrokeThickness = isSelected ? 3 : 2;
        }
    }

    private void ZoneRect_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (sender is Rectangle rect && rect.Tag?.ToString()?.StartsWith("zone:") == true)
        {
            var zoneId = rect.Tag.ToString()!.Substring(5);
            var zone = _viewModel.Zones.FirstOrDefault(z => z.Id == zoneId);
            if (zone != null)
            {
                _viewModel.SelectZoneCommand.Execute(zone);
                e.Handled = true;
            }
        }
    }

    private void Canvas_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        // Start drawing if clicking on canvas or grid lines (not on existing zones)
        var source = e.OriginalSource as FrameworkElement;
        var isZone = source?.Tag?.ToString()?.StartsWith("zone:") == true;

        if (!isZone)
        {
            _isDrawing = true;
            _drawStartPoint = e.GetPosition(EditorCanvas);

            // Snap to grid
            var canvasSize = new Size(EditorCanvas.ActualWidth, EditorCanvas.ActualHeight);
            _drawStartPoint = _viewModel.SnapToGrid(_drawStartPoint, canvasSize);

            _drawingRect = new Rectangle
            {
                Fill = new SolidColorBrush(Color.FromArgb(50, 0, 122, 204)),
                Stroke = new SolidColorBrush(Color.FromRgb(0, 122, 204)),
                StrokeThickness = 2,
                StrokeDashArray = new DoubleCollection { 4, 2 },
                RadiusX = 4,
                RadiusY = 4
            };

            Canvas.SetLeft(_drawingRect, _drawStartPoint.X);
            Canvas.SetTop(_drawingRect, _drawStartPoint.Y);
            EditorCanvas.Children.Add(_drawingRect);

            EditorCanvas.CaptureMouse();
        }
    }

    private void Canvas_MouseMove(object sender, MouseEventArgs e)
    {
        if (_isDrawing && _drawingRect != null)
        {
            var currentPoint = e.GetPosition(EditorCanvas);
            var canvasSize = new Size(EditorCanvas.ActualWidth, EditorCanvas.ActualHeight);
            currentPoint = _viewModel.SnapToGrid(currentPoint, canvasSize);

            var x = Math.Min(_drawStartPoint.X, currentPoint.X);
            var y = Math.Min(_drawStartPoint.Y, currentPoint.Y);
            var width = Math.Abs(currentPoint.X - _drawStartPoint.X);
            var height = Math.Abs(currentPoint.Y - _drawStartPoint.Y);

            Canvas.SetLeft(_drawingRect, x);
            Canvas.SetTop(_drawingRect, y);
            _drawingRect.Width = width;
            _drawingRect.Height = height;
        }
    }

    private void Canvas_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (_isDrawing && _drawingRect != null)
        {
            EditorCanvas.ReleaseMouseCapture();
            _isDrawing = false;

            var canvasWidth = EditorCanvas.ActualWidth;
            var canvasHeight = EditorCanvas.ActualHeight;

            var x = Canvas.GetLeft(_drawingRect);
            var y = Canvas.GetTop(_drawingRect);
            var width = _drawingRect.Width;
            var height = _drawingRect.Height;

            EditorCanvas.Children.Remove(_drawingRect);
            _drawingRect = null;

            // Minimum size check (at least one grid cell)
            var minSize = Math.Min(canvasWidth, canvasHeight) / _viewModel.GridSize;
            if (width >= minSize && height >= minSize)
            {
                // Convert to percentage
                var bounds = new Rect(
                    x / canvasWidth,
                    y / canvasHeight,
                    width / canvasWidth,
                    height / canvasHeight
                );

                _viewModel.AddZoneCommand.Execute(bounds);
            }
        }
    }

    private void DeleteZone_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button button && button.Tag is EditableZone zone)
        {
            _viewModel.DeleteZoneCommand.Execute(zone);
        }
    }

    private void ClearAll_Click(object sender, RoutedEventArgs e)
    {
        var result = MessageBox.Show(
            "Are you sure you want to clear all zones?",
            "Clear All Zones",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);

        if (result == MessageBoxResult.Yes)
        {
            _viewModel.ClearAllZonesCommand.Execute(null);
        }
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        _viewModel.SaveCommand.Execute(null);
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        _viewModel.CancelCommand.Execute(null);
    }

    private void Window_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            _viewModel.CancelCommand.Execute(null);
            e.Handled = true;
        }
        else if (e.Key == Key.Delete && _viewModel.SelectedZone != null)
        {
            _viewModel.DeleteZoneCommand.Execute(_viewModel.SelectedZone);
            e.Handled = true;
        }
    }
}
