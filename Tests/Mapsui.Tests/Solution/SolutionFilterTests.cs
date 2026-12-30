using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json.Nodes;
using System.Xml.Linq;
using NUnit.Framework;

namespace Mapsui.Tests.Solution;

// Visual Studio loads only the projects that a solution filter (.slnf) lists. A project that is referenced
// by a listed project but is not listed itself makes the NuGet restore in Visual Studio fail with
// "Unable to find project information for ..." (NU1105). 'dotnet build' and 'dotnet restore' follow the
// references anyway, so the CI builds of the filters do not notice a missing entry. These tests do.
// A shared project (.shproj) that is not listed breaks nothing, but its files are then missing from
// Solution Explorer, so it is required too.
//
// The project files are read as XML and are not evaluated by MSBuild, so the tests need no workloads.
// The limits of that are described in docs/general/markdown/building-mapsui.md.
[TestFixture]
public class SolutionFilterTests
{
    private const string _solutionFile = "Mapsui.slnx";
    private static readonly string _root = FindRepositoryRoot();

    public static IEnumerable<string> SolutionFilters() =>
        Directory.GetFiles(_root, "*.slnf").Select(f => Path.GetFileName(f)!).Order(StringComparer.Ordinal);

    [Test]
    public void SolutionFiltersAreFound() =>
        Assert.That(SolutionFilters(), Is.Not.Empty, $"No solution filters found in '{_root}'.");

    [TestCaseSource(nameof(SolutionFilters))]
    public void FilterContainsAllReferencedProjects(string filter)
    {
        var projects = ReadFilterProjects(filter);
        var listed = projects.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var problems = new List<string>();

        // Walk the references of the listed projects, and the references of those, to the end.
        var queue = new Queue<string>(projects.Where(ProjectFileExists));
        var visited = queue.ToHashSet(StringComparer.OrdinalIgnoreCase);
        while (queue.Count > 0)
        {
            var project = queue.Dequeue();
            foreach (var reference in ReadProjectReferences(project, problems))
            {
                if (!visited.Add(reference))
                    continue;
                if (!ProjectFileExists(reference))
                {
                    problems.Add($"'{project}' references '{reference}', which does not exist.");
                    continue;
                }
                if (!listed.Contains(reference))
                    problems.Add($"'{reference}' is missing. It is referenced by '{project}'. " +
                        $"Add this line to the \"projects\" list: \"{ToFilterPath(reference).Replace("\\", "\\\\")}\",");
                queue.Enqueue(reference);
            }
        }

        if (problems.Count > 0)
            Assert.Fail($"{filter} does not list every project that its projects reference. Visual Studio cannot restore " +
                $"or build such a filter.{Environment.NewLine}{string.Join(Environment.NewLine, problems)}");
    }

    [TestCaseSource(nameof(SolutionFilters))]
    public void FilterListsOnlyProjectsOfTheSolution(string filter)
    {
        var solutionProjects = ReadSolutionProjects();
        var problems = new List<string>();

        foreach (var project in ReadFilterProjects(filter))
        {
            if (!ProjectFileExists(project))
                problems.Add($"'{project}' does not exist. Remove or correct the entry.");
            else if (!solutionProjects.Contains(project))
                problems.Add($"'{project}' is not in {_solutionFile}. A filter can only show projects of its solution: add the project to {_solutionFile}.");
        }

        if (problems.Count > 0)
            Assert.Fail($"{filter} lists projects that Visual Studio cannot load.{Environment.NewLine}{string.Join(Environment.NewLine, problems)}");
    }

    private static List<string> ReadFilterProjects(string filter)
    {
        var solution = JsonNode.Parse(System.IO.File.ReadAllText(Path.Combine(_root, filter)))!["solution"]!;
        Assert.That((string?)solution["path"], Is.EqualTo(_solutionFile), $"{filter} should be a filter of {_solutionFile}.");
        return [.. solution["projects"]!.AsArray().Select(p => Normalize((string)p!))];
    }

    private static HashSet<string> ReadSolutionProjects() =>
        XDocument.Load(Path.Combine(_root, _solutionFile)).Descendants("Project")
            .Select(p => Normalize((string)p.Attribute("Path")!))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Returns the ProjectReferences of a project, and the shared projects (.shproj) whose .projitems file it
    /// imports, as paths relative to the repository root. They are read from
    /// the project file, from the files in the repository that it imports, and from the Directory.Build.props
    /// and Directory.Build.targets files above it. Conditions are ignored: Visual Studio needs a project that
    /// is referenced for only one target framework just as much.
    /// </summary>
    private static List<string> ReadProjectReferences(string project, List<string> problems)
    {
        var references = new List<string>();
        var projectDirectory = Path.GetDirectoryName(project)!;
        if (!project.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase))
            return references; // A shared project (.shproj) cannot have project references.

        var files = new Queue<string>([project, .. DirectoryBuildFiles(projectDirectory)]);
        var visited = files.ToHashSet(StringComparer.OrdinalIgnoreCase);
        while (files.Count > 0)
        {
            var file = files.Dequeue();
            var document = XDocument.Load(Path.Combine(_root, file));

            foreach (var element in document.Descendants().Where(e => e.Name.LocalName == "ProjectReference"))
            {
                var include = (string?)element.Attribute("Include") ?? (string?)element.Attribute("Update");
                foreach (var path in (include ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                {
                    // Without MSBuild a property or a wildcard cannot be resolved. Failing is better than a guard that silently skips it.
                    if (path.Contains('$') || path.Contains('*') || path.Contains('@'))
                        problems.Add($"'{file}' has the ProjectReference '{path}', which this test cannot resolve. Use a plain relative path, or extend {nameof(SolutionFilterTests)}.");
                    else
                        // MSBuild resolves an item relative to the project, also when an imported file declares it.
                        references.Add(Normalize(Path.Combine(projectDirectory, path)));
                }
            }

            foreach (var element in document.Descendants().Where(e => e.Name.LocalName == "Import"))
            {
                var import = (string?)element.Attribute("Project");
                // Imports with a property point to the SDK or to a NuGet package, not to a file of this repository.
                if (import is null || import.Contains('$') || import.Contains('*'))
                    continue;
                var importedFile = Normalize(Path.Combine(Path.GetDirectoryName(file)!, import));
                if (!ProjectFileExists(importedFile) || !visited.Add(importedFile))
                    continue;
                files.Enqueue(importedFile);

                // The files of a shared project are in a .projitems file, which the using project imports. The
                // shared project itself (.shproj) is what Visual Studio shows, so it counts as referenced.
                var sharedProject = Path.ChangeExtension(importedFile, ".shproj");
                if (importedFile.EndsWith(".projitems", StringComparison.OrdinalIgnoreCase) && ProjectFileExists(sharedProject))
                    references.Add(sharedProject);
            }
        }

        return references;
    }

    private static IEnumerable<string> DirectoryBuildFiles(string projectDirectory)
    {
        // MSBuild imports only the nearest file of each name. Reading all of them can only find more references.
        for (var directory = projectDirectory; directory is not null; directory = Path.GetDirectoryName(directory))
            foreach (var name in new[] { "Directory.Build.props", "Directory.Build.targets" })
                if (ProjectFileExists(Path.Combine(directory, name)))
                    yield return Path.Combine(directory, name);
    }

    private static bool ProjectFileExists(string relativePath) => System.IO.File.Exists(Path.Combine(_root, relativePath));

    /// <summary>
    /// Resolves '..' and returns the path relative to the repository root. Project files and solution filters
    /// use backslashes, which are not directory separators on Linux and macOS.
    /// </summary>
    private static string Normalize(string relativePath)
    {
        var fullPath = Path.GetFullPath(Path.Combine(_root, relativePath.Replace('\\', Path.DirectorySeparatorChar)));
        return Path.GetRelativePath(_root, fullPath);
    }

    /// <summary> The path as a solution filter writes it. </summary>
    private static string ToFilterPath(string relativePath) => relativePath.Replace(Path.DirectorySeparatorChar, '\\');

    private static string FindRepositoryRoot()
    {
        var directory = AppContext.BaseDirectory;
        while (directory is not null)
        {
            if (System.IO.File.Exists(Path.Combine(directory, _solutionFile)))
                return directory;
            directory = Path.GetDirectoryName(directory);
        }

        throw new DirectoryNotFoundException($"Could not find the repository root ({_solutionFile}) above the test assembly.");
    }
}
