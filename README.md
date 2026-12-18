# PitWall • Race Engineer

**0.25 RC2 · Windows x64 · C# / WPF · .NET 10**

[![Windows build](https://github.com/IPS98/PitWall/actions/workflows/windows.yml/badge.svg)](https://github.com/IPS98/PitWall/actions/workflows/windows.yml)

A local voice engineer for iRacing. Try the simulated race in Demo, ask about your fuel and class position, then connect to Test Drive. Choose the interface, input and response language independently. Ukrainian, English and Russian are available. The interface starts in Ukrainian. Use the selector at the bottom left for English.

[Українська інструкція](docs/uk.md) · [Windows builds](https://github.com/IPS98/PitWall/actions/workflows/windows.yml) · [Report an issue](https://github.com/IPS98/PitWall/issues/new)
## Race overlays · 0.25 RC1

Each launch starts with the HUD off. Open **Overlays → Enable** in Demo to preview. Choose **Edit layout**, drag each window by its body, then **Lock layout**. Edit uses sample data even when connected. Confirm that EDIT / DEMO badges have disappeared before driving. Use a borderless window and connect to iRacing. The separate Radar tab retains its own switch and controls.

* The Standings header shows PC and sim time, time remaining, estimated SoF and incident count. SoF uses positive ratings from the current roster, excluding spectators and pace cars. It can differ from official results. The header includes air and track temperature in °C. Select Widget language to override the UI language for all four widgets. Pace shows lap, last, best and remaining litres.
* Delta uses the valid SDK session-best reference. Choose Live (target ~60 Hz), 10, 2 or 1 Hz, or hold the last completed lap minus the current best until the next crossing. Missing values show a dash. Timing depends on Windows scheduling and the SDK.
* Relative sorts nearby cars by lap progress across the line. Positive means ahead. Gaps are estimates using class-normalized SDK times with a lap-pace fallback. During green-flag racing LIVE estimates overall and class positions from completed laps and current lap progress at the table cadence. Missing cars keep scoring slots. Practice, qualifying, caution and finish use SDK scoring. Penalties or delayed telemetry may cause differences from official results. Large fields retain the leader and a slice around the driver. Filter by class to see class position and class SoF. Toggle iR, SR, last and best columns. Car numbers and stripes follow class colours. Table rate is independent of the delta.
* Race, Practice and Stream store separate positions. Appearance and visibility are shared. Reset positions recovers windows after a monitor change. Colours accept #RRGGBB. Settings live in %LOCALAPPDATA%/PitWall/HUD.
* The same executable starts a separate WPF process only on request. It reads the public SDK mapping with read access and has no pit controls. It hides windows on disconnect or stale samples. Close PitWall or turn off the switch to stop it. Test in practice before racing. Live compatibility and frame times depend on the system.

## First run

1. Download the PitWall-win-x64 artifact from a successful Windows workflow run and unzip it. Launch PitWall.exe normally. This unsigned preview bundles the .NET runtime and extracts dependencies under the Windows temp directory.
2. Stay in **Demo**. Type a driver name, choose microphone and reply languages, and select **Save profile**. The last saved profile is restored. Choose a separate display name for each driver. Options such as the microphone and team are shared on this PC.
3. Press **Position** or type **Fuel**. Demo starts at P7 overall, P4 in class, with 18.5 L. Strategy should suggest 14 L for 12 laps plus a spare lap.
4. Enable Assistant for voice. Choose Base, Small Q5 or Large v3 Turbo Q5 under Voice. Return to Race radio and click **Get Whisper** once to download the multilingual model (Base ~148 MB, Small Q5 ~190 MB, Turbo Q5 ~574 MB). Hold **F8** for a short command and release it. Check the recognized phrase. Use an explicit language for short phrases.
5. Try **No tires** and **Add 20 liters**. Check 0 of 4 tires and 20 L requested. Speech speed defaults to 1.25× and can be adjusted in Voice.
6. Start a Test Drive in a fuel-powered car. Click **Connect to iRacing**. Verify position, temperatures and fuel. Try a single request while driving outside pit road. Check the service settings in the simulator before relying on the result.

**Controls are global.** Check key conflicts first. Direct mode applies voice, typed and shortcut requests immediately. Disable it to use F9 or the confirmation button within 12 seconds. F10 cancels a pending request only. A missing acknowledgment after three seconds does not prove failure. Other tools and auto fuel may overwrite settings. No commands in replay or while already on pit road. Never rely on this preview as your only pit display.

## Voice assistant first

**Assistant** stops microphone listening and spoken replies. Typed demo commands and telemetry remain available. **Controls** also provides independent switches for pit requests, recording laps, strategy details and quick actions.

Whisper transcribes microphone input. Keep the existing model under %LOCALAPPDATA%/PitWall across restarts and upgrades. Another Whisper model requires its own one-time download. Use **You said** and **Engineer** to compare a transcription with the resulting response. Try “How much fuel is left?” (18.5 liters), “Position” (P7 overall, P4 in class) or “Weather” (24 and 36 °C). The Hold to talk button works without a key binding.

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

Separate pit actions with commas or “and”. Include liters in refuel requests. The pit grammar accepts whole numbers 1–999 in digits or words. Speech recognition can mishear numbers or negations. Check the service screen after each change.

- **Controls** maps 21 functions to separate keyboard and DirectInput wheel slots (up to 128 buttons per supported device). Choose a slot, press the desired key or button within 12 seconds, or use Delete to unbind. Prior WinMM bindings require remapping. F8, F9 and F10 are defaults. Choose a microphone under **Voice**. Recording is limited to nine seconds.
- Wake phrase mode accepts pit requests after “PitWall”. Continuous listening requires separate permission for pit requests. Use headphones. Restart returns to push-to-talk.
- Windows SAPI voices require matching uk-UA, en-US or ru-RU voices. For English (Ryan, Lessac) or Russian (Ruslan, Irina, Dmitri, Denis) choose **Get voice** to download the selected [offline voice](https://github.com/k2-fsa/sherpa-onnx/releases/tag/tts-models) (compact ~21 MB, Russian FP32 ~67 MB, English High ~116 MB). For Ukrainian select **Get voices** to download one [Piper model with Lada, Mykyta and Tetiana](https://huggingface.co/rhasspy/piper-voices/tree/main/uk/uk_UA/ukrainian_tts/medium) (~77 MB). The app verifies SHA-256 and performs inference in process via ONNX Runtime. Select playback, voice and optional radio filter. Click **Test voice**. Use a Ukrainian spelling for spoken names. Old 0.5 external Piper installs are ignored.
- Calibrate in push-to-talk mode with usual background noise and three seconds of silence. The calibrated threshold controls speech detection in continuous modes. Click Save settings. The microphone is only active during push-to-talk, calibration or explicitly enabled listening.

## Race and endurance

Fuel burn uses up to 3, 5 and 10 recent clean lap samples. Cross the line twice without pitting. Strategy uses the last five samples and a one-lap reserve. Blank laps-to-go uses the simulator counter or a timed estimate. Edit it to override. The multi-stop estimate uses the SDK tank limit or your override. It budgets one lap of reserve per tank. Ask “fuel saving” for the theoretical per-lap saving to skip a stop. Traffic and weather are not simulated.

Class gaps are approximate distance differences multiplied by average lap time. Catch predictions assume unchanged average pace over up to five laps. The Sectors command uses interpolated crossings of the SDK sector boundaries if available and labels a distance-thirds fallback otherwise. Rain and temperature trends cover up to two recent minutes. They are observations, not forecasts. “Rejoin” estimates class position assuming other cars stay out, using your pit-loss input (default 35 seconds).

Enter a team, a unique event label, a stint length and a comma-separated rotation starting with the current driver. Save to preview the next 12 stints. Select **Hand over** when changing drivers. The rotation updates with completed driver laps and estimated fuel range. To follow simulator driver changes, opt in and match roster entries to iRacing UserName. Select a saved profile to override manually. Pin the same team and event on every PC. Refresh the comparison to read available lap files. Demo laps are never logged.

## Direct team link and race archive

Two PCs on a private LAN or VPN can exchange recent laps directly. Use the same team and event on both computers, enter each other’s private IPv4 address, and set the same unique passphrase of at least 16 characters on both. Click Connect peer. Allow PitWall inbound UDP 47851 on your trusted network if required. Never expose the port publicly. Sync clocks to within 30 seconds. A team packet is sent every two seconds with AES-GCM protection. No password is stored. Disconnect before switching events. No remote control of pit settings is possible. Apply a peer’s rotation explicitly. For larger teams or offline exchange use folder sync.

Race history groups recorded laps by session and driver. Export the selected history as CSV. The local advisor can use the last 30 matching driver, team and track laps for pace, braking and full-throttle statistics. These are sampled estimates. Incomplete laps, pit laps and missed telemetry can affect results. The archive has no final official race classification.

## Privacy and limitations

Settings, driver names, local lap logs and models live under %LOCALAPPDATA%/PitWall. The microphone buffer stays in memory. Playback creates temporary WAV files. Choosing a sync folder writes future lap records there, including driver, team, session ID, event, track, position, fuel, pedal summaries, sector splits and UTC timestamp. The direct link shares the same fields for up to ten recent laps plus current driver, roster, lap and fuel. Received laps are saved locally. Use an existing shared folder with your own sync provider. There is no hosted team service. Use Local only to stop sharing new records. Existing records stay in the selected folder.

The Windows workflow runs deterministic checks, opens the published window and exercises demo commands plus synthesized Ukrainian speech. The speech test downloads models and requires network access. Microphone quality, live SDK integration, timing, hardware compatibility and FPS need testing on a simulator PC. Report build, car, session type, expected result, actual result and a redacted radio log. Keep credentials and private team logs out of issues.

## Development

Install the .NET 10 SDK. Open PitWall.csproj or run the commands below.

~~~sh
dotnet run --project Tests -c Release
dotnet publish PitWall.csproj -c Release -o dist
~~~

Core.cs contains the strict command parser. Sim.cs reads the simulator memory map and sends pit requests. Race.cs handles pace, scheduling and history. Voice.cs and Lada.cs handle local audio. PhraseBook.cs handles conversational requests. The WPF window and Features.cs coordinate these services.

Keep changes to pit actions covered by positive, negative and readback tests. Run Demo and a Test Drive before racing. Do not commit binaries, models, profile data or logs. Third-party notices are in Notices. This independent project is not affiliated with iRacing.

### 0.10
Choose a Ukrainian High voice (Mykyta, Tetiana or Oleksa by Roman Stasyshyn). The initial download also installs the compact Ryan pack for shared eSpeak data. Voice synthesis runs locally.

Say **Undo last command** within 60 seconds to restore the last verified pit selection, or cancel a pending request. The assistant refuses to overwrite external changes or approximate fractional litres. Check the sim if acknowledgement times out, since restoring multiple services requires separate broadcasts. Windows tests exercise delayed telemetry, partial acknowledgement, rejected messages, disconnect and manual edits with an isolated simulator.

## 0.13 · Pit service and overlays

Try “Add 30 liters, change front tires and no fast repair”, “change rear left”, “clean windshield”, “pressure front left 175 kPa”, “fit wets” and “undo”. Wheel selections replace the previous selection. A pressure request selects that wheel. Wet or slick requests select all four and require an unambiguous compound mapping from the car. Unsupported or partial readback is not a confirmed change. Each operation is an independent simulator message. Check the black box before pit entry.

The radar starts off. Radar → Edit mode shows a draggable sample. Double-click to lock it. Position is saved automatically. Use borderless windowed mode.

## 0.14 · Pre-race check

Enable the assistant, install Whisper once and select Push to talk. Use Test microphone for a five-second capture. Try “Add 30 liters change front tires no fast repair”. Review the transcript, parsed action and decode time. This preview sends no pit requests. Use DEMO with push to talk to hear full replies. Save settings to retain a separate speaker for each language.

Superseded or late voice results are discarded. The optional radar polls independently at a target interval of 45 ms and hides on pit road and in replay. Side indicators represent spotter zones.

## 0.15 · Radar

The live overlay appears only for CarLeftRight codes 2–6. Mint is the player, orange shows side and count. The original bars were static. DEMO simulates traffic.

F12 toggles radar placement even when voice is off. Remap it under Controls → Radar edit mode, including a wheel button. Existing F12 assignments take priority. One orange bar represents each car alongside.
Use push to talk for “My name is Alex”. “Can you hear me?” works without telemetry. Microphone test previews the intent without saving a profile.

## Natural language

Service requests combine an action, wheel location and optional qualifiers in different orders. “Swap only the front tires” and “Front tires only please replace” share a target when the wording is unambiguous. Unknown service words, alternatives and questions cannot authorize a change. Supported race topics include consumption, tire wear, position, lap times and distance to finish.

## 0.17 · Local phrase matching

Commands and replies are determined by local rules. Free-form generative advice and prompt history have been removed. The microphone and speech output are off on first launch or upgrade. Enabling Assistant allows local Whisper transcription and the selected voice. For a completely model-free application use [PitWall Radar](Standalone/README.md).

Planned refueling is a separate local command. “Refuel to finish plus one lap” sets a single-stop amount with exactly one spare lap, if the fuel fits now. Questions about fuel need, projected rejoin, last service and repair timers are read-only.

### Moving radar

Solid bars move up as an overlapping rival advances and down as they fall back. The side comes from CarLeftRight. The vertical offset is estimated from relative lap progress and track length, including start-line wrap. If the nearby car count is ambiguous, both sides are occupied or telemetry is missing, dashed indicators report side only. Lateral clearance is unknown. DEMO cycles through passing maneuvers. Exit edit mode to see movement.

## PitWall Radar standalone

Build with `dotnet publish Standalone/PitWallRadar.csproj -c Release` or use the Standalone radar workflow. Run PitWallRadar.exe on Windows x64 without the main assistant. This target reads only the SDK shared telemetry mapping. It does not include the assistant, voice models, pit command sender or network client. No third-party NuGet packages are required. Position, size, opacity and language are stored separately in %LOCALAPPDATA%/PitWallRadar/layout.json.

Use borderless windowed mode, F12 or Move radar to drag, then double-click to lock. F12 polling is optional. Exit demo and editing for live data. A solid marker represents estimated track progress, with a nominal 4.2 m scale for both vehicles. Dashed bars show side only. The SDK spotter controls visibility. This is an estimate, not proof of clearance or anti-cheat certification.

## 0.18 RC1 and Radar 1.3

Both programs compile the same radar reader, filter, frame scheduler and display. The standalone executable only reads the simulator mapping. The assistant can also send pit requests. Disable **Pit service commands** for observation only. No Ollama or generative command interpreter is needed. Optional microphone recognition and speech synthesis still use voice models.

Use the demo with the microphone off to try the same parser with typed commands. Questions use multilingual word families. Service changes require a complete recognized instruction. Keep the unit in spoken fuel amounts.

| Українська | English | Русский |
|---|---|---|
| Чи дотягнемо на цьому пальному до фінішу? | Can we make it to the flag on fuel? | Доедем до финиша на этом топливе? |
| Що замовлено в боксах? | What's selected in the pit menu? | Что выбрано на пите? |
| Скільки часу стояв у боксах? | Last pit stop duration? | Время последнего пита? |
| Залиш гуму як є | Keep current tyres | Резину не трогай |
| Замініть обидва передні колеса | Swap both front tyres | Замените оба передних |
| Відкоти останню зміну | Undo that | Отмени последнее действие |

The radar does not request continuous animation frames on a clear track. The reader slows down when disconnected or off track. Recheck mirror positions and pit selections in Test Drive before racing. No third-party approval or anti-cheat guarantee is implied.

## Phrasebook and radar 1.4

Open **Phrasebook** to search by words from an example or reply. Choose a category, language and question or command filter. Expand a card to compare variants in all three languages. The guide is read-only. Replies illustrate a possible session, and live answers depend on available telemetry. The shared catalogue is in CommandGuide.cs. Its entries are finite examples, while grammatical word order, amounts, names and compound orders can produce additional sentences.

Both radar windows now read car positions and pit flags in bulk. The Windows workflow compares a 64-car buffer against scalar SDK reads, including ambiguous traffic and cars in pit lane. The benchmark measures telemetry processing only.

## 0.23 RC1 and Radar 2.0

Open **Engineer** to configure a profile, recognition threads and announcements. The default Balanced profile targets up to 60 radar updates per second and 3 main dashboard refreshes per second. Eco targets 30 and 1, Performance 144 and 5. Actual rates depend on WPF, display refresh and available CPU time. The game SDK can supply fewer samples. Controls and service acknowledgments have their own cadence. Eco loads Whisper on demand and unloads idle speech resources after about a minute. Repeated neural voice clips use a bounded RAM cache. The panel shows process CPU and working set, recognition time and PTT release to playback start when available.

### Voice and context

Try “Fuel”, “Can we make it?”, then “Then refuel with two extra laps”. Each follow-up must arrive within 30 seconds. A one to five lap reserve needs an explicit fuel instruction and either fuel context or an explicit plan. In the default demo, two reserve laps mean 17 L. A stale, conditional, uncertain or oversized request should never be assumed to have succeeded. Check service readback. Approximate phrase matching answers questions only. It is a rule-based classification, not a transcription probability.

Personal shortcuts map a short phrase to a question or tyre selection. Use PTT or typed input. Custom tyre shortcuts always require confirmation. The optional unmatched history keeps up to 80 typed or PTT transcripts under %LOCALAPPDATA%/PitWall. It stores no microphone audio. Clear the list from Engineer. Voice settings, aliases and the list are local to this installation.

Quiet keeps the low-fuel alert. Balanced adds rival and stint updates. Race Engineer adds personal best, consumption changes, temperature changes and fuel-saving targets. Custom enables individual switches. Existing speech, low-fuel and race announcement switches still apply. A separate optional side call is under Radar. Keep checking mirrors and use the simulator spotter.

### Radar recording

Open Radar or scroll down in the standalone app. Enable the radar, press Record, then Stop and Save. The .pwr file stores up to 10 minutes or 50,000 samples of relative time, side signal and estimated offsets before smoothing. It contains no names or audio. Recordings remain in memory only until saved. Use Demo and Replay to inspect a file. Live data never comes from a recording. This cannot recreate GPU stalls, network delays before observation or the full session. HUD counts processed render callbacks, not game FPS. Skipped SDK ticks may result from sampling cadence. Standalone side announcements require a matching local Windows SAPI language. They start disabled.

See [the deferred roadmap](ROADMAP.md).

### Grid theme and car badges
Use **Overlays → Grid** to switch an existing colour profile to the charcoal and yellow palette. The SR badge shows licence class, while the left stripe and number indicate car class. Purple identifies the fastest reported best in the class across the entire roster. Green (custom gain colour) identifies a personal best in Last. Equal times at millisecond precision share the highlight. Missing times and unknown makes receive no highlight or guessed logo.

The optional car column uses 30 monochrome manufacturer symbols from [Simple Icons 14.15.0](https://github.com/simple-icons/simple-icons/tree/14.15.0/icons), converted to WPF path syntax. [CC0 licence](https://github.com/simple-icons/simple-icons/blob/14.15.0/LICENSE). Trademarks belong to their respective owners. No affiliation or endorsement is implied.

### 0.25 RC1 and standalone Radar 2.1
Both Windows workflows run on every main push. The shared renderer resets its frame deadline when an overlap begins. The voice master switch is in the header and Engineer panel. It cancels recognition, interrupts playback and stops capture. Bind Assistant to a wheel button under Controls. Adaptive CPU usage defaults on. At 80% aggregate CPU use new recognition requests use one thread until load drops below 65%. Hands-free capture may pause between requests under load. Push-to-talk stays available. An in-progress native operation may take time to stop.

Standings GAP is enabled by default. It estimates seconds to the preceding position within the selected field, using class-normalized time or lap pace. Whole laps are marked L. Outside races it compares personal bests. Leaders, missing data and inconsistent order show a dash. Relative stays player-centred.
