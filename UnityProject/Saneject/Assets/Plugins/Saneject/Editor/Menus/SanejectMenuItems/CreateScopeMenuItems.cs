using System.ComponentModel;
using System.IO;
using Plugins.Saneject.Editor.Utilities;
using Plugins.Saneject.Runtime.Settings;
using UnityEditor;
using UnityEngine;

// ReSharper disable InconsistentNaming
// @formatter:off

namespace Plugins.Saneject.Editor.Menus.SanejectMenuItems
{
    [EditorBrowsable(EditorBrowsableState.Never)]
    public static class CreateScopeMenuItems
    {
        #region Menu item methods

        [MenuItem("Saneject/Create New Scope", false, SanejectMenuPriority.CreateNewScope.Item),
         MenuItem("Assets/Saneject/Create New Scope", false, SanejectMenuPriority.CreateNewScope.Item)]
        private static void CreateNewScope()
        {
            string folderPath = GetSelectedFolder();

            // Ask user for class name
            string filePath = EditorUtility.SaveFilePanel
            (
                title: "Create New Scope",
                directory: folderPath,
                defaultName: "NewScope",
                extension: "cs"
            );

            if (string.IsNullOrEmpty(filePath))
                return;

            string className = Path.GetFileNameWithoutExtension(filePath);

            // Derive namespace if enabled
            string namespaceLine = ProjectSettings.GenerateScopeNamespaceFromFolder
                ? NamespaceUtility.GetNamespaceFromFullPath(Path.GetDirectoryName(filePath))
                : string.Empty;

            File.WriteAllText(filePath, GetCodeString(className, namespaceLine));
            AssetDatabase.Refresh();
        }

        #endregion

        #region Helper methods

        private static string GetSelectedFolder()
        {
            string path = "Assets";

            foreach (Object obj in Selection.GetFiltered(typeof(Object), SelectionMode.Assets))
            {
                path = AssetDatabase.GetAssetPath(obj);

                if (File.Exists(path))
                    path = Path.GetDirectoryName(path);

                break;
            }

            return Path.GetFullPath(path ?? string.Empty);
        }

        private static string GetCodeString(
            string className,
            string namespaceLine)
        {
            if (string.IsNullOrEmpty(namespaceLine))
                return
$@"using Plugins.Saneject.Runtime.Scopes;

public class {className} : Scope
{{
    protected override void DeclareBindings()
    {{
    }}
}}";

            return
$@"using Plugins.Saneject.Runtime.Scopes;

{namespaceLine}
{{
    public class {className} : Scope
    {{
        protected override void DeclareBindings()
        {{
        }}
    }}
}}";
        }

        #endregion
    }
}