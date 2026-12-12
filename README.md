# AOC Q27G2G4 black screen on DisplayPort (white power light, no menu): a hands-free reset

**Your monitor is probably not broken. Do not buy another one yet.**

This is for an AOC monitor on DisplayPort that goes black and stays black after a PC restart, a Windows or graphics driver update, a power-saving change, or a press of its own power button. One file, `Q27-reset.cmd`, brings the picture back in about 90 seconds without touching the monitor.

Found and tested on an **AOC Q27G2G4**. An earlier version of the reset, which needs one press of the monitor's power button, was also used by the owner on an **AOC 24G2W1G4**. Other AOC models are untested: please try it and report back.

## Is this your problem?

All of these are true:

- The screen is black, but the monitor's **power light is white**, as if it were on.
- The monitor's **own menu does not open** when you press its buttons.
- Windows still lists the monitor as connected and working. Nothing shows an error.
- Until now the only thing that brought it back was pulling the monitor's power plug.

## Fix it in 90 seconds

1. [Download the ZIP](https://github.com/musha1140/aoc-q27g2g4-black-screen-reset/archive/refs/heads/main.zip).
2. Right-click it in Windows and choose **Extract All**. Open the extracted folder.
3. Double-click **`Q27-reset.cmd`**. Windows may warn you because the file came from the internet. On a blue "Windows protected your PC" box, click **More info**, then **Run anyway**. On an "Open File - Security Warning" box, click **Run**. It is a plain text file; open it in Notepad first if you want to read what it does.
4. **Hands off the monitor.** Wait about 90 seconds while the window counts down.
5. The window asks whether the picture is back. Type Y or N.

You need Windows 10 or 11 (tested on Windows 11) and the monitor on DisplayPort. It installs nothing and needs no administrator rights. A second screen helps, so you can read the window while the monitor is black.

### If your monitor is not a Q27G2G4

The file looks for a monitor whose Windows device ID contains `AOC2702`. For another model, open a PowerShell or Command Prompt window in the extracted folder and run:

```
Q27-reset.cmd -Action Show
```

It lists every display with its device ID (for example `AOC2402` for the 24G2W1G4) and changes nothing. Check that exactly one display matches the ID you pick, then run the reset for it:

```
Q27-reset.cmd -Match AOC2402
```

The hands-free reset has only been tried on the Q27G2G4. If it does not work on your model, use the button version, which the owner has also used on the AOC2402:

```
Q27-reset.cmd -Action Button -Match AOC2402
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
- It is a **reset, not a cure**. The hang still happens; if a reset fails at 144 Hz, drop the display to **60 Hz** and turn **Auto Color Management** off in Windows Display Settings first (see the 2026-12-11 diff notes below).

**Tell us how it went.** [Open an issue](https://github.com/musha1140/aoc-q27g2g4-black-screen-reset/issues) with your monitor model, your graphics card, and whether it worked. Results from other AOC models, AMD and Intel graphics, and laptops are exactly what is missing.

---

# The evidence

Written 2026-11-11 and updated 2026-12-10, from tests on one monitor and one PC. Everything under "Observed" was seen on that hardware on those days. Everything under "Interpretation" is a working explanation that has not been proven.

**Owner's update after first publishing:** the owner restarted the PC. The monitor went black, and the script and power-button steps restored the picture. This is one additional observation on the same setup, not a prevention test.

## 1. Summary

- The monitor goes black and stays black after its **power button is pressed off and on**, or after the **PC restarts**, while connected by DisplayPort.
- In this state the **power light is white** (the monitor believes it is on), the screen is black, and the **monitor's own menu does not appear**.
- Windows and the graphics driver report the monitor as connected, healthy and showing 2560x1440. Nothing is logged as an error.
- The monitor is **not broken**. It can be brought back, and since 2026-12-10 there is a reset that needs **no hands on the monitor at all** (section 5a).
- The monitor's control channel (DDC/CI) keeps answering while the screen is hung. The hands-free reset uses it: sleep command, signal gap, signal back, wake command.
- The hang happens when the monitor starts up **while the PC is already sending it a signal**. When the PC is not sending a signal during start-up, the monitor starts and wakes normally.

## 2. Hardware and settings it was observed on

| Item | Value |
|---|---|
| Monitor | AOC, Windows name "Q27G2G4", device ID `DISPLAY\AOC2702`, 2560x1440. Its own control channel names it `CQ27G2` |
| Connection | DisplayPort, direct to the graphics card |
| Mode in use | 2560x1440 at 59.95 Hz on 2026-11-11 and for the first hands-free run on 2026-12-10; 143.91 Hz from 15:46 on 2026-12-10 |
| Monitor menu settings | Input Select: DP. DP Capability: 1.2. FreeSync: Off. Game Mode: Off. Overdrive: Off. On 2026-12-10 Input Select was found on Auto and was set back to DP (section 8) |
| Graphics card | NVIDIA GeForce RTX 5070 (ASUS), video BIOS 98.05.28.00.65. Driver 621.14 (32.0.16.2114) on 2026-11-11; 32.0.16.2147 on 2026-12-10 |
| Operating system | Windows 11 Pro, build 10.0.26300 (26300.10248 on 2026-12-10) |
| Other monitors on the same card | AOC 24G2W1G4 (1920x1080) and ARZOPA-315 (2560x1440). Neither shows the fault |

## 3. The three states

| State | Screen | Power light | Monitor's own menu | Recovers by itself when the PC sends a signal? |
|---|---|---|---|---|
| Normal | Picture | White | Works | n/a |
| Clean power saving (PC stopped sending a signal) | Black | Power saving | n/a | **Yes** (observed once, 2026-11-11 16:17) |
| **Hung** | Black | **White** | **Does not appear** | **No** |

The hung state and clean power saving look alike on the screen but are different. Clean power saving is harmless. The hung state needs a reset from section 5.

### What the monitor reports about itself

Read over the monitor control channel (DDC/CI) on 2026-12-10.

| Reading | Hung (13:37) | After recovery (15:15) | After the change to 144 Hz (15:46) |
|---|---|---|---|
| Input select | DisplayPort | DisplayPort | DisplayPort |
| Power mode | on | on | on |
| Refresh rate it measures | 60.00 Hz | 60.00 Hz | 144.30 Hz |
| Line rate it measures | 66,629 Hz | 66,629 Hz | 198,789 Hz |

The readings are the same hung and working, so a script cannot use them to see the hang. They do show that the monitor's control chip is alive, and is measuring the incoming signal, while the screen is black.

## 4. How to reproduce

**Method A, about 10 seconds:** with the PC running and showing a picture on the monitor, press the monitor's power button off, wait about 5 seconds, press it on.
Result: hung state. Observed 3 times out of 3 on 2026-11-11 (15:50, 16:20, and about 16:32 with Process Lasso stopped).

**Method B:** restart the PC.
Result: hung state. Reported by the owner as happening on every restart; not separately timed in the original tests. After publication, the owner restarted once and recovered the picture using the script and power-button steps.

## 5. How to recover

### 5a. Hands-free reset (new, 2026-12-10)

Double-click `Q27-reset.cmd`. Do not touch the monitor. The script does this:

1. Tells the monitor to **sleep**, over the monitor control channel (DDC/CI power mode "sleep"), and waits 20 seconds.
2. Makes the PC **stop sending the picture** for 30 seconds (same as "Disconnect this display").
3. Makes the PC **send the picture again** (same as "Extend desktop to this display") and waits 30 seconds. The monitor stays asleep.
4. Tells the monitor to **wake**.

Observed:

- **2026-12-10, 15:13 to 15:15, monitor hung, 59.95 Hz.** The four steps were sent one at a time with these waits (sleep 15:13:22, signal off 15:13:44, signal on 15:14:18, wake 15:14:52). **Picture back**, with the owner watching. The button reset (5b) had been run twice that afternoon without bringing it back.
- **2026-12-10, 15:49 to 15:51, the script itself, end to end, 143.91 Hz.** Every step was accepted (all result codes 0), the monitor reported "sleep" and then "on", and the layout was unchanged at the end. The owner confirmed afterwards that the monitor was showing a picture at 144 Hz. Whether it had been hung before this run is not known, so this run shows the script is safe to run at 144 Hz, not that it clears a hang there.

That is **one confirmed recovery**. The waits are the ones from that run; shorter waits have not been tried.

Before step 1 the script also checks two things:

- If the monitor is connected but is not part of the desktop, it asks Windows to extend the desktop to it. Not yet exercised.
- If the PC drives the monitor over DisplayPort but the monitor says it is listening to another input, it switches the monitor to DisplayPort. Not yet exercised: on the day it was needed the owner had already set the input back by hand, and it is not known whether this monitor answers on DisplayPort while it is listening to HDMI.

If the monitor does not answer on its control channel at all, the script falls back to 5b.

### 5b. Reset with the power button (2026-11-11)

1. Make the PC **stop sending a signal** to the monitor.
   - In Windows: Settings > System > Display > select the monitor > "Disconnect this display".
   - Or run `Q27-reset.cmd -Action Button`, which does steps 1 and 4 by itself with a 30 second gap.
2. Press the monitor's power button **off**.
3. Count to three and press it **on**.
4. Make the PC send a signal again: "Extend desktop to this display" (the script does this after 30 seconds).

Result: picture returns. Observed 2 times out of 2 using the script on 2026-11-11 (16:23 to 16:24, and 16:33 to 16:34), and once more by the owner after a PC restart. On 2026-12-10 it was run twice and the monitor was still hung afterwards (see the table below). The Windows Settings route for step 1 and 4 uses the same Windows function as the script, but has not yet been tested together with the button.

### 5c. Original reset (owner's method, used for weeks)

1. Settings > Display > select the monitor > "Disconnect this display".
2. Pull the monitor's power plug, plug it back in.
3. Wait about 10 seconds.
4. "Extend desktop to this display".

Result: picture returns. Observed on 2026-11-11 at 15:28 to 15:29 and 15:53 to 15:54.

### What does not recover it (all tested)

| Attempt | Result |
|---|---|
| Stop the signal for 40 s, send it again, monitor not touched (2026-11-11, 16:21 to 16:22) | Still hung |
| Stop the signal 4 s after the button press, send it again 11 s later (automatic, 2026-11-11, 16:20) | Still hung |
| Press the monitor's menu button | No menu |
| Power off and on while the PC keeps sending a signal (owner's earlier tests) | Hangs again |
| "Disconnect" then "Extend" with no power off/on (owner's earlier tests) | Still hung |
| The button reset (5b), run twice on 2026-12-10 (13:30 and 13:32) | Still hung (owner's report, 13:36). Windows logged one button press at 13:31:47, which was 30 s after the first run had already sent the signal again, so that press was not inside a gap. When the other presses fell was not recorded |
| Sleep command, signal gap, signal back, but **no wake command** (2026-12-10, 15:13 to 15:14) | The monitor stays asleep: it still reported "sleep" 8 s and 17 s after the signal returned. It needs the wake command |

## 6. Timeline of the tests

### 2026-11-11 (local time)

| Time | Action | What Windows logged | Result |
|---|---|---|---|
| 15:50:42 | Button off/on, PC sending signal | Kernel-PnP event 1010: monitor "surprise removed, missing on the bus", then immediately present again | Hung. No menu |
| 15:53:05 | Power plug pulled (after "Disconnect") | Kernel-PnP event 1010 | |
| 15:54:10 to 15:54:17 | "Extend" | Six Display events 4107 (SetDisplayConfig) | Picture back |
| 16:16:47 | Script stops the signal, monitor not touched | Nothing | Monitor enters power saving |
| 16:17:31 | Script sends the signal again | Nothing | **Picture back by itself** |
| 16:20:40 | Button off/on, PC sending signal | Kernel-PnP event 1010 | Hung. White light |
| 16:20:44 to 16:20:55 | Automatic stop and resend of the signal | Nothing | Still hung |
| 16:21:31 to 16:22:14 | Script stops the signal 43 s, resends | Nothing | Still hung |
| 16:23:40 | Script stops the signal; **button off/on during the gap** | **No event 1010 at all** | |
| 16:24:12 | Script sends the signal again | Nothing | **Picture back** |
| 16:25:32 | A power-plan change on the PC (see section 8) | Power-plan switch event | Monitor unaffected |
| 16:31:25 | Button off/on, PC sending signal, Process Lasso stopped | Kernel-PnP event 1010 | Hung. White light |
| 16:33:48 | Script stops the signal; button off/on during the gap | No event 1010 | |
| 16:34:21 | Script sends the signal again | Nothing | **Picture back** |

Two details worth noting:

- When the button is pressed while the PC is sending a signal, Windows logs the monitor dropping off the bus (event 1010). When the button is pressed while the PC is **not** sending a signal, Windows logs nothing.
- In every hung case Windows continued to list the monitor as present, active and at 2560x1440. A full read of Event Viewer for a restart (3,328 events) found no display or graphics-driver error.

### 2026-12-10 (local time)

| Time | Action | What was logged | Result |
|---|---|---|---|
| 13:30:38 to 13:31:17 | Button reset (5b), first run | Signal off and on, result codes 0 | |
| 13:31:47 | Button pressed while the PC was sending a signal | Kernel-PnP event 1010 | |
| 13:32:24 to 13:33:06 | Button reset (5b), second run | Signal off and on, result codes 0 | Still hung (owner, 13:36) |
| 13:37 | Monitor read over DDC/CI | It answers: input DisplayPort, power on | Control channel alive while hung |
| 15:13:22 | **Sleep command** | Monitor reports "sleep". Windows logs no drop | |
| 15:13:44 to 15:14:18 | Signal off for 34 s, then on | Result codes 0 | Monitor still reports "sleep" at 15:14:26 and 15:14:35 |
| 15:14:52 | **Wake command** | Kernel-PnP event 1010 at 15:14:53, monitor present again at once | **Picture back** (owner, 15:15) |
| 15:45 to 15:46 | 24G2W1G4 and Q27G2G4 changed from 60 Hz to 144 Hz | Signal figures 144.00 Hz and 143.91 Hz; the Q27 itself measures 144.30 Hz | |
| 15:49:36 to 15:51:19 | `Q27-reset.cmd` end to end, at 144 Hz | All result codes 0; monitor reports "sleep", then "on" | Picture showing (owner, 18:08). State before the run not known |
| 18:08 | ARZOPA changed from 60 Hz to 144 Hz | Signal figure 144.00 Hz | All three monitors at 144 Hz |

### 2026-12-11 (local time) — after Windows Update `KB5143579` (`26300.10248` → `26300.10251`)

| Time | Action | What was logged | Result |
|---|---|---|---|
| 13:22 | PC rebooted after `KB5143579` | `windows=26300.10251`, Q27G2G4 at **143.91 Hz**, Windows Auto Color Management (ACM) **ON** (`AutoColorManagementEnabled=1`, `GET_ADVANCED_COLOR_INFO_2` `val=0xC7`, `activeMode=1`) | Hung |
| 13:25:08 to 13:26:58 | `Q27-reset.cmd` (`862d7df`) hands-free at 143.91 Hz + ACM ON | All result codes 0; sleep/wake accepted | **NO** |
| 13:27:15 to 13:27:53 | `Q27-reset.cmd` button fallback at 143.91 Hz + ACM ON | Signal off and on, result codes 0 | **NO** |
| 22:16 | PC rebooted | Same state: 143.91 Hz + ACM ON | Hung |
| 22:17:03 to 22:18:47 | `Q27-reset.cmd` hands-free at 143.91 Hz + ACM ON | All result codes 0 | **NO** |
| 22:24:26 to 22:25:59 | `Q27-reset.cmd` hands-free at 143.91 Hz + ACM ON | Kernel-PnP event 1010 at 22:25:52 (on wake) | **NO** |
| 22:28:40 to 22:29:23 | `Q27-reset.cmd` button fallback at 143.91 Hz + ACM ON | Signal off 22:28:40, on 22:29:15; Kernel-PnP event 1010 at **22:29:49** (34 s *after* ON) | **NO** |
| 22:39:37 to 22:41:24 | `Q27-reset.cmd` hands-free at 143.91 Hz + ACM ON | Monitor reported `HDMI 1 (0x11), standby (0x02)`; script switched it to `DisplayPort (0x0F)` over DDC/CI (first exercise of the input check); Kernel-PnP event 1010 at 22:41:16 | Still black |
| 22:47:15 | Disabled Windows ACM (`SET_WCG_STATE=0`, `val=0x45`, `activeMode=0`) and switched Q27G2G4 from **143.91 Hz → 59.95 Hz** | DDC/CI confirmed 60.00 Hz (`VCP 0xAE=6000`) and 66,629 Hz line rate (`VCP 0xAC`) | Still black right after the mode switch alone (22:48:03) |
| 22:53:09 | Power-button cycle while Q27G2G4 was at **59.95 Hz + ACM OFF** | Kernel-PnP event 1010 on `UID4357` at 22:53:09 (`q27-path.log` in the prior-release checkout was not written) | **Picture back** (owner confirmed 22:53:30) |
| 22:59 | Isolation test: switched working Q27G2G4 from **59.95 Hz → 143.91 Hz** with **ACM still OFF** (`SDR`, `8bpc`, `flags=0x45`) | DDC/CI confirmed `144.30 Hz / 198,789 Hz`; no Event 1010 | **Hung again** (owner confirmed 23:02:25) — **isolates 143.91 Hz as a trigger independent of ACM** |
| 23:02:35 | Reverted Q27G2G4 from **143.91 Hz → 59.95 Hz** (ACM still OFF) | `ChangeDisplaySettingsEx(60Hz) = 0` | Still hung (owner confirmed 23:02:53) |
| 23:03:04 to 23:04:46 | Updated `Q27-reset.cmd` hands-free reset at **59.95 Hz + ACM OFF** | All result codes 0; sleep accepted; Kernel-PnP event 1010 at 23:04:39 (1 s after wake command, matching 2026-12-10) | **Picture back** (owner confirmed 23:06:01) |

### Diff notes: prior release (`a5bd40d` / `4dd21c4`) vs. hands-free release (`862d7df`) — what was wrong prior

Code diff (`git diff 4dd21c4..862d7df`):

- **`q27-path.ps1`:** **0 lines changed** (byte-for-byte identical between `a5bd40d`, `4dd21c4`, and `862d7df`).
- **`Q27-reset.cmd`:** Replaced the 23-line batch wrapper calling `q27-path.ps1 -Action Cycle -Seconds 30` with a 460-line self-contained PowerShell script adding DDC/CI (`0x60` input check, `0xD6` sleep/wake), `Extend()`, and `pc-state` logging. Its `SetDisplayConfig` `Off()` and `Restore()` flags (`SDC_USE_SUPPLIED | SDC_APPLY | SDC_ALLOW_CHANGES`, plus `SDC_SAVE` on restore) are identical to `q27-path.ps1`.

What was actually going wrong on 2026-12-11 (observed):

1. **Both scripts save and restore the current refresh rate verbatim — never dropping 144 Hz → 60 Hz.** Every recovery that has ever worked (2026-11-11, 2026-11-16, 2026-12-10, and 2026-12-11 22:53) happened at **59.95 Hz** (~241.5 MHz pixel clock). All 6 failed attempts on 2026-12-11 (4 hands-free + 2 button) restored straight back into **143.91 Hz** (592 MHz pixel clock).
2. **143.91 Hz isolated as the fault trigger on `26300.10251`; ACM was also enabled prior.** `MonitorDataStore\AOC27021069_01_07E5_6D` had `AutoColorManagementEnabled = 1` (`GET_ADVANCED_COLOR_INFO_2` `activeMode=1`, `0xC7`), whereas the unaffected `24G2W1G4` had `activeMode=0` (SDR). At 22:59, switching the working monitor to **143.91 Hz with ACM still OFF** immediately re-hung it; dropping back to **59.95 Hz** and running the hands-free reset at 23:03 recovered it cleanly. That proves **143.91 Hz alone triggers the hang and blocks recovery on `26300.10251`**, even without ACM.
3. **Button-fallback timing difference in `862d7df`:** In `a5bd40d`, the batch wrapper printed the power-button instructions first and PowerShell spent ~2–3 s compiling `Add-Type` before calling `Off()`. In `862d7df`, `Add-Type` is already compiled when `ButtonRound` starts, so `Off()` fires the same millisecond the prompt prints—easy to miss the 30 s window (as seen at 22:28:40 → 22:29:15, where Event 1010 landed at 22:29:49, 34 s after the signal had already resumed).
4. **Telemetry blind spots in `PcStateLine`:** `Q27-reset.cmd` logged OS build, GPU driver, power plan, hotfix, and boot time, but did not log `AdvColor` / ACM state (`GET_ADVANCED_COLOR_INFO_2`) or DDC/CI measured frequencies (`VCP 0xAE` / `0xAC`), hiding the 144 Hz and ACM state changes.

## 7. Interpretation (not proven)

The monitor hangs when its start-up coincides with a DisplayPort link that the PC is already driving or immediately re-establishing. If the link is idle while the monitor starts, and is brought up afterwards, the monitor accepts it. This would explain why the button and plug resets need the PC to stop sending a signal *before* the monitor is switched off and on, and why a power off/on alone hangs it again.

Added 2026-12-10: a **wake by command** with the signal already present did not hang the monitor, where a **power-button start** with the signal present does (section 4, method A). The part of the monitor that is hung can be put to sleep and woken by its own control chip, which stays alive throughout. Seen in one recovery, so not established.

Not established:
- Whether the fault is in the monitor's firmware, in how this graphics driver re-establishes the link, or in the combination. No DisplayPort-level trace was captured.
- Whether another driver version, DP Capability 1.1, or a different graphics card behaves differently. None of these was tested.
- What exactly happens during a PC restart. Only the button case was tested step by step.
- Whether the signal gap in the hands-free reset is needed at all, or whether sleep and wake alone would do. Not tried.

## 8. Other software and settings checked

- **Process Lasso** (Bitsum): its background service was found changing the Windows power plan at every shutdown and about 10 seconds after every start-up (65 changes in 30 days). Stopping the service triggers the same change. The monitor stayed on through that change (2026-11-11, 16:25), so a power-plan change by itself does not cause the hang. With the service stopped and none of its programs running (confirmed 16:30:52), a button off/on still produced the hung state (black, white light). **Process Lasso is therefore not needed for the hang in the button case.** Its effect on the restart case has not been tested.
- **Razer** services: running at start-up; not yet tested.
- No AOC software (G-Menu, e-Saver) is installed.
- **Triggers named by the owner (2026-12-10):** power-saving changes made by other programs, Windows updates and graphics driver updates. Not tested one by one. On 2026-12-10 the PC had Windows update KB5135566 installed that same day and graphics driver 32.0.16.2147, where it had 32.0.16.2114 on 2026-11-11. `Q27-reset.cmd` now records the Windows build, graphics driver, power plan, last update and boot time at every run, and says which of them changed since the previous run, so that a pattern can show up in `Q27-reset.log`.
- **Input Select on Auto:** on 2026-12-10 the owner found the monitor listening to HDMI 2 with Input Select on Auto, probably after a cable had been in that socket for a minute, and set it back to DP in the menu. While the monitor listens to HDMI 2, no reset on DisplayPort can bring a picture. Keep Input Select on DP.

## 9. Files in this folder

| File | What it is |
|---|---|
| `README.md` | This document |
| `Q27-reset.cmd` | **The one file.** Double-click it for the hands-free reset (5a). It is self-contained: a few batch lines that start the PowerShell written below them |
| `q27-path.ps1` | The older separate tool from 2026-11-11: a software version of "Disconnect this display" and "Extend" for one monitor. `Q27-reset.cmd` no longer needs it; it is kept because it still works by itself |

### Using `Q27-reset.cmd`

```
Q27-reset.cmd                  hands-free reset (same as double-clicking)
Q27-reset.cmd -Action Show     look only: displays, the monitor's input and power state, the PC state
Q27-reset.cmd -Action Button   the button reset (5b)
```

| Option | Effect |
|---|---|
| `-Match` | Chooses the monitor by a piece of its Windows device ID. Default `AOC2702` |
| `-SleepSeconds` | Wait after the sleep command. Default 20 |
| `-GapSeconds` | How long the PC sends no picture. Default 30 |
| `-SettleSeconds` | Wait after the picture is sent again, before the wake command. Default 30 |
| `-KeepHz` | Skip temporarily dropping a >60 Hz display to 60 Hz before resetting |
| `-NoAsk` | Do not ask "is the picture back?" at the end (for unattended runs) |

- It talks to **one** monitor only, the one that matches `-Match`. Other monitors are listed but never sent anything.
- At the end it asks whether the picture is back and writes the answer to `Q27-reset.log`, because no script can see the screen.
- It uses standard Windows functions (`QueryDisplayConfig`, `SetDisplayConfig`, and the monitor configuration functions in `dxva2.dll`). It installs nothing and needs no administrator rights.
- The monitor needs DDC/CI switched on in its own menu (Extra > DDC/CI).
- Requires Windows PowerShell 5.1 and must run in the signed-in user's session.

### Using `q27-path.ps1` directly

```
powershell -NoProfile -ExecutionPolicy Bypass -File q27-path.ps1 -Action Show
powershell -NoProfile -ExecutionPolicy Bypass -File q27-path.ps1 -Action Cycle -Seconds 30
```

| Action | Effect |
|---|---|
| `Show` | Lists the displays Windows is driving. Changes nothing |
| `Validate` | Asks Windows whether Off and On would be accepted. Changes nothing |
| `Off` | Stops driving the matching monitor. Saves the current layout to `q27-layout.bin` first. Not stored as Windows' remembered layout |
| `On` | Puts back the exact layout saved by `Off`. Also puts back a layout saved by `Q27-reset.cmd`, if that was closed in the middle of a run |
| `Cycle -Seconds N` | `Off`, wait N seconds, `On` |

- `-Match` chooses the monitor by a piece of its device ID. The default is `AOC2702`. It takes the first display that matches, so check with `Show` that only the intended one does.
- For the 24G2W1G4: `powershell -NoProfile -ExecutionPolicy Bypass -File .\q27-path.ps1 -Action Cycle -Seconds 30 -Match AOC2402`. After the output reports a successful `OFF` (result code 0), turn that monitor off, count to three, and turn it on. If `OFF` is refused or no display matches, nothing was disconnected; do not go on with the button steps. The owner confirms this has been used on the AOC2402.
- The saved layout file is only valid until the next PC restart.

## 10. Still open

1. **Prevention.** The reset recovers the monitor; it does not stop the hang happening. The aim is for the PC to hold back its signal automatically whenever the monitor is starting.
2. More runs of the hands-free reset from the hung state, including at 144 Hz, and with shorter waits.
3. The PC-restart hang, step by step: the button reset worked after a restart, but the cause of the hang was not traced.
4. The input check, with the monitor really listening to an HDMI input.
5. Button test with the Razer services stopped. (Done for Process Lasso: it still hangs.)
6. An older graphics driver, and DP Capability 1.1, as comparisons.

---

## Status (2026-12-11)

This is a **reset, not a cure**. The hang still happens.

- At **59.95 Hz (60 Hz) with ACM off**, every tested recovery method has worked: button reset (2026-11-11 ×2, 2026-11-16), hands-free reset (**2 of 2**: 2026-12-10 and 2026-12-11), and power-button cycle after dropping from 144 Hz (2026-12-11).
- At **143.91 Hz (144 Hz)** on `26300.10251` (`KB5143579`), **0 of 6** resets worked on 2026-12-11 (4 hands-free, 2 button), and switching a working 60 Hz / ACM-off display back to 143.91 Hz immediately re-hung it. `Q27-reset.cmd` now disables ACM and temporarily drops >60 Hz targets to 60 Hz before resetting (offering to restore the original refresh rate once the picture is back), adds a 4 s prep countdown to `ButtonRound`, and logs ACM/VCP frequency state.

## Contributing

Pull requests are welcome, especially:

- results on other AOC models, cables or graphics cards (say what you tested and how many times it worked);
- the restart case;
- shorter waits for the hands-free reset, and whether sleep and wake alone are enough.

Please report what you observed on your own hardware. Forum posts are ideas to test, not evidence.

## Credit

Found and written by Claude (Anthropic's Claude Mythos 5.2, running in Claude Code) on the owner's PC on 2026-11-11, by testing on the real hardware, and extended with the hands-free reset on 2026-12-10. The owner ran every physical step, pushed for tests over forum reading, and named power-saving changes, Windows updates and driver updates as the things that set the fault off.
