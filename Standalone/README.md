# PitWall Radar

[Windows x64 builds](https://github.com/IPS98/PitWall/actions/workflows/radar.yml) · [Українська інструкція](../docs/uk.md)

Download the PitWallRadar-win-x64 artifact from a successful run and extract PitWallRadar.exe. No installation of the main app, model downloads or microphone permissions are required.

1. Try the overtaking demo. Each start begins with a pass on the right. The bars keep moving in edit mode. Turn it off for real telemetry.
2. Use Move radar or F12, drag the overlay and double-click to lock. Turn off the F12 option if it conflicts with a game control.
3. Use a borderless window. Solid bars show estimated longitudinal offsets. Dashes show side only. The spotter determines whether cars are alongside. Check mirrors before moving across.

This is an independent project, without iRacing or anti-cheat certification. The only simulator input is the read-only SDK mapping. No pit requests are sent. Files are shared with the main project for rendering and relative position calculations. Build from the repository root with `dotnet publish Standalone/PitWallRadar.csproj -c Release`. Run the published executable with `--check` to test window placement, pixel geometry and animated movement through edit and lock.

In 1.2 the standalone display retains the static drawing and moves the side bars once per WPF frame. In live mode a short exponential filter (22 ms time constant) softens small position steps. A clear, lost estimate, changed side or jump above 0.75 m bypasses smoothing immediately. Demo motion follows the original time-based pass directly. The self-check exercises synthetic 20 Hz input at 60, 120, 144, 165 and 240 Hz and checks pixel positions on one retained drawing.
