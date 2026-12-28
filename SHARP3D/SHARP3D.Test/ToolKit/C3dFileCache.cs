using System.Collections.Concurrent;

namespace SHARP3D.Test.ToolKit
{
    /// <summary>
    /// Decodes each sample file once per test run, regardless of how many
    /// theories touch it. Keys are normalised full paths, because relative
    /// paths like "..\..\.." resolve against the runner's working directory.
    /// </summary>
    public static class C3dFileCache
    {
        private static readonly ConcurrentDictionary<string, C3dFile> Files = new();

        public static C3dFile Load(string path) =>
            Files.GetOrAdd(Path.GetFullPath(path), p => new C3dFile(p));
    }
}