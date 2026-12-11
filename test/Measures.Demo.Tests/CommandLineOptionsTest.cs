/*
 * Copyright (c) 2025, Firely, NCQA and contributors
 * See the file CONTRIBUTORS for details.
 *
 * This file is licensed under the BSD 3-Clause license
 * available at https://raw.githubusercontent.com/FirelyTeam/firely-cql-sdk/main/LICENSE
 */

using System.Text.Json;
using CLI.Helpers;
using CoreTests;

namespace Measures.Demo.Tests
{
    /// <summary>
    /// How the CLI resolves the input paths its launch profiles pass.
    /// </summary>
    [TestClass]
    public class CommandLineOptionsTest
    {
        private static string RepositoryRoot => LibrarySetsDirs.Demo.ResourcesDir.Parent!.Parent!.Parent!.FullName;

        [TestMethod]
        public void A_repository_relative_folder_resolves_from_the_repository_root()
        {
            var relative = Path.Combine("LibrarySets", "Demo", "Resources");
            Assert.IsFalse(Directory.Exists(relative), "The test needs a working directory outside the repository root.");

            var resolved = CommandLineOptions.ResolveInputPath(relative);

            Assert.AreEqual(LibrarySetsDirs.Demo.ResourcesDir.FullName, resolved);
        }

        [TestMethod]
        public void A_repository_relative_file_resolves_from_the_repository_root()
        {
            var relative = Path.Combine("LibrarySets", "Demo", "Resources", "Library-AdultOutpatientEncountersFHIR4-2.2.000.json");
            Assert.IsFalse(File.Exists(relative), "The test needs a working directory outside the repository root.");

            var resolved = CommandLineOptions.ResolveInputPath(relative);

            Assert.AreEqual(Path.Combine(RepositoryRoot, relative), resolved);
        }

        [TestMethod]
        public void A_path_that_exists_from_the_working_directory_is_kept()
        {
            // The same relative path exists under the repository root, so only the working directory check keeps it.
            var relative = Path.Combine("LibrarySets", "Demo", "Resources");
            Assert.IsFalse(Directory.Exists("LibrarySets"), "The test creates and deletes LibrarySets, so it needs a working directory without one.");
            Directory.CreateDirectory(relative);
            try
            {
                Assert.AreEqual(relative, CommandLineOptions.ResolveInputPath(relative));
            }
            finally
            {
                Directory.Delete(Path.Combine(Directory.GetCurrentDirectory(), "LibrarySets"), recursive: true);
            }
        }

        [TestMethod]
        public void An_absolute_path_is_kept()
        {
            var absolute = Path.Combine(Path.GetTempPath(), "no-such-folder-" + Guid.NewGuid());

            Assert.AreEqual(absolute, CommandLineOptions.ResolveInputPath(absolute));
        }

        [TestMethod]
        public void A_path_found_nowhere_is_kept()
        {
            var missing = Path.Combine("no", "such", "folder");

            Assert.AreEqual(missing, CommandLineOptions.ResolveInputPath(missing));
        }

        [TestMethod]
        [DataRow("Measures.Demo")]
        [DataRow("Measures.Authoring")]
        public void The_runner_launch_profiles_name_libraries_with_test_data(string project)
        {
            var projectDir = Path.Combine(RepositoryRoot, "src", project);
            using var json = JsonDocument.Parse(File.ReadAllText(Path.Combine(projectDir, "Properties", "launchSettings.json")));

            foreach (var profile in json.RootElement.GetProperty("profiles").EnumerateObject())
            {
                var args = profile.Value.GetProperty("commandLineArgs").GetString()!;
                var tokens = args.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                var library = tokens[Array.IndexOf(tokens, "--l") + 1];
                var libraryName = library[..library.LastIndexOf('-')];

                // The runners read test data from input/tests/<library name>.
                Assert.IsTrue(
                    Directory.Exists(Path.Combine(projectDir, "input", "tests", libraryName)),
                    $"Profile {profile.Name} of {project}: no test data for '{library}'.");
            }
        }

        [TestMethod]
        public void The_launch_profiles_use_repository_relative_paths()
        {
            var launchSettings = Path.Combine(RepositoryRoot, "src", "CLI", "Properties", "launchSettings.json");
            using var json = JsonDocument.Parse(File.ReadAllText(launchSettings));

            foreach (var profile in json.RootElement.GetProperty("profiles").EnumerateObject())
            {
                var args = profile.Value.GetProperty("commandLineArgs").GetString()!;
                Assert.IsFalse(args.Contains("$("), $"Profile {profile.Name} uses an MSBuild macro: {args}");

                var tokens = args.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                for (var i = 0; i + 1 < tokens.Length; i++)
                {
                    // The assembly (--a) exists only after a Debug build of Measures.Demo, so only the folders are checked.
                    if (tokens[i] is not ("--d" or "--v" or "--r"))
                        continue;

                    var resolved = CommandLineOptions.ResolveInputPath(tokens[i + 1]);
                    Assert.IsTrue(Directory.Exists(resolved), $"Profile {profile.Name}: {tokens[i]} {tokens[i + 1]} does not resolve.");
                }
            }
        }
    }
}
