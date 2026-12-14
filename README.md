# Firely CQL SDK demos

Demo projects for the [Firely CQL SDK](https://github.com/FirelyTeam/firely-cql-sdk). They run CQL measures through the SDK the way a consumer does: every SDK assembly comes from its NuGet package, never from the SDK's source.

## 1. What is here

| Folder | What it is |
|---|---|
| `src/CLI` | A command-line runner: loads a measure's generated assembly, reads test patients and value sets, and prints or writes each definition's result. |
| `src/Measures.Demo` | The demo measures (HEDIS and CMS samples): their CQL, the ELM and C# generated from it, and their test data and value sets. |
| `src/Measures.Authoring` | A small set of example libraries for trying out CQL authoring. |
| `src/Shared` | Small helpers the projects share. |
| `test/Measures.Demo.Tests` | MSTest tests that evaluate a demo measure from its assembly and from its ELM, and check the CLI's JSON output. |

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

The runners find their input relative to their own project folder, which they locate from their executable, so they run from any working directory, for example the repository root:

```sh
dotnet build src/Measures.Demo
dotnet src/Measures.Demo/bin/Debug/net10.0/Measures.Demo.dll --l AdultOutpatientEncountersFHIR4-2.2.000
```

`Properties/launchSettings.json` in each runner project lists the measures it is set up for; in Visual Studio or Rider, pick one as the launch profile.

The CLI's launch profiles give their paths relative to the repository root: the CLI resolves a relative path that does not exist from the current directory against the folder holding `firely-cql-sdk-demos.slnx`, so the profiles work whichever folder the debugger starts in. The `AdultOE_FromProject` profile loads `src/Measures.Demo/bin/Debug/net10.0/Measures.Demo.dll`, so it needs a Debug build of `Measures.Demo`.

## 4. Regenerate ELM, C# and FHIR resources

The generated ELM and C# are checked in, so a normal build needs no tooling; the FHIR resources are not (table below). Two MSBuild switches regenerate them, in [tools/CqlTooling](tools/CqlTooling/):

| Switch | What it does | Needs |
|---|---|---|
| `-p:CqlToolingEnabled=true` | Translates the CQL to ELM with the reference (Java) CQL-to-ELM translator. | Java and Maven; the translator's jars are downloaded into `tools/CqlTooling/target/` on first use. |
| `-p:ElmToolingEnabled=true` | Generates C# and FHIR Library resources from the ELM with `Hl7.Cql.Packager`. | Nothing: the packager is installed from NuGet into `.tools/`, at the SDK version in `Directory.Packages.props`. |

For example, to regenerate everything for the demo measures:

```sh
dotnet build src/Measures.Demo -p:CqlToolingEnabled=true -p:ElmToolingEnabled=true
```

Each regenerated `.g.cs` file carries the generator's version in its `GeneratedCode` attribute. When that line is the only change in a file, leave the file out of your commit.

Both measure projects, `src/Measures.Demo` and `src/Measures.Authoring`, use the same lowercase folders:

| Folder | What it holds | Checked in |
|---|---|---|
| `input/cql` | The CQL. | Yes |
| `input/tests` | Test patients, one folder per library. | Yes |
| `input/vocabulary/valueset` | Value sets, one FHIR ValueSet resource per file. | Yes |
| `elm` | ELM, generated from the CQL. | Yes |
| `csharp` | C#, generated from the ELM. | Yes |
| `resources` | FHIR Library resources, generated from the ELM. | No: they embed the compiled C#, which is not deterministic. |

## 5. Add a measure

1. Put the measure's CQL, and the CQL of any library it includes that is not there yet, in the project's `input/cql` folder. `Measures.Authoring` is the place to try out new CQL.
2. Build the project with both switches, as in section 4. The ELM, the C# and the FHIR resources appear in the project's folders.
3. Add test data under the project's `input/tests` folder, and value sets under `input/vocabulary/valueset`.
4. Add a launch profile with `--l <library>-<version>` to the project's `Properties/launchSettings.json`, and run it as in section 3.

## 6. Update value sets from VSAC

Each measure project keeps its value sets in `input/vocabulary/valueset`, one FHIR ValueSet resource per file, expansion included. The SDK accepts only complete expansions. [tools/Vsac/vsac_expand.py](tools/Vsac/vsac_expand.py) refreshes a file's expansion from the [VSAC FHIR terminology service](https://www.nlm.nih.gov/vsac/support/usingvsac/vsacfhirapi.html).

1. **Get a UMLS API key.** Sign in at [uts.nlm.nih.gov](https://uts.nlm.nih.gov), which needs a UMLS license, and choose "Generate new API Key" under My Profile. The key is personal: keep it in the `UMLS_API_KEY` environment variable, never in a file in this repository.
2. **Run the script on the file, with a VSAC release:**

   ```sh
   python tools/Vsac/vsac_expand.py src/Measures.Demo/input/vocabulary/valueset/<oid>.json ecqm-update-2025-05-08
   ```

   The script keeps the file's `ValueSet.version`, so the definition stays the one the measures were written against. It fetches every page of the expansion and writes the file only if it got all the concepts. It records the release as a `manifest` parameter in `expansion.parameter`, so anyone can fetch the same expansion again.

   Leave the release out to expand against VSAC's latest code systems. That result changes with every VSAC update, so use a release unless you mean to move to the latest codes.
3. **Check the result.** Build and test as in section 2, and run the measures that use the value set as in section 3. A newer expansion adds and drops codes, so check whether the test patients' codes are still in it.
4. **Commit the file.** In the pull request, give the release and the number of concepts before and after.

A file without a `manifest` parameter was expanded before this script existed, and its release is unknown.

## 7. Continuous integration

[The CI workflow](.github/workflows/ci.yml) builds and tests every pull request and every push to `main` against the SDK version in `Directory.Packages.props`. It first generates the demo's FHIR resources, which `Measures.Demo.Tests` reads. Every Monday, it builds and tests against the latest SDK release on nuget.org, so a release that breaks the demos shows up. A failed run on `main` or on the schedule posts to Slack when the repository secret `SLACK_WEBHOOK_URL` is set.

## 8. Known limitations

- **`BCSEHEDISMY2022` has no NCQA value sets.** It and the NCQA libraries it includes refer to 35 value sets under `https://www.ncqa.org/fhir/valueset/`, which NCQA licenses and the inputs do not hold, so the measure stops at the first one it evaluates. The other demo measures run.
- **Two `Measures.Authoring` libraries do not regenerate.** Since SDK 2.19.0, `QICoreCommon` (and `DocumentationofCurrentMedicationsFHIR`, which includes it) fail to compile, because two of its `isCommunity` overloads differ only by QI-Core profile ([firely-cql-sdk#1889](https://github.com/FirelyTeam/firely-cql-sdk/issues/1889)). Their checked-in C# comes from an earlier SDK; restore it after regenerating.

## 9. License

BSD 3-Clause, the same as the SDK. See [LICENSE](LICENSE).
