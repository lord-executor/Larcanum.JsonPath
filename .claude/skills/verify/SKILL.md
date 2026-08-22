---
name: verify
description: Build, format-check, and test this .NET solution. Use before considering a code change done, since there is no CI configured yet to catch this automatically.
---

Run these in order against `src/Larcanum.JsonPath.slnx`, stopping at the first failure and reporting it clearly:

1. `dotnet build src/Larcanum.JsonPath.slnx`
2. `dotnet format src/Larcanum.JsonPath.slnx --verify-no-changes` — fails if code doesn't match `.editorconfig` style rules. If it fails, run `dotnet format src/Larcanum.JsonPath.slnx` (without `--verify-no-changes`) to auto-fix, then show the diff.
3. `dotnet test src/Larcanum.JsonPath.slnx`

Report a short summary: which steps passed/failed, and for failures, the relevant error output (not the full log).
