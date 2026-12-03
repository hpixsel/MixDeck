using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using MixDeck.ViewModels;

namespace MixDeck.Views;

public partial class WizardView : UserControl
{
    public WizardView()
    {
        InitializeComponent();
        Logo.Source = AppIcon.CreateImage(96);
        // Focus sits on Next/Let's go, so Enter walks through the setup; Skip is never the default because it ends setup for good
        IsVisibleChanged += (_, _) => { if (IsVisible) FocusPrimary(); };
        DataContextChanged += (_, e) =>
        {
            if (e.OldValue is INotifyPropertyChanged old) old.PropertyChanged -= OnVmChanged;
            if (e.NewValue is INotifyPropertyChanged vm) vm.PropertyChanged += OnVmChanged;
        };
    }

    void OnVmChanged(object? sender, PropertyChangedEventArgs e)
    {
        // Back and Next hide on the first and last step; don't let focus fall out of the dialog with them
        if (e.PropertyName == nameof(MainViewModel.WizardStep) && IsVisible) FocusPrimary(onlyIfLost: true);
    }

    /// <summary>Runs after the step's buttons have updated their visibility.</summary>
    void FocusPrimary(bool onlyIfLost = false) => Dispatcher.BeginInvoke(() =>
    {
        if (onlyIfLost && Panel.IsKeyboardFocusWithin) return;
        if (NextButton.IsVisible) NextButton.Focus();
        else FinishButton.Focus();
    }, System.Windows.Threading.DispatcherPriority.Input);
}
