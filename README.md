# Firely CQL SDK demos

Demo projects for the [Firely CQL SDK](https://github.com/FirelyTeam/firely-cql-sdk). They run CQL measures through the SDK the way a consumer does: every SDK assembly comes from its NuGet package, never from the SDK's source.

## 1. What is here

| Folder | What it is |
|---|---|
| `src/CLI` | A command-line runner: loads a measure's generated assembly, reads test patients and value sets, and prints or writes each definition's result. |
| `src/Measures.Demo` | The demo measures (HEDIS and CMS samples), as checked-in generated C#. |
| `src/Measures.Authoring` | A small set of example libraries for trying out CQL authoring. |
| `src/Measures.dqm-content-qicore-2025` | The CMS dQM QI-Core 2025 measures, as checked-in generated C#. |
| `src/Test.Measures.Demo` | MSTest tests that evaluate a demo measure from its assembly and from its ELM. |
| `src/Shared` | Small helpers the projects share. |
| `LibrarySets/Demo`, `LibrarySets/dqm-content-qicore-2025` | The CQL and ELM the measure projects were generated from. |

## 2. Build and test

You need the .NET 10 SDK.

```sh
dotnet build firely-cql-sdk-demos.slnx
dotnet test firely-cql-sdk-demos.slnx
```

The SDK version is `CqlSdkVersion` in [Directory.Packages.props](Directory.Packages.props). To try another release, change it there, or pass it on the command line:

```sh
dotnet build firely-cql-sdk-demos.slnx -p:CqlSdkVersion=2.19.0
```

## 3. Run a measure

The runners find their input relative to their own project folder, so start them from their output folder:

```sh
dotnet build src/Measures.Demo
cd src/Measures.Demo/bin/Debug/net10.0
dotnet Measures.Demo.dll --l BCSEHEDISMY2022-1.0.0
```

`Properties/launchSettings.json` in each runner project lists the measures it is set up for; in Visual Studio or Rider, pick one as the launch profile.

## 4. Regenerate ELM, C# and FHIR resources

The generated files are checked in, so a normal build needs no tooling. Two MSBuild switches regenerate them, in [tools/CqlTooling](tools/CqlTooling/):

| Switch | What it does | Needs |
|---|---|---|
| `-p:CqlToolingEnabled=true` | Translates the CQL to ELM with the reference (Java) CQL-to-ELM translator. | Java and Maven; the translator's jars are downloaded into `tools/CqlTooling/target/` on first use. |
| `-p:ElmToolingEnabled=true` | Generates C# and FHIR Library resources from the ELM with `Hl7.Cql.Packager`. | Nothing: the packager is installed from NuGet into `.tools/`, at the SDK version in `Directory.Packages.props`. |

For example, to regenerate everything for the demo measures:

```sh
dotnet build src/Measures.Demo -p:CqlToolingEnabled=true -p:ElmToolingEnabled=true
```

Each regenerated `.g.cs` file carries the generator's version in its `GeneratedCode` attribute. When that line is the only change in a file, leave the file out of your commit.

| Project | CQL | ELM | FHIR resources |
|---|---|---|---|
| `Measures.Demo` | `LibrarySets/Demo/Cql` | `LibrarySets/Demo/Elm` | `LibrarySets/Demo/Resources` |
| `Measures.Authoring` | `src/Measures.Authoring/Input/cql` | `src/Measures.Authoring/Elm` | `src/Measures.Authoring/Resources` |
| `Measures.dqm-content-qicore-2025` | `LibrarySets/dqm-content-qicore-2025/Cql` | `LibrarySets/dqm-content-qicore-2025/Elm` | not generated |

The FHIR resources are not checked in.

## 5. Add a measure

1. Put the measure's CQL, and the CQL of any library it includes that is not there yet, in the project's CQL folder (table above). `Measures.Authoring` is the place to try out new CQL.
2. Build the project with both switches, as in section 4. The ELM, the C# and the FHIR resources appear in the project's folders.
3. Add test data under the project's `input/tests` folder (`Input/tests` in `Measures.Authoring`), and value sets under `input/vocabulary/ValueSet`.
4. Add a launch profile with `--l <library>-<version>` to the project's `Properties/launchSettings.json`, and run it as in section 3.

## 6. Continuous integration

[The CI workflow](.github/workflows/ci.yml) builds and tests every pull request and every push to `main` against the SDK version in `Directory.Packages.props`. It first generates the demo's FHIR resources, which `Test.Measures.Demo` reads. Every Monday, it builds and tests against the latest SDK release on nuget.org, so a release that breaks the demos shows up. A failed run on `main` or on the schedule posts to Slack when the repository secret `SLACK_WEBHOOK_URL` is set.

## 7. Known limitations

- **Partial value set expansions.** The SDK refuses value sets whose expansion is incomplete, and one of the `Measures.Demo` input value sets is partial, so `Measures.Demo` stops while loading value sets.
- **Two `Measures.Authoring` libraries do not regenerate.** With SDK 2.19.0, `QICoreCommon` (and `DocumentationofCurrentMedicationsFHIR`, which includes it) fail to compile, because two of its `isCommunity` overloads differ only by QI-Core profile ([firely-cql-sdk#1889](https://github.com/FirelyTeam/firely-cql-sdk/issues/1889)). Their checked-in C# comes from an earlier SDK; restore it after regenerating.

## 8. License

BSD 3-Clause, the same as the SDK. See [LICENSE](LICENSE).
