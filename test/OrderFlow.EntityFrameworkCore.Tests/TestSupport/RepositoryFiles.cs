namespace OrderFlow.EntityFrameworkCore.Tests.TestSupport;

/// <summary>Files of the repository that the project copies next to the tests.</summary>
internal static class RepositoryFiles
{
    public static string[] ReadLines(string name) =>
        File.ReadAllLines(Path.Combine(AppContext.BaseDirectory, nameof(RepositoryFiles), name));
}
