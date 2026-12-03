using System.Windows;

namespace MixDeck.Views;

/// <summary>Dark, in-app replacement for MessageBox when asking before a destructive action.</summary>
public partial class ConfirmDialog : Window
{
    ConfirmDialog(string question, string detail, string action)
    {
        InitializeComponent();
        Question.Text = question;
        Detail.Text = detail;
        ActionButton.Content = action;
        ActionButton.SetValue(System.Windows.Automation.AutomationProperties.NameProperty, action);
        Loaded += (_, _) => CancelButton.Focus();
    }

    void Action_Click(object sender, RoutedEventArgs e) => DialogResult = true;

    /// <summary>True when the user chose <paramref name="action"/>.</summary>
    public static bool Ask(string question, string detail, string action)
    {
        var owner = Application.Current?.Windows.OfType<Window>().FirstOrDefault(w => w.IsActive)
                    ?? Application.Current?.MainWindow;
        var dialog = new ConfirmDialog(question, detail, action);
        if (owner is { IsVisible: true })
        {
            dialog.Owner = owner;
            dialog.WindowStartupLocation = WindowStartupLocation.CenterOwner;
        }
        else dialog.WindowStartupLocation = WindowStartupLocation.CenterScreen;
        return dialog.ShowDialog() == true;
    }
}
