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

## 4. Continuous integration

[The CI workflow](.github/workflows/ci.yml) builds and tests every pull request and every push to `main` against the SDK version in `Directory.Packages.props`. Every Monday, it builds and tests against the latest SDK release on nuget.org, so a release that breaks the demos shows up. A failed run on `main` or on the schedule posts to Slack when the repository secret `SLACK_WEBHOOK_URL` is set.

## 5. Known limitations

- **No regeneration yet.** The C# is checked in; the repository does not yet carry the build tooling that regenerates ELM, C# and FHIR Library resources from the CQL. Until it does, adding a measure means generating its C# with the SDK, and the test that needs the generated FHIR resources is skipped. Tracked in [firely-cql-sdk#2055](https://github.com/FirelyTeam/firely-cql-sdk/issues/2055).
- **Partial value set expansions.** The SDK refuses value sets whose expansion is incomplete, and one of the `Measures.Demo` input value sets is partial, so `Measures.Demo` stops while loading value sets.

## 6. License

BSD 3-Clause, the same as the SDK. See [LICENSE](LICENSE).
