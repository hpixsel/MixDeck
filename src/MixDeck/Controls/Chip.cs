using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace MixDeck.Controls;

/// <summary>App chip surface: a Border (so drag and click handling stay as they are) that screen readers see as a button.
/// Their "invoke" raises ButtonBase.Click on it.</summary>
public sealed class Chip : Border
{
    protected override AutomationPeer OnCreateAutomationPeer() => new Peer(this);

    sealed class Peer(Chip owner) : FrameworkElementAutomationPeer(owner), IInvokeProvider
    {
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Button;
        protected override string GetClassNameCore() => "AppChip";
        public override object GetPattern(PatternInterface pattern) => pattern == PatternInterface.Invoke ? this : base.GetPattern(pattern);
        public void Invoke() => owner.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent, owner));
    }
}
