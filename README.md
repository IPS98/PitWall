# PitWall • Race Engineer

**0.5 preview · Windows x64 · C# / WPF · .NET 10**

[![Windows build](https://github.com/IPS98/PitWall/actions/workflows/windows.yml/badge.svg)](https://github.com/IPS98/PitWall/actions/workflows/windows.yml)

A local voice engineer for iRacing. Try the simulated race in Demo, ask about your fuel and class position, then connect to Test Drive. English interface with Ukrainian, English and Russian commands and replies.

[Українська інструкція](docs/uk.md) · [Windows builds](https://github.com/IPS98/PitWall/actions/workflows/windows.yml) · [Report an issue](https://github.com/IPS98/PitWall/issues/new)

## First run

1. Download the PitWall-win-x64 artifact from a successful Windows workflow run and unzip it. Launch PitWall.exe normally. This unsigned preview bundles the .NET runtime and extracts dependencies under the Windows temp directory.
2. Stay in **Demo**. Type a driver name, choose microphone and reply languages, and select **Save profile**. The last saved profile is restored. Choose a separate display name for each driver. Options such as the microphone and team are shared on this PC.
3. Press **Position** or type **Fuel**. Demo starts at P7 overall, P4 in class, with 18.5 L. Strategy should suggest 14 L for 12 laps plus a spare lap.
4. Click **Get Whisper** once to download the multilingual base model (~148 MB). Hold **F8** for a short command and release it. Check the recognized phrase. Use an explicit language for short phrases.
5. Try **No tires**, then **F10** to cancel. Repeat and press **F9** within 12 seconds. Tires should show 0 of 4. Try **Add 20 liters** and confirm. The amount is fuel to add, not a target tank level.
6. Start a Test Drive in a fuel-powered car. Click **Connect to iRacing**. Verify position, temperatures and fuel. Confirm a single request while driving outside pit road. Check the service settings in the simulator before relying on the result.

**Controls are global.** Check key conflicts first. Confirmation is physical or on-screen. F10 cancels a pending request only. A missing acknowledgment after three seconds does not prove failure. Other tools and auto fuel may overwrite settings. No commands in replay or while already on pit road. Never rely on this preview as your only pit display.

## Radio

| English | Українська | Русский |
| --- | --- | --- |
| Who am I | Як мене звати | Как меня зовут |
| Position | Яка позиція | Какая позиция |
| Weather | Яка погода | Какая погода |
| Fuel | Скільки пального | Сколько топлива |
| Strategy | Стратегія | Стратегия |
| Best lap | Найкраще коло | Лучший круг |
| Ahead / Behind | Хто попереду / позаду | Кто впереди / сзади |
| Sectors | Сектори | Секторы |
| Next driver | Наступний пілот | Следующий пилот |
| No tires | Не міняй гуму | Не меняй резину |
| Add 20 liters | Дозаправка 20 літрів | Заправь 20 литров |
| No fuel | Без дозаправки | Без дозаправки |
| Clear all | Скасуй усе | Отмени всё |

Use one command per utterance. The pit grammar accepts digits 1–150 and selected number words. Speech recognition can mishear numbers or negations. Read back the requested action before confirming.

- **Voice & AI** lets you bind a legacy Windows joystick button (WinMM, first 32 buttons) and choose a microphone. F8 remains available. Recording is limited to nine seconds.
- Continuous listening and the “PitWall” wake phrase are experimental, local and query-only. Say the wake phrase and query together. Use headphones. Select push-to-talk for pit changes. Recording always defaults to push-to-talk after restart.
- Windows SAPI voices require matching uk-UA, en-US or ru-RU voices. For Ukrainian use **Get Ukrainian voice** to download the [Piper Windows engine](https://github.com/rhasspy/piper/releases/tag/2023.11.14-2) and [Lada voice](https://huggingface.co/rhasspy/piper-voices/tree/main/uk/uk_UA/lada/medium) locally. The app verifies SHA-256 before installation. Audio uses the default playback device.
- Optional advice requires [Ollama](https://ollama.com/) and a downloaded local model. Run **ollama pull qwen3:4b**, enable local AI and prefix a question with **AI**, **ШІ** or **ИИ**. The local endpoint at 127.0.0.1:11434 receives text and telemetry. The last three exchanges form short-term context. Advice can be wrong and cannot trigger service commands.

## Race and endurance

Fuel burn uses up to 3, 5 and 10 recent clean lap samples. Cross the line twice without pitting. Strategy uses the last five samples and a one-lap reserve. Blank laps-to-go uses the simulator counter or a timed estimate. Edit it to override. This estimate ignores tank capacity, traffic and weather changes.

Class gaps are approximate distance differences multiplied by average lap time. Catch predictions assume unchanged average pace over up to five laps. The three timing intervals divide track distance into equal thirds, independent of official sector boundaries. Weather reports air and track temperature only.

Enter a team, a unique event label, a stint length and a comma-separated rotation starting with the current driver. Save to preview the next 12 stints. Select **Hand over** when changing drivers. The planner assumes the first stint starts now. Pin the same team and event on every PC. Refresh the comparison to read available lap files. Demo laps are never logged.

## Privacy and limitations

Settings, AI preferences, driver names, local lap logs and models live under %LOCALAPPDATA%/PitWall. The microphone buffer stays in memory. Piper creates temporary WAV files during playback. Choosing a sync folder writes future lap records there, including driver, team, event, lap, time and UTC timestamp. Use an existing shared folder with your own sync provider. There is no hosted team service. Use Local only to stop sharing new records. Existing records stay in the selected folder.

The Windows workflow runs deterministic checks and opens the published window. Microphone quality, live SDK integration, timing, hardware compatibility and FPS need testing on a simulator PC. Report build, car, session type, expected result, actual result and a redacted radio log. Keep credentials and private team logs out of issues.

## Development

Install the .NET 10 SDK. Open PitWall.csproj or run the commands below.

~~~sh
dotnet run --project Tests -c Release
dotnet publish PitWall.csproj -c Release -o dist
~~~

Core.cs contains the strict command parser. Sim.cs reads the simulator memory map and sends pit requests. Race.cs handles pace, scheduling and history. Voice.cs and Lada.cs handle local audio. Engineer.cs provides a read-only AI client and joystick access. The WPF window and Features.cs coordinate these services.

Keep changes to pit actions covered by positive, negative and readback tests. Run Demo and a Test Drive before racing. Do not commit binaries, models, profile data or logs. Third-party notices are in Notices. This independent project is not affiliated with iRacing.
