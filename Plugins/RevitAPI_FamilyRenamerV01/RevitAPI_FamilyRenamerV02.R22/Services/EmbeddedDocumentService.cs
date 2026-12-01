using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Windows;

namespace RevitAPI_FamilyRenamerV02.R22.Services
{
    public static class EmbeddedDocumentService
    {
        private const string TempFolderName = "Solo Family Renamer";
        private const string PrivacyPolicyResourceName =
            "RevitAPI_FamilyRenamerV02.R22.Resources.Documentation.PrivacyPolicy.html";
        private const string UserGuideResourceName =
            "RevitAPI_FamilyRenamerV02.R22.Resources.Documentation.Solo-Family-Renamer-User-Guide.pdf";
        private const string PrivacyPolicyFileName = "PrivacyPolicy.html";
        private const string UserGuideFileName = "Solo-Family-Renamer-User-Guide.pdf";
        private const string DialogTitle = "Solo · Family Renamer";

        public static void OpenPrivacyPolicy()
        {
            OpenEmbeddedDocument(PrivacyPolicyResourceName, PrivacyPolicyFileName);
        }

        public static void OpenUserGuide()
        {
            OpenEmbeddedDocument(UserGuideResourceName, UserGuideFileName);
        }

        private static void OpenEmbeddedDocument(string resourceName, string fileName)
        {
            try
            {
                string directory = Path.Combine(Path.GetTempPath(), TempFolderName);
                Directory.CreateDirectory(directory);
                string filePath = Path.Combine(directory, fileName);
                ExtractResource(resourceName, filePath);
                Process.Start(new ProcessStartInfo
                {
                    FileName = filePath,
                    UseShellExecute = true
                });
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Could not open the document." + Environment.NewLine + Environment.NewLine + ex.Message,
                    DialogTitle,
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
            }
        }

        private static void ExtractResource(string resourceName, string filePath)
        {
            Assembly assembly = typeof(EmbeddedDocumentService).Assembly;
            using (Stream stream = assembly.GetManifestResourceStream(resourceName))
            {
                if (stream == null)
                {
                    throw new InvalidOperationException(
                        "The document is missing from the plugin package (" + resourceName + ").");
                }

                using (FileStream fileStream = File.Create(filePath))
                {
                    stream.CopyTo(fileStream);
                }
            }
        }
    }
}
