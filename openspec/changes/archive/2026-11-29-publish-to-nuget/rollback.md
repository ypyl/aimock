# Rollback

## The command

```
dotnet nuget delete Aimock <version> --api-key <nuget-key> --source https://api.nuget.org/v3/index.json --non-interactive
```

Or, without a key: nuget.org → your packages → `Aimock` → the version →
**Unlist**. Both do the same thing.

## What it actually does

**Unlists.** nuget.org does not delete packages. The version leaves search
and the package page, existing consumers keep restoring it, and anyone who
pins the exact version still gets it. Unlisting is reversible: **Relist**
puts it back.

## Who runs it

The human, who owns the nuget.org account. The account is the only holder
of the key; the CI job's key lives one hour and never leaves the runner.

## Window

- **Unlisting:** any time, immediately, with no deadline. Reversible.
- **Deleting:** never, for a package owner. NuGet's team deletes only for
  abuse or infringement.

## The point of no return

The moment `dotnet nuget push` prints `Pushed`. From then on:

- the version number can never carry different content, so a bad package
  is fixed by publishing the next patch version, never by repairing this
  one;
- the package can be unlisted but not removed, so anyone who pinned it
  keeps the bytes.

That is the reason the tag is cut only from a green trunk tip, and the
reason this change gates the rehearsal before the first push.

## Executed during the rehearsal

The command was run against the local folder feed (see `rehearsal.md`,
step 6) and printed `Aimock 0.1.0 was deleted successfully.` A folder feed
deletes the file; nuget.org unlists. It has **not** been run against
nuget.org, because nothing is published yet and a first publish cannot be
rehearsed. The first time it runs for real will be after a bad release,
and the run is recorded in that incident's change.

## If publishing itself breaks

Publishing failing is not an incident, because nothing is published:

| Symptom | Cause | Fix |
|---|---|---|
| 401 from the token endpoint | Policy fields do not match, or the workflow file was renamed | Update the trusted-publishing policy to the current file or environment name |
| 409 `version already exists` | The version is spent | Cut the next patch version; `--skip-duplicate` makes a re-run a no-op |
| Package pushed, smoke red | The package is wrong | Unlist, fix, publish the next patch version |
