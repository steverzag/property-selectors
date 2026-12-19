# Releasing Steverzag.PropertySelectors

How a change reaches nuget.org: what CI checks on every pull request, and the steps of a release. Versions follow
SemVer as decision 032 sets out (see the top of the [changelog](../src/Steverzag.PropertySelectors/CHANGELOG.md)).

## What CI checks

`.github/workflows/ci.yml` runs on every pull request and every push to `main`: restore, build, test, then **pack**.

Pack is the step that matters for the API. `src/Directory.Build.props` sets `EnablePackageValidation` with
`PackageValidationBaselineVersion` at the last published version, and validation runs only during pack. A change
that removes or changes public API compared with that version fails the build with a `CP…` error, for example:

```
error CP0002: Member 'string Steverzag.PropertySelectors.SelectorDefaults.CountDistinctAggregateFunction'
exists on [Baseline] lib/net10.0/Steverzag.PropertySelectors.dll but not on lib/net10.0/Steverzag.PropertySelectors.dll
```

The packed `.nupkg` and `.snupkg` are uploaded as the run's `packages` artifact, so a pull request's package can be
inspected before it ships.

### When the break is intended

A break is allowed only in a major release (032), and it goes under **Breaking** in the changelog. To accept it:

1. Generate the suppression file:
   `dotnet pack src/Steverzag.PropertySelectors -c Release -p:GenerateCompatibilitySuppressionFile=true`
2. Review the new `src/Steverzag.PropertySelectors/CompatibilitySuppressions.xml`: every entry should be a break the
   changelog lists.
3. Commit it with the change. CI passes again.

The file is dropped when the baseline is raised past the break (step 7 below).

## Releasing a version

1. **Set the version** in `src/Directory.Build.props`: `VersionPrefix` (`1.1.0`), plus `VersionSuffix` for a
   pre-release (`preview` gives `1.1.0-preview`).
2. **Date the changelog**: rename `## [Unreleased]` to `## [1.1.0] - YYYY-MM-DD` and open a new empty
   `## [Unreleased]` above it. The release notes are taken from this entry.
3. **Merge to `main`** through a pull request, so CI has packed and validated it.
4. **Tag the merged commit on `main` and push the tag**:
   `git tag propertyselectors-v1.1.0 && git push origin propertyselectors-v1.1.0`
5. **The release workflow** (`.github/workflows/release.yml`) then runs. Its build job fails, and nothing is
   published, unless:
   - the tagged commit is on `main`;
   - the tag's version equals the version the project packs as;
   - the changelog has a dated `## [<version>] - YYYY-MM-DD` entry;
   - build, tests and pack (with package validation) pass on the tagged commit.
6. **Approve the publish job** in the Actions run (the `nuget` environment requires it). It pushes the packages to
   nuget.org through Trusted Publishing and creates the GitHub Release with the changelog entry and both packages
   attached; a version with a suffix is marked as a pre-release. Reject it instead to stop the release.
7. **Raise the baseline** once nuget.org serves the new version (restore downloads the baseline from nuget.org, so
   not before): set `PackageValidationBaselineVersion` to it and delete `CompatibilitySuppressions.xml` if there is
   one, in a pull request.

### If the publish job fails

The push has no `--skip-duplicate`, so nuget.org never quietly keeps an older package under a version the workflow
believes it published. Re-running the job after a successful push therefore fails at the push step. If only the
GitHub Release is missing, create it by hand from the tag with the changelog entry. A version that reached nuget.org
can't be replaced: fix forward with a new patch version.

## One-time setup (done 2026-12-19)

- **nuget.org:** a Trusted Publishing policy for repository `steverzag/property-selectors`, workflow `release.yml`,
  environment `nuget`. No API key is stored in the repository.
- **GitHub environment `nuget`**, with the owner as required reviewer.
- **Repository secret `NUGET_USER`**: the nuget.org profile name that `NuGet/login` signs in as.
