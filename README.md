<div align="center">

# AOC Q27G2G4 DisplayPort Black Screen Reset

**Hands-free Windows 10/11 recovery for AOC monitors stuck on a black screen with a white power light and unresponsive OSD menu.**

[![Build Q27-reset.exe](../../actions/workflows/build-exe.yml/badge.svg)](https://github.com/musha1140/aoc-q27g2g4-black-screen-reset/actions/runs/49616648399)

<br/>

<a href="../../releases/latest/download/Q27-reset.exe">
  <img src="assets/download-exe.svg" alt="Download Q27-reset.exe (v1.0.6 • Windows 10/11 • SHA-256 Verified)" width="620"/>
</a>

<br/>

[Download & Verify](#download--verify-q27-resetexe) • [How It Works](#how-it-works) • [Verified Run & Logs](#verified-hardware-run--logs) • [Other Models](#other-aoc-models--troubleshooting) • [Monitors Covered](#monitors-covered--official-links) • [Q27G4ZR Settings](#recommended-best-output-settings-for-aoc-q27g4zr)

</div>

---

> [!IMPORTANT]
> **Your monitor is probably not broken. Do not buy another one yet.**
>
> This tool fixes an AOC DisplayPort scaler hang that happens after a PC restart, a Windows or GPU driver update, a power-saving transition, or pressing the monitor's own power button. One file, **`Q27-reset.exe`** (or **`Q27-reset.cmd`**), restores the picture in ~90 seconds without touching the monitor, installing anything, or requiring administrator rights.

> [!TIP]
> **Quick 4-Symptom Check — Is this your problem?**
> All four of these are true:
> 1. The screen is **black**, but the monitor's **power light is white** (as if it were on).
> 2. The monitor's **own OSD menu does not open** when you press its buttons.
> 3. **Windows still lists the monitor** as connected and working with no error.
> 4. Until now, the **only thing** that brought the picture back was **unplugging the monitor's power cable**.

---

## How It Works

![Hands-free 4-step DisplayPort recovery pipeline](assets/recovery-flow.svg)

`Q27-reset.exe` targets **only** the matching monitor (`MONITOR\AOC2702` by default). Your other displays are listed for diagnostics and left completely untouched. Next to itself, it writes only a timestamped run log and a snapshot of your display layout.

---

## Download & Verify `Q27-reset.exe`

`Q27-reset.exe` is compiled deterministically from [`Q27-reset.cs`](Q27-reset.cs) using Roslyn `csc.exe` targeting .NET Framework 4.8 (`-deterministic -optimize+ -debug-`, zero runtime installation required on Windows 10/11).

| Artifact | Details | Link |
| :--- | :--- | :--- |
| **Executable** | `Q27-reset.exe` (`v1.0.6`, standalone) | [Direct Download](../../releases/latest/download/Q27-reset.exe) |
| **All Release Assets** | `Q27-reset.exe`, `SHA256SUMS.txt`, `Q27-reset.exe.sha256` | [GitHub Releases](https://github.com/musha1140/aoc-q27g2g4-black-screen-reset/releases) |
| **Deterministic Build Run** | GitHub Actions workflow run `#49616648399` | [View Build Run](https://github.com/musha1140/aoc-q27g2g4-black-screen-reset/actions/runs/49616648399) |
| **Expected SHA-256 (`v1.0.6`)** | `547f18eb35b19d0d3a07b8e2a7b4473b2bb79827f41046a9a430102fa0bf8820` | Verified below |

### Verify SHA-256 & Build Provenance

- **PowerShell:**
  ```powershell
  (Get-FileHash -Algorithm SHA256 .\Q27-reset.exe).Hash.ToLower()
  ```
- **Git Bash / Linux:**
  ```bash
  sha256sum -c SHA256SUMS.txt
  ```
- **GitHub CLI build provenance attestation:**
  ```powershell
  gh attestation verify Q27-reset.exe --owner musha1140
  ```

<details>
<summary><b>Script Alternatives (<code>Q27-reset.cmd</code> / <code>q27-path.ps1</code>) & SmartScreen Notes</b></summary>

1. [Download the repository ZIP](../../archive/refs/heads/main.zip) (or download `Q27-reset.exe` above).
2. Right-click the ZIP in Windows and choose **Extract All**, then open the extracted folder.
3. Double-click **`Q27-reset.cmd`** (which invokes `Q27-reset.cs` / `q27-path.ps1`) or **`Q27-reset.exe`**.
   - If Windows SmartScreen shows **"Windows protected your PC"**, click **More info** -> **Run anyway**.
   - If an **"Open File - Security Warning"** box appears, click **Run**.
   - Both `Q27-reset.cmd`, `q27-path.ps1`, and `Q27-reset.cs` are plain text files; inspect them in Notepad first if you prefer.
4. **Hands off the monitor** for ~90 seconds while the window counts down.
5. When prompted, type **Y** or **N** to confirm whether the picture is back.

*Requirements:* Windows 10 or 11 (tested on Windows 11), monitor connected via **DisplayPort**, no administrator rights needed. A second screen helps so you can read the console while the target monitor is black.

</details>

<details id="other-aoc-models--troubleshooting">
<summary><b>Other AOC Models (<code>-Action Show</code>, <code>-Match</code>, <code>-Action Button</code>) & If Picture Doesn't Return</b></summary>

### Other AOC Models

By default, the tool targets Windows device IDs containing `AOC2702`. To list all connected displays and find your monitor's ID (for example `AOC2402` on the AOC 24G2W1G4):

```powershell
Q27-reset.exe -Action Show
```

Verify that exactly one display matches the ID you choose, then run:

```powershell
Q27-reset.exe -Match AOC2402
```

If the hands-free DDC/CI reset does not clear the hang on your model, use the **button reset** mode (tested by the owner on `AOC2402` and `AOC2702`):

```powershell
Q27-reset.exe -Action Button -Match AOC2402
```

### If the Picture Does Not Come Back

- Run `Q27-reset.exe` once more, or answer **N** when asked if the picture is back to automatically enter **button reset** mode (drops the DisplayPort signal for 30 seconds while you press the monitor's power button **Off**, count to 3, and **On**).
- Once the OSD menu is accessible, verify two monitor settings:
  - **Input Select:** Set to **`DP`** (not `Auto`, which can wander to an empty HDMI port and stay black).
  - **DDC/CI:** Set to **`On`** (usually under **Extra** in the OSD).
- **Last-resort manual sequence:** Windows Settings -> System -> Display -> select the monitor -> **Disconnect this display** -> unplug the monitor's power cord and plug it back in -> wait 10 seconds -> **Extend desktop to this display**.

</details>

---

## Verified Hardware Run & Logs

![Windows Terminal preview of logged-run-122526.log](assets/terminal-preview.svg)

Full captured session log: **[`logged-run-122526.log`](logged-run-122526.log)** (`2026-12-15`, Windows 11 `26300.10251`, NVIDIA GeForce RTX 5070 `32.0.16.2147`, post-`KB5143579`).

### Honest Test Numbers (AOC Q27G2G4 • RTX 5070 • Windows 11)

- **Hands-free reset (`59.95 Hz`):** Brought the picture back **2 times out of 2** from a real hang (`2026-12-10` and `2026-12-11`).
- **Post-`KB5143579` at `143.91 Hz` (`2026-12-11`):** Hands-free reset failed **4 times out of 4** while running at **143.91 Hz**; switching back to **143.91 Hz** with ACM already off immediately re-hung the monitor, whereas running the hands-free reset back at **59.95 Hz** brought the picture right back.
- **Button reset fallback:** Worked **2 times out of 2** on `2026-11-11` and **1/1** on `2026-11-16` at **59.95 Hz** (and in [`logged-run-122526.log`](logged-run-122526.log) on `2026-12-15`). Failed **2 times out of 2** on `2026-12-11` at **143.91 Hz** with **ACM enabled**; picture returned after disabling ACM, dropping back to **59.95 Hz**, and power-cycling.

---

## Monitors Covered & Official Links

<table>
  <tr>
    <td align="center" width="50%">
      <img src="https://cdn.sanity.io/images/hf5b3axp/production/965ceb91258d481166883a73c954b9c1de78a936-3840x3840.png?w=1920&fit=max&auto=format" alt="AOC Q27G2 / Q27G2U" width="260"/><br/><br/>
      <strong>AOC Q27G2 / Q27G2U</strong><br/>
      <sub>EDID: <code>Q27G2G4</code> • Windows ID: <code>MONITOR\AOC2702</code></sub><br/><br/>
      <a href="https://www.aoc.com/uk/gaming/monitors/q27g2u_bk">AOC UK Product Page</a> •
      <a href="https://www.aoc.com/us/gaming/monitors/cq27g2">AOC US (CQ27G2)</a>
    </td>
    <td align="center" width="50%">
      <img src="https://cdn.sanity.io/images/hf5b3axp/production/bd3b727a08e82b2bff1729d5d08665f5b64dca24-2000x2000.png?w=1920&fit=max&auto=format" alt="AOC Q27G4ZR" width="260"/><br/><br/>
      <strong>AOC Q27G4ZR</strong><br/>
      <sub>Companion 240 Hz / 260 Hz OC QHD Fast IPS</sub><br/><br/>
      <a href="https://www.aoc.com/uk/gaming/monitors/q27g4zr">AOC UK Product Page</a> •
      <a href="https://monitorgarage.com/en/monitor/aoc-q27g4zr/">MonitorGarage Specs</a> •
      <a href="https://displaystested.com/monitor-review/133-aoc-q27g4zr/">DisplaysTested Review</a>
    </td>
  </tr>
</table>

---

## Recommended Best-Output Settings for AOC Q27G4ZR

If you are running an **AOC Q27G4ZR** (standalone or alongside an **AOC Q27G2G4**), use these settings for the cleanest image, full refresh rate, and reliable VRR:

| Category | Setting | Recommended Value | Notes |
| :--- | :--- | :--- | :--- |
| **Connection & Extra OSD** | Cable / Port | **DisplayPort 1.4** | Required for `2560x1440 @ 240 Hz` native / `260 Hz` OC & `48–260 Hz` VRR (HDMI 2.0 caps at 144 Hz) |
| | Input Select | **`DP`** | Avoid `Auto` so the monitor does not wander to an unused input |
| | DDC/CI | **`On`** | Required for software sleep/wake control |
| **OSD Game Setting** | Gaming Mode | **`Off` / `Standard`** | Cleanest baseline without artificial sharpening |
| | Adaptive-Sync | **`On`** | Enables VRR |
| | Low Input Lag | **`On`** | Minimizes scaler latency |
| | Overdrive | **`Faster`** (200–260 fps) / **`Fast`** (lower-FPS VRR) | Avoid `Fastest` to prevent inverse ghosting / overshoot |
| | Shadow Control | **`50`** | Neutral black crush / lift |
| | MBR (Motion Blur Reduction) | **`Off`** | Keeps VRR active and full brightness |
| **OSD Color / Luminance** | Eco Mode | **`Standard`** | Full luminance control |
| | DCR (Dynamic Contrast) | **`Off`** | Prevents brightness pumping |
| | Contrast | **`50`** | Native contrast without clipping |
| | HDR | **`Off`** | Recommended for SDR desktop & gaming use |
| | Color Space | **`sRGB`** (or **Panel Native + Warm + Gamma 1**) | `sRGB` gives **Delta E < 1.5 / Gamma 2.2**; Panel Native for wide-gamut punch |
| **Windows 11 & NVIDIA** | Resolution & Refresh | **`2560 x 1440` (PC section) @ `240 Hz` / `260 Hz` OC** | Use the **PC** resolution list, not Ultra HD/HD/SD |
| | Color Depth & Range | **`8 bpc`, `RGB`, `Full`** | Full output dynamic range |
| | G-SYNC | **Enable for Full-screen mode** | Clean VRR behavior |
| | Windows Auto Color Mgmt (ACM) | **`Off`** | Keep **Off** when using `sRGB` OSD mode or multi-monitor setups with `Q27G2G4` |

---

## Credits & Contributions

- Found, tested, and maintained by **[@musha1140](https://github.com/musha1140)** on an **AOC Q27G2G4** (`MONITOR\AOC2702`) and **AOC 24G2W1G4** (`MONITOR\AOC2402`).
- **Other AOC models are untested — contributions welcome!** If you test `Q27-reset.exe -Action Show` / `-Action Button` on another AOC monitor, please open an issue or pull request with your `MONITOR\...` device ID, refresh rate, and whether hands-free or button reset worked.
