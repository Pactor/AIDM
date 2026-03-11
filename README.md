# AI DM Web Template - LLamaSharp

This template uses ASP.NET Core + C# + LLamaSharp to load a local GGUF model directly.

## NuGet packages

Install these:

```bash
dotnet add package LLamaSharp --version 0.26.0
dotnet add package LLamaSharp.Backend.Cpu --version 0.26.0
```

Optional GPU backends instead of CPU:

- `LLamaSharp.Backend.Cuda11`
- `LLamaSharp.Backend.Cuda12`
- `LLamaSharp.Backend.Vulkan`

Install only one backend that matches your machine.

## Configure

Edit `appsettings.json`:

- `ModelPath` = full path to your `.gguf`
- `ContextSize` = 4096 to start
- `GpuLayerCount` = 0 for CPU, or a higher number if using a GPU backend
- `MaxTokens` = max response length
- `Temperature` = creativity level

## Run

```bash
dotnet restore
dotnet run
```

Open:

```text
http://localhost:5000
```

## Notes

- The model loads once when the app starts.
- Each browser session gets its own chat history.
- This is a starter template. Later you can add dice, inventory, combat, saving, and character sheets.
