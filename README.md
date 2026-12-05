# ZHS Singularity

A Windows OpenGL screensaver featuring a **real, hovering, rotating 3D obelisk**, folded ZHS lettering, physically inspired black-hole lensing and an accretion disk, animated plasma, stars, and floor reflections.

## Download and run

1. Open [Actions](https://github.com/EventHorizonStudio2027/ZHS-Singularity/actions), select the latest successful **Build Windows screensaver** run.
2. Download the `ZHS-Singularity-Windows` artifact and extract the ZIP.
3. Right-click `ZHS-Singularity.scr` and select **Test** (or run it directly).
4. To install, copy the `.scr` file to `C:\Windows\System32` (requires administrator permission), then open Windows **Change screen saver** settings and select **ZHS-Singularity**. You can also right-click the file and choose **Install**, where Windows supports that option.

## Controls

Any key, mouse click, or mouse motion after a short grace period exits. **Esc** exits immediately. Double-click the executable for a fullscreen preview. `/s` launches the screensaver; `/c` shows the configuration information; `/p` quietly exits (thumbnail preview is not implemented). `--windowed` opens an adjustable window for debugging.

## Build locally

Requires .NET 8 SDK with NuGet access and Windows with an OpenGL 3.3-capable GPU.

```powershell
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:PublishTrimmed=false
```

Rename the published `ZHS-Singularity.exe` to `ZHS-Singularity.scr`.

## Rendering

OpenTK/OpenGL 3.3, fullscreen ray-marched 3D SDF obelisk and antialiased ZHS strokes on a ridge, GPU procedural rotating disk, compact-lensing approximation, simulated Doppler brightening, horizon and photon-ring silhouette. This is **an artistic real-time approximation of astrophysical effects**, not a scientifically accurate general-relativistic ray tracer. Graphics and performance must be verified on a physical Windows PC.

## Security and licensing

Source is published for inspection. No network requests or data collection in the screensaver. Third-party dependency: OpenTK (MIT). Copyright © Zero Horizon Studios.
