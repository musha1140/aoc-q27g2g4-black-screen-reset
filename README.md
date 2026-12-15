# AOC Q27G2G4 black screen on DisplayPort (white power light, no menu): a hands-free reset

**Your monitor is probably not broken. Do not buy another one yet. (OR USE THE ONE TIME FREE REPLACEMENT VIA RESPAWN, WAIT UNTIL YOU DROP IT OR PUNCH IT IN RAGE, AS IS COVERED IN THEIR RE-SPAWN WARRENTY**

This is for an AOC monitor on DisplayPort that goes black and stays black after a PC restart, a Windows or graphics driver update, a power-saving change, or a press of its own power button. One file, `Q27-reset.exe` (or `Q27-reset.cmd`), brings the picture back in about 90 seconds without touching the monitor.

Found and tested on an **AOC Q27G2G4**. An earlier version of the reset, which needs one press of the monitor's power button, was also used by the owner on an **AOC 24G2W1G4**. Other AOC models are untested: please try it and report back.

## Official Monitor Links & References

- **AOC Q27G2 / Q27G2U** (EDID `Q27G2G4`, Windows ID `MONITOR\AOC2702`): [Official AOC Product Page](https://www.aoc.com/uk/gaming/monitors/q27g2u_bk)
- **AOC Q27G4ZR**: [Official AOC Product Page](https://www.aoc.com/uk/gaming/monitors/q27g4zr)
  - Lab specs & reviews: [MonitorGarage — AOC Q27G4ZR](https://monitorgarage.com/en/monitor/aoc-q27g4zr/) | [DisplaysTested — AOC Q27G4ZR Review](https://displaystested.com/monitor-review/133-aoc-q27g4zr/)

## Is this your problem?

All of these are true:

- The screen is black, but the monitor's **power light is white**, as if it were on.
- The monitor's **own menu does not open** when you press its buttons.
- Windows still lists the monitor as connected and working. Nothing shows an error.
- Until now the only thing that brought it back was pulling the monitor's power plug.

## Download `Q27-reset.exe` (Windows executable)

`Q27-reset.exe` is compiled deterministically from [`Q27-reset.cs`](Q27-reset.cs) using Roslyn `csc.exe` targeting .NET Framework 4.8 (`-deterministic -optimize+ -debug-`, zero runtime installation required on Windows 10/11).

1. Download **`Q27-reset.exe`** directly from the [Latest GitHub Release](../../releases/latest) (direct asset: [`Q27-reset.exe`](../../releases/latest/download/Q27-reset.exe), release [v1.0.6](../../releases/tag/v1.0.6)) along with `SHA256SUMS.txt` and `Q27-reset.exe.sha256`.
2. Double-click **`Q27-reset.exe`** (the window stays open on exit when double-clicked with no arguments), or run it from PowerShell / Command Prompt (`Q27-reset.exe -Help` for all CLI options: `-Action Fix|Show|Button`, `-Match`, `-Help`).

### Verify SHA-256 Checksum & Build Provenance

Compare your downloaded `Q27-reset.exe` against `SHA256SUMS.txt` / `Q27-reset.exe.sha256` from the [Latest Release](../../releases/latest) (for `v1.0.6`, SHA-256 is `547f18eb35b19d0d3a07b8e2a7b4473b2bb79827f41046a9a430102fa0bf8820`):

- **PowerShell:**
  ```powershell
  (Get-FileHash -Algorithm SHA256 .\Q27-reset.exe).Hash.ToLower()
  ```
- **Git Bash / Linux (`sha256sum`):**
  ```bash
  sha256sum -c SHA256SUMS.txt
  ```
- **GitHub CLI build provenance attestation:**
  ```powershell
  gh attestation verify Q27-reset.exe --owner musha1140
  ```

## Fix it in 90 seconds (script alternative: `Q27-reset.cmd`)

1. [Download the ZIP](../../archive/refs/heads/main.zip) (or download `Q27-reset.exe` above).
2. Right-click it in Windows and choose **Extract All**. Open the extracted folder.
3. Double-click **`Q27-reset.cmd`** (or **`Q27-reset.exe`**). Windows may warn you because the file came from the internet. On a blue "Windows protected your PC" box, click **More info**, then **Run anyway**. On an "Open File - Security Warning" box, click **Run**. Both `Q27-reset.cmd` and `Q27-reset.cs` are plain text files; open them in Notepad first if you want to read what they do.
4. **Hands off the monitor.** Wait about 90 seconds while the window counts down.
5. The window asks whether the picture is back. Type Y or N.

You need Windows 10 or 11 (tested on Windows 11) and the monitor on DisplayPort. It installs nothing and needs no administrator rights. A second screen helps, so you can read the window while the monitor is black.

### If your monitor is not a Q27G2G4

The tool looks for a monitor whose Windows device ID contains `AOC2702`. For another model, open a PowerShell or Command Prompt window in the folder and run:

```
Q27-reset.exe -Action Show
```

It lists every display with its device ID (for example `AOC2402` for the 24G2W1G4) and changes nothing. Check that exactly one display matches the ID you pick, then run the reset for it:

```
Q27-reset.exe -Match AOC2402
```

The hands-free reset has only been tried on the Q27G2G4. If it does not work on your model, use the button version, which the owner has also used on the AOC2402:

```
Q27-reset.exe -Action Button -Match AOC2402
```

### If the picture does not come back

- Run it once more.
- Answer N when it asks, and it offers the **button reset**: it pauses the signal for 30 seconds while you press the monitor's power button off, count to three, and on.
- When you can see the monitor's menu, check two settings: **Input Select must be DP, not Auto** (on Auto it can wander to an empty HDMI input and stay there), and **DDC/CI must be on** (in the monitor's menu, usually under Extra).
- Last resort, the method that always worked: Windows Settings > System > Display > select the monitor > "Disconnect this display"; pull the monitor's power plug and put it back; wait 10 seconds; "Extend desktop to this display".

### What it does to your PC and monitor

1. Sends the monitor the standard "sleep" command over the monitor control channel (DDC/CI).
2. Pauses the picture signal to that one monitor for 30 seconds (the same as "Disconnect this display").
3. Sends the picture again (the same as "Extend desktop to this display"), with your layout put back exactly as it was.
4. Sends the monitor the standard "wake" command.

It talks to one monitor only. Your other monitors are listed but never sent anything. It writes two small files next to itself, a log and a copy of your display layout, and nothing else.

### How sure is this?

Honest numbers, from one monitor and one PC (NVIDIA RTX 5070, Windows 11):

- **Hands-free reset:** brought the picture back **2 times out of 2** from a real hang at **59.95 Hz** (2026-12-10 and 2026-12-11). On 2026-12-11 (after Windows Update `KB5143579`, while at **143.91 Hz**), it failed **4 times out of 4**; switching to **143.91 Hz** with ACM already off immediately re-hung the monitor, and running the hands-free reset back at **59.95 Hz** brought the picture right back.
- **Button reset:** worked 2 times out of 2 on 2026-11-11 and once more on 2026-11-16 at **59.95 Hz**. Failed 2 times out of 2 on 2026-12-11 at **143.91 Hz** with ACM enabled; picture returned on 2026-12-11 after disabling ACM, dropping back to **59.95 Hz**, and power-cycling.

## Recommended Best-Output Settings for AOC Q27G4ZR

If you are running an **AOC Q27G4ZR** (either standalone or alongside an AOC Q27G2G4), use these settings for the cleanest image, full refresh rate, and reliable VRR:

- **Connection & Extra OSD:**
  - Use **DisplayPort 1.4** (required for **2560x1440 @ 240 Hz native / 260 Hz OC** and **48–260 Hz VRR**; HDMI 2.0 caps at 144 Hz).
  - **Input Select:** `DP` (avoid `Auto` so the monitor does not wander to an unused input).
  - **DDC/CI:** `On`.
- **OSD Game Setting:**
  - **Gaming Mode:** `Off` / `Standard`
  - **Adaptive-Sync:** `On`
  - **Low Input Lag:** `On`
  - **Overdrive:** `Faster` for 200–260 fps, or `Fast` for lower-FPS VRR (avoid `Fastest` to prevent inverse ghosting / overshoot).
  - **Shadow Control:** `50`
  - **MBR (Motion Blur Reduction):** `Off` (keeps VRR active and full brightness).
- **OSD Color / Luminance:**
  - **Eco Mode:** `Standard`
  - **DCR (Dynamic Contrast):** `Off`
  - **Contrast:** `50`
  - **HDR:** `Off` in SDR desktop/gaming use
  - **Color Space:** `sRGB` for accurate **Delta E < 1.5 / Gamma 2.2** desktop & gaming, or **Panel Native + Color Temp `Warm` + Gamma `1`** for full wide-gamut punch.
- **Windows 11 & NVIDIA Control Panel:**
  - **Resolution & Refresh Rate:** `2560 x 1440` (**PC** section, not Ultra HD/HD/SD) @ **240 Hz** (or **260 Hz** OC).
  - **Color Depth & Dynamic Range:** **8 bpc**, **RGB**, **Full** output dynamic range.
  - **G-SYNC:** Enable for **Full-screen** mode.
  - **Windows Auto Color Management (ACM):** Keep **Off** when using the monitor's `sRGB` OSD mode or in multi-monitor setups alongside the `Q27G2G4`.
