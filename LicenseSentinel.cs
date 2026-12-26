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
            using StreamReader reader = new(assembly.GetManifestResourceStream("GeodesicGrid.GeodesicGrid-LICENSE.txt"));
            string text = reader.ReadToEnd();

            try
            {
                File.WriteAllText(path + "-LICENSE.txt", text);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                // The folder or the file cannot be written to. Carry on without the file: an exception here
                // would make Cell, and with it the whole library, unusable until the game restarts.
            }
        }
    }
}