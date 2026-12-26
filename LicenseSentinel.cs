using System;
using System.IO;
using System.Reflection;

namespace GeodesicGrid
{
    /// <summary>
    /// Makes sure that the license always travels with the DLL: writes it to a text file next to it.
    /// </summary>
    internal static class LicenseSentinel
    {
        /// <summary>
        /// Writes the license file. <see cref="Cell"/> calls this once, the first time a cell is used.
        /// </summary>
        /// <remarks>
        /// GeodesicGrid.dll gives GeodesicGrid-LICENSE.txt. If this code is in a DLL with another name, for example
        /// Other.dll, the file is called Other.dll-GeodesicGrid-LICENSE.txt.
        /// </remarks>
        public static void Run()
        {
            Assembly assembly = Assembly.GetExecutingAssembly();
            string path = assembly.Location;

            if (!Path.GetFileName(path).Equals("GeodesicGrid.dll", StringComparison.OrdinalIgnoreCase))
            {
                path += "-GeodesicGrid";
            }
            else
            {
                path = Path.ChangeExtension(path, null);
            }

            // The text is embedded in the DLL by the build: see Directory.Build.targets.
            string text = new StreamReader(assembly.GetManifestResourceStream("GeodesicGrid.GeodesicGrid-LICENSE.txt")).ReadToEnd();
            File.WriteAllText(path + "-LICENSE.txt", text);
        }
    }
}