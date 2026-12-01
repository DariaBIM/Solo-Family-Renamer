using System;
using System.Diagnostics;
using System.Reflection;
using System.Windows;
using RevitAPI_FamilyRenamerV02.R22.Services;

namespace RevitAPI_FamilyRenamerV02.R22.Views
{
    public partial class AboutWindow : Window
    {
        private const string DocumentationUrl = "https://curse-speedwell-ad3.notion.site/RevitAPI_FamilyRenamerV02-2024-38036a83621180f783d1f504f3c85ea5";

        public AboutWindow()
        {
            InitializeComponent();
            VersionRun.Text = ReadProductVersion();
        }

        public string RevitYear
        {
            get { return RevitYearRun.Text; }
            set { RevitYearRun.Text = value ?? string.Empty; }
        }

        private static string ReadProductVersion()
        {
            Assembly assembly = typeof(AboutWindow).Assembly;
            AssemblyInformationalVersionAttribute informational =
                (AssemblyInformationalVersionAttribute)Attribute.GetCustomAttribute(
                    assembly,
                    typeof(AssemblyInformationalVersionAttribute));
            if (informational != null && !string.IsNullOrWhiteSpace(informational.InformationalVersion))
            {
                return informational.InformationalVersion;
            }

            Version version = assembly.GetName().Version;
            if (version == null)
            {
                return string.Empty;
            }

            return version.Major + "." + version.Minor + "." + version.Build;
        }

        private void DocumentationLink_Click(object sender, RoutedEventArgs e)
        {
            OpenDocumentation();
        }

        private void PrivacyPolicyButton_Click(object sender, RoutedEventArgs e)
        {
            EmbeddedDocumentService.OpenPrivacyPolicy();
        }

        private void UserGuideButton_Click(object sender, RoutedEventArgs e)
        {
            EmbeddedDocumentService.OpenUserGuide();
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private static void OpenDocumentation()
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = DocumentationUrl,
                UseShellExecute = true
            });
        }
    }
}
