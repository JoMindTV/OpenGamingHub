using System.Windows;
using System.Windows.Input;

namespace DS4WinWPF.DS4Forms
{
    public enum ViiperSetupPromptDecision
    {
        NotNow,
        InstallStandard,
        InstallPortable,
    }

    public partial class ViiperSetupPrompt : Window
    {
        private readonly bool mandatoryRepairRequired;

        public ViiperSetupPromptDecision Decision { get; private set; } =
            ViiperSetupPromptDecision.NotNow;

        public bool SuppressFuturePrompts =>
            suppressPromptCheck.IsChecked == true;

        public bool ExitApplicationRequested => false;

        public ViiperSetupPrompt(string currentStatus,
            string existingViiperPath, bool citrixUsbMonitorConflict = false,
            bool verifiedUpdateRequired = false,
            bool usbipReplacementRequired = false,
            bool mandatoryRepairRequired = false)
        {
            this.mandatoryRepairRequired = mandatoryRepairRequired ||
                verifiedUpdateRequired;
            InitializeComponent();
            statusText.Text = currentStatus;

            if (citrixUsbMonitorConflict)
            {
                headingText.Text = "VIIPER paused for system safety";
                summaryText.Text =
                    "A conflicting Citrix USB monitor is active.";
                requirementsText.Text =
                    "• Disable Citrix generic USB redirection only\n" +
                    "• Restart Windows before VIIPER starts again";
                installButton.Content = "Disable conflicting USB monitor";
                installPortableButton.Visibility = Visibility.Collapsed;
                portableWarningPanel.Visibility = Visibility.Collapsed;
                suppressPromptCheck.Visibility = Visibility.Collapsed;
                notNowButton.Content = "Continue without virtual output";
                closeButton.ToolTip = "Continue without virtual output";
                return;
            }

            if (!string.IsNullOrWhiteSpace(existingViiperPath))
            {
                existingViiperPathText.Text = existingViiperPath;
                existingViiperPanel.Visibility = Visibility.Visible;
            }

            if (verifiedUpdateRequired)
            {
                headingText.Text = usbipReplacementRequired
                    ? "USB-IP version must be replaced"
                    : "VIIPER verification failed";
                summaryText.Text = usbipReplacementRequired
                    ? currentStatus
                    : "The installed VIIPER does not match this Nexus package.";
                requirementsHeadingText.Text = "Verified update required";
                requirementsText.Text = usbipReplacementRequired
                    ? "• Install and verify bundled VIIPER 0.1.9-rc4.6.6\n" +
                      "• Safely remove the unsupported USB-IP package\n" +
                      "• Restart, then finish installing USB-IP 0.9.7.7"
                    : "• Install the exact bundled VIIPER build\n" +
                      "• Keep your existing installation location\n" +
                      "• The unverified backend will not be started";
                installButton.Content = usbipReplacementRequired
                    ? "Repair VIIPER + USB-IP"
                    : "Install / Repair";
                installPortableButton.Content =
                    "Keep Nexus portable";
                existingViiperPanel.Visibility = Visibility.Collapsed;
                suppressPromptCheck.Visibility = Visibility.Collapsed;
                notNowButton.Content = "Continue without virtual output";
                closeButton.ToolTip = "Continue without virtual output";
            }
            else if (this.mandatoryRepairRequired)
            {
                headingText.Text = "VIIPER setup required";
                summaryText.Text = currentStatus;
                requirementsHeadingText.Text = "Required for virtual controller output";
                requirementsText.Text =
                    "• Install the bundled VIIPER 0.1.9-rc4.6.6 build\n" +
                    "• Install and verify USB-IP 0.9.7.7\n" +
                    "• Start virtual controller output only after the runtime probe passes";
                installButton.Content = "Install / Repair";
                installPortableButton.Content = "Keep Nexus portable";
                suppressPromptCheck.Visibility = Visibility.Collapsed;
                notNowButton.Content = "Continue without virtual output";
                closeButton.ToolTip = "Continue without virtual output";
            }
            if (currentStatus?.Contains("another viiper.exe") == true)
            {
                headingText.Text = "Another VIIPER copy is running";
                summaryText.Text = "Nexus needs its verified copy. Close the other VIIPER instance or use Install / Repair and review the Windows permission prompt.";
            }
        }

        private void TitleBar_MouseLeftButtonDown(object sender,
            MouseButtonEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed)
            {
                DragMove();
            }
        }

        private void InstallButton_Click(object sender, RoutedEventArgs e)
        {
            Decision = ViiperSetupPromptDecision.InstallStandard;
            DialogResult = true;
        }

        private void InstallPortableButton_Click(object sender,
            RoutedEventArgs e)
        {
            Decision = ViiperSetupPromptDecision.InstallPortable;
            DialogResult = true;
        }

        private void NotNowButton_Click(object sender, RoutedEventArgs e)
        {
            Decision = ViiperSetupPromptDecision.NotNow;
            DialogResult = false;
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            Decision = ViiperSetupPromptDecision.NotNow;
            DialogResult = false;
        }
    }
}
