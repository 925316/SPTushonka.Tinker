# Build

Requires only the .NET 10 SDK. The game assemblies are stubbed under `stub\`, so no game
install is needed to compile.

1. Run `build.bat`, or:
   ```
   dotnet build SPTushonka.Tinker.sln -c Release
   ```
2. Output is in `Build\Release`, laid out like the game root.
3. Copy the contents of `Build\Release` over the game root.

## License

AGPL-3.0, see `LICENSE`.
