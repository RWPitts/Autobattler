using System.IO;
using Autobattler.Run;
using UnityEditor;
using UnityEngine;

namespace Autobattler.EditorTools
{
    /// <summary>
    /// The Autobattler / Balance Report button: loads the run content assets, measures the units and enemy groups with
    /// <see cref="BalanceReport"/> and prints the result to the Console and to <c>Temp/BalanceReport.txt</c> (not committed).
    /// </summary>
    public static class BalanceReportMenu
    {
        private const string REPORT_PATH = "Temp/BalanceReport.txt";

        [MenuItem("Autobattler/Balance Report")]
        public static void Run()
        {
            RunContentAsset content = FindRunContent();
            if (content == null)
            {
                Debug.LogError("Balance report: no RunContentAsset found in the project.");
                return;
            }

            string report = BalanceReport.Build(content.Units.BuildCatalog(), content.Units.DefinitionOf, content.Groups.BuildCatalog());
            Directory.CreateDirectory(Path.GetDirectoryName(REPORT_PATH));
            File.WriteAllText(REPORT_PATH, report);
            Debug.Log(report);
            Debug.Log("Balance report written to " + Path.GetFullPath(REPORT_PATH));
        }

        private static RunContentAsset FindRunContent()
        {
            string[] guids = AssetDatabase.FindAssets("t:RunContentAsset");
            return guids.Length == 0 ? null : AssetDatabase.LoadAssetAtPath<RunContentAsset>(AssetDatabase.GUIDToAssetPath(guids[0]));
        }
    }
}
