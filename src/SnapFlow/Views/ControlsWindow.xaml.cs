using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using SnapFlow.ViewModels;

namespace SnapFlow.Views;

public partial class ControlsWindow : Window
{
    private readonly ControlsViewModel _viewModel;

    public ControlsWindow(ControlsViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        DataContext = _viewModel;

        _viewModel.CloseRequested += (s, e) => Close();

        Loaded += ControlsWindow_Loaded;
    }

    private async void ControlsWindow_Loaded(object sender, RoutedEventArgs e)
    {
        await _viewModel.InitializeAsync();
    }

    private void Tab_Checked(object sender, RoutedEventArgs e)
    {
        if (LayoutsPanel == null || SettingsPanel == null)
            return;

        if (sender == LayoutsTab)
        {
            LayoutsPanel.Visibility = Visibility.Visible;
            SettingsPanel.Visibility = Visibility.Collapsed;
        }
        else if (sender == SettingsTab)
        {
            LayoutsPanel.Visibility = Visibility.Collapsed;
            SettingsPanel.Visibility = Visibility.Visible;
        }
    }

    private void NewLayout_Click(object sender, RoutedEventArgs e)
    {
        _viewModel.NewLayoutCommand.Execute(null);
    }

    private void Import_Click(object sender, RoutedEventArgs e)
    {
        _viewModel.ImportLayoutsCommand.Execute(null);
    }

    private void Export_Click(object sender, RoutedEventArgs e)
    {
        _viewModel.ExportLayoutsCommand.Execute(null);
    }

    private void ApplyLayout_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button button && button.Tag is LayoutWithBinding layout)
        {
            _viewModel.ApplyLayoutCommand.Execute(layout);
        }
    }

    private void SetHotkey_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button button && button.Tag is LayoutWithBinding layout)
        {
            _viewModel.StartCaptureHotkeyCommand.Execute(layout);
        }
    }

    private void EditLayout_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button button && button.Tag is LayoutWithBinding layout)
        {
            _viewModel.EditLayoutCommand.Execute(layout);
        }
    }

    private void DeleteLayout_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button button && button.Tag is LayoutWithBinding layout)
        {
            var result = MessageBox.Show(
                $"Are you sure you want to delete '{layout.Layout.Name}'?",
                "Delete Layout",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result == MessageBoxResult.Yes)
            {
                _viewModel.DeleteLayoutCommand.Execute(layout);
            }
        }
    }

    private void ToggleEnabled_Click(object sender, RoutedEventArgs e)
    {
        if (sender is CheckBox checkBox && checkBox.Tag is LayoutWithBinding layout)
        {
            // The binding already updated the value, so we just need to save
            _viewModel.ToggleLayoutEnabledCommand.Execute(layout);
        }
    }

    private void SaveHotkey_Click(object sender, RoutedEventArgs e)
    {
        _viewModel.SaveCapturedHotkeyCommand.Execute(null);
    }

    private void CancelHotkey_Click(object sender, RoutedEventArgs e)
    {
        _viewModel.CancelCaptureHotkeyCommand.Execute(null);
    }

    private void ClearHotkey_Click(object sender, RoutedEventArgs e)
    {
        if (_viewModel.SelectedLayout != null)
        {
            _viewModel.ClearHotkeyCommand.Execute(_viewModel.SelectedLayout);
            _viewModel.CancelCaptureHotkeyCommand.Execute(null);
        }
    }

    private void SaveSettings_Click(object sender, RoutedEventArgs e)
    {
        _viewModel.SaveSettingsCommand.Execute(null);
    }

    private void Window_KeyDown(object sender, KeyEventArgs e)
    {
        if (_viewModel.IsCapturingHotkey)
        {
            // Get actual modifier keys
            var modifiers = Keyboard.Modifiers;

            _viewModel.ProcessKeyDown(e.Key == Key.System ? e.SystemKey : e.Key, modifiers);
            e.Handled = true;
        }
        else if (e.Key == Key.Escape)
        {
            Close();
            e.Handled = true;
        }
    }
}
