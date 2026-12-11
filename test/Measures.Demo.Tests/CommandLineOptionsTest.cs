/*
 * Copyright (c) 2025, Firely, NCQA and contributors
 * See the file CONTRIBUTORS for details.
 *
 * This file is licensed under the BSD 3-Clause license
 * available at https://raw.githubusercontent.com/FirelyTeam/firely-cql-sdk/main/LICENSE
 */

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
        [TestMethod]
        public void A_repository_relative_path_resolves_from_the_repository_root()
        {
            var relative = Path.Combine("LibrarySets", "Demo", "Resources");
            Assert.IsFalse(Directory.Exists(relative), "The test needs a working directory outside the repository root.");

            var resolved = CommandLineOptions.ResolveInputPath(relative);

            Assert.AreEqual(LibrarySetsDirs.Demo.ResourcesDir.FullName, resolved);
        }

        [TestMethod]
        public void A_path_that_exists_from_the_working_directory_is_kept()
        {
            Assert.AreEqual(".", CommandLineOptions.ResolveInputPath("."));
        }

        [TestMethod]
        public void A_path_found_nowhere_is_kept()
        {
            var missing = Path.Combine("no", "such", "folder");

            Assert.AreEqual(missing, CommandLineOptions.ResolveInputPath(missing));
        }
    }
}
