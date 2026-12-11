/*
 * Copyright (c) 2024, NCQA and contributors
 * See the file CONTRIBUTORS for details.
 *
 * This file is licensed under the BSD 3-Clause license
 * available at https://raw.githubusercontent.com/FirelyTeam/firely-cql-sdk/main/LICENSE
 */

using CommandLine;
using Hl7.Cql.Runtime;
using Hl7.Cql.Runtime.Parsing;

namespace CLI.Helpers
{
    internal class CommandLineOptions
    {
        [Option('l', "library", Required = true, HelpText = "The library's name and version, as <name>-<version>, e.g. BCSEHEDISMY2022-1.0.0.")]
        public string Library { get; set; } = "";

        public CqlVersionedLibraryIdentifier LibraryIdentifier => CqlVersionedLibraryIdentifier.Parse(Library);

        [Option('d', "data", HelpText = "The folder for test data.")]
        public string DataDirectory { get; set; } = "";

        [Option('v', "valuesets", HelpText = "The folder where valuesets are stored.")]
        public string ValueSetsDirectory { get; set; } = "";

        [Option('r', "resourcesDirectory", HelpText = "The directory where the library resources are stored.")]
        public string ResourcesDirectory { get; set; } = "";

        public string LibraryFile => Path.Combine(ResourcesDirectory, $"Library-{Library}.json");

        public AssemblySource AssemblySource { get; private set; } = AssemblySource.Unspecified;

        [Option('a', "assemblyPath", HelpText = "The path of the assembly.")]
        public string AssemblyPath { get; set; } = "";

        [Option('o', "outputPath", HelpText = "The directory path of the output results files.")]
        public string OutputDirectory { get; set; } = "";

        [Option('t', "outputType", HelpText = "The output type for results.")]
        public ResultsType ResultsType { get; set; } = ResultsType.Unspecified;

        public string OutputFile { get; private set; } = "";

        public static void EnsureValidOptions(CommandLineOptions options)
        {
            options.DataDirectory = ResolveInputPath(options.DataDirectory);
            options.ValueSetsDirectory = ResolveInputPath(options.ValueSetsDirectory);
            options.ResourcesDirectory = ResolveInputPath(options.ResourcesDirectory);
            options.AssemblyPath = ResolveInputPath(options.AssemblyPath);

            // Validate the library name format
            CqlParseError? cqlParseError = null;
            if (!CqlVersionedLibraryIdentifier.TryParse(options.Library, out _, err => cqlParseError = err))
            {
                throw new InvalidOperationException($"The library '{options.Library}' did not parse as <name>-<version> ({cqlParseError}).");
            }

            // Check if the data directory is set
            if (string.IsNullOrWhiteSpace(options.DataDirectory))
            {
                throw new InvalidOperationException($"The folder name of the test case '{options.DataDirectory}' cannot be empty.");
            }

            // Ensure either AssemblyPath or ResourcesDirectory is set, but not both
            if (string.IsNullOrEmpty(options.AssemblyPath) == string.IsNullOrEmpty(options.ResourcesDirectory))
            {
                throw new ArgumentException("Please choose one: either assemblyPath or resourcesDirectory.");
            }

            // Validate the assembly path or resources directory
            if (!string.IsNullOrEmpty(options.AssemblyPath))
            {
                if (!File.Exists(options.AssemblyPath))
                {
                    throw new InvalidOperationException($"File '{options.AssemblyPath}' must exist.");
                }

                options.AssemblySource = AssemblySource.Project;
            }
            else if (!string.IsNullOrEmpty(options.ResourcesDirectory))
            {
                if (!Directory.Exists(options.ResourcesDirectory))
                {
                    throw new InvalidOperationException($"The directory '{options.ResourcesDirectory}' must exist.");
                }

                ValidateLibraryFiles(options);

                options.AssemblySource = AssemblySource.Resource;
            }

            // Ensure the output directory exists
            CreateDirectoryIfNotExists(options.OutputDirectory);

            // Set the output file path based on results type
            SetOutputFilePath(options);

            // Validate additional directories
            ValidateAdditionalDirectories(options);

            if (!Enum.IsDefined(typeof(AssemblySource), options.AssemblySource))
            {
                throw new InvalidOperationException($"AssemblySource '{options.AssemblySource}' is not a valid value. Valid options are Resource or Project.");
            }
        }

        /// <summary>
        /// Resolves a relative input path that does not exist under the current directory against the
        /// repository root, so launch profiles work whatever working directory the debugger starts in.
        /// </summary>
        internal static string ResolveInputPath(string path)
        {
            if (string.IsNullOrEmpty(path) || Path.IsPathRooted(path) || File.Exists(path) || Directory.Exists(path))
                return path;

            for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
            {
                if (!dir.EnumerateFiles("*.slnx").Any())
                    continue;

                var fromRoot = Path.GetFullPath(path, dir.FullName);
                return File.Exists(fromRoot) || Directory.Exists(fromRoot) ? fromRoot : path;
            }

            return path;
        }

        private static void ValidateLibraryFiles(CommandLineOptions options)
        {
            foreach (var file in new[] { options.LibraryFile })
            {
                if (!File.Exists(file))
                {
                    throw new InvalidOperationException($"File '{file}' must exist.");
                }
            }
        }

        private static void CreateDirectoryIfNotExists(string? directoryPath)
        {
            if (!string.IsNullOrEmpty(directoryPath))
            {
                var directory = new DirectoryInfo(directoryPath);
                if (!directory.Exists)
                {
                    directory.Create();
                    directory.Refresh();
                }
            }
        }

        private static void SetOutputFilePath(CommandLineOptions options)
        {
            if (!string.IsNullOrEmpty(options.OutputDirectory) && options.ResultsType != ResultsType.Unspecified)
            {
                options.OutputFile = options.ResultsType switch
                {
                    ResultsType.Text => Path.Combine(options.OutputDirectory, $"{options.Library}.txt"),
                    ResultsType.Ndjson => Path.Combine(options.OutputDirectory, $"{options.Library}.json"),
                    _ => ""
                };

                if (File.Exists(options.OutputFile))
                {
                    File.Delete(options.OutputFile);
                }
            }
        }

        private static void ValidateAdditionalDirectories(CommandLineOptions options)
        {
            foreach (var directory in new[] { options.DataDirectory, options.ValueSetsDirectory })
            {
                if (!Directory.Exists(directory))
                {
                    throw new InvalidOperationException($"The directory '{directory}' must exist.");
                }
            }
        }

        public void WriteToConsole()
        {
            var options = new
            {
                Library,
                AssemblySource,
                DataDirectory,
                ResourcesDirectory,
                ValueSetsDirectory
            };
            Console.WriteLine($"Options: {CliJson.Serialize(options)}");
        }
    }

    internal enum AssemblySource
    {
        Unspecified = 0,
        Resource = 1,
        Project = 2,
    }

    internal enum ResultsType
    {
        Unspecified = 0,
        Ndjson = 1,
        Text = 2,
    }
}
