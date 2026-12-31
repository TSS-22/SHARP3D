using System.Text.RegularExpressions;

namespace SHARP3D.Test.ToolKit
{
    public static class TestingTools
    {
        /// <summary>
        /// Return the JSON and corresponding C3D files from a folder.
        /// </summary>
        /// <param name="folderPath"></param>
        /// <returns>
        ///     <list type="number">
        ///         <item>JSON file list</item>
        ///         <item>C3D file list</item>
        ///     </list>
        /// </returns>
        public static IEnumerable<(string jsonFile, string c3dFile)> GetJsonAndC3dFileList(string folderPath)
        {
            string[] jsonFiles = Directory.GetFiles(folderPath, "*.json");

            return jsonFiles.Select(jsonFile => (jsonFile, Path.ChangeExtension(jsonFile, ".c3d")));
        }

        /// <summary>
        /// Retrieves a collection of C3D file paths from a specified folder.
        /// </summary>
        /// <param name="folderPath">
        /// The path to the folder containing the C3D files.
        /// </param>
        /// <returns>
        /// An <see cref="IEnumerable{T}"/> of <see cref="object"/> arrays,
        /// where each array contains a single string representing the full path to a C3D file.
        /// This format is compatible with xUnit's <see cref="MemberDataAttribute"/> for use in data-driven tests.
        /// </returns>
        /// <remarks>
        /// This method searches the specified folder for files with the ".c3d" extension
        /// and returns their paths as an enumerable of object arrays.
        /// </remarks>
        /// <example>
        /// Usage in an xUnit test class:
        /// <code>
        /// public static IEnumerable<object[]> C3dFilesData => GetC3dFilesData(@"C:\path\to\c3d\files");
        ///
        /// [Theory]
        /// [MemberData(nameof(C3dFilesData))]
        /// public void TestC3dFile(string c3dFilePath)
        /// {
        ///     // Test logic using the provided C3D file path
        /// }
        /// </code>
        /// </example>
        public static IEnumerable<object[]> GetEnumerableC3dFilesData(string folderPath)
        {
            string[] fileList = Directory.GetFiles(folderPath, "*.c3d");
            return fileList.Select(file => new object[] { file });
        }

        public static bool AssertEqual(object x, object y)
        {
            bool test1 = x.Equals(y);
            bool test2 = y.Equals(x);
            bool test3 = x.Equals(x);
            bool test4 = y.Equals(y);
            return test1 && test2 && test3 && test4;
        }

        public static bool AssertInequal(object x, object y)
        {
            bool test1 = !x.Equals(y);
            bool test2 = !y.Equals(x);
            return test1 && test2;
        }

        // Helper method to create an Array of int
        public static Array CreateIntArray(int length, int factor)
        {
            Array array = Array.CreateInstance(typeof(int), length);
            for (int i = 0; i < length; i++)
            {
                array.SetValue(i * factor, i);
            }
            return array;
        }

        // Helper method to create an Array of float
        public static Array CreateFloatArray(int length, float factor)
        {
            Array array = Array.CreateInstance(typeof(float), length);
            for (int i = 0; i < length; i++)
            {
                array.SetValue((float)i * factor, i);
            }
            return array;
        }

        public static float GetScaledDataPoint(long rawValue, int offset, float scale, float generalScale)
        {
            return ((float)rawValue - offset) * scale * generalScale;
        }
    }
}
