# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project

`Larcanum.JsonPath` is a lightweight, zero-dependency (beyond `System.Text.Json`) JSONPath implementation of [RFC 9535](https://datatracker.ietf.org/doc/html/rfc9535) for modern .NET.

## Structure

- `src/Larcanum.JsonPath.slnx` — solution (new `.slnx` format, not `.sln`)
- `src/JsonPath/` — the library (`Larcanum.JsonPath` root namespace)
- `src/JsonPath.UnitTests/` — tests (`Larcanum.JsonPath.UnitTests` root namespace)
- `src/Directory.Build.props` — shared MSBuild props for both projects
- `global.json` — pins SDK to `10.0.303`, `rollForward: latestFeature`; sets the test runner to `Microsoft.Testing.Platform`
- `docs/README.md` — explains the structure of the documentation directory in more detail
- `docs/styleguide/` — full style rules (`general.md`, `unit-tests.md`); this file summarizes the parts most likely to trip up generated code

## Build & Test

- `dotnet build src/Larcanum.JsonPath.slnx`
- `dotnet test src/Larcanum.JsonPath.slnx` — tests run via Microsoft.Testing.Platform (configured in `global.json`), not legacy VSTest
- `dotnet format src/Larcanum.JsonPath.slnx` — the designated tool for checking/fixing style violations against `.editorconfig`; `dotnet format ... --verify-no-changes` checks without modifying
- No CI is configured yet.

## Code Style

Most rules live in `.editorconfig` and are enforced via `dotnet format`. Rules that aren't or need extra explanation are documented in [docs/styleguide/general.md](docs/styleguide/general.md).

## Testing

See [docs/styleguide/unit-tests.md](docs/styleguide/unit-tests.md)

## Docs

`docs/` holds conceptual documentation (`styleguide/`, and eventually `concepts/`, `cookbook/`, `adr/` per `docs/README.md`). Code comments are for *why*; broader design belongs in `docs/`.
