# SPTushonka.Tinker

Eight small mods for SPT built from one solution. The game and SPT assemblies are stubbed under
`stub\`, so the build needs no game install: each stub declares only the members the mods bind to.

## Build

Requires only the .NET 10 SDK.

```
dotnet build SPTushonka.Tinker.sln -c Release
```

`build.bat` runs the same command and pauses on failure. Output lands in `Build\Release`, laid out
like the game root, so deploying is a copy of `Build\Release` over the game folder:

- `Build\Release\BepInEx\plugins\<pack>\`
- `Build\Release\SPT_Runtime\user\mods\<pack>\`

## License

AGPL-3.0, see `LICENSE`.
