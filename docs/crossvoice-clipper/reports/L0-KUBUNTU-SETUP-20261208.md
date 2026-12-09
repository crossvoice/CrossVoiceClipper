# L0 · Kubuntu on the Linux bench PC · setup steps

Prepared 2026-12-08 for slice L0 (ROADMAP), after my Windows check of `l1`. I install
Kubuntu on my second PC, with the RTX 3080 (D142), and then run L1's Linux evidence there (NEXT_STEPS). Nothing
here has been tried on that PC yet: these are instructions, not evidence.

## 1. The choices behind the steps

| Choice | Why |
| --- | --- |
| **Kubuntu 26.04.1 LTS**, the current Ubuntu LTS (released 2026-04-23; 26.04.1 since 2026-08-27) | D143 targets Ubuntu LTS 24.04 and 26.04; 26.04 is what a new user installs today. Kubuntu 26.10 is not an LTS |
| **Ubuntu's NVIDIA driver** (`ubuntu-drivers install`, 595 on 26.04) | L1's floor on Linux is 570.124.06; Ubuntu's packaged modules are signed, so Secure Boot can stay on |
| **Secure Boot left on** | A user's PC has it on; if a blue «MOK management» screen appears once, it is enrolled as in §4 |
| **SSH from the Windows PC, with a key** (preferred), or a USB stick | With SSH I copy each Linux build, run the scripts as the normal user and bring the evidence back, with nothing carried by hand. It needs no `sudo` and no password |
| **A normal user, not root** | L1's permission tests need a normal user (PROJECT_STATE, L1's limits) |

Plasma 6.6 on Kubuntu 26.04 runs Wayland only (X11 is not supported); L1 has no interface, and L2's web client runs in the
browser, so this does not matter for Clipper.

## 2. Before: on the Windows PC

1. Download `kubuntu-26.04.1-desktop-amd64.iso` from [kubuntu.org/download](https://kubuntu.org/download/), and the
   `SHA256SUMS` file of the same folder on `cdimage.ubuntu.com/kubuntu/releases/26.04.1/release/`.
2. Check the image:

   ```powershell
   Get-FileHash .\kubuntu-26.04.1-desktop-amd64.iso -Algorithm SHA256
   ```

   The hash must equal the line for that file in `SHA256SUMS`.
3. Write it to a USB stick of 8 GB or more (erases the stick) with [Rufus](https://rufus.ie), accepting its recommended
   options.
4. If the second PC has Windows with data to keep, and BitLocker is on there, write down its recovery key first, and
   shrink the Windows partition from Windows' Disk Management to leave at least 120 GB free.

## 3. Installing Kubuntu on the second PC

1. Boot from the USB stick (the firmware's boot menu, usually F8, F11 or F12) and choose to install Kubuntu.
2. Language and keyboard: Spanish (Spain) if wanted; Clipper does not care.
3. Network: connect, so the installer can fetch updates.
4. Software: the normal installation. If the installer offers third-party software or drivers for graphics, tick it;
   if it does not, §4 installs the driver.
5. Disk, the only step that can lose data:
   - **The whole disk** (erases everything on it), only if nothing on that disk is needed;
   - **beside Windows**, into the free space left in §2.4;
   - **another disk**, choosing that disk explicitly.
   Give Kubuntu at least 120 GB: the Linux engine asks for 18 GB while it installs and keeps 13 GB, and every test run downloads
   its own.
6. User: a normal user with a password; a short computer name such as `clipper-linux`.
7. Restart when it ends and remove the USB stick.

## 4. First start: updates, the NVIDIA driver and Vulkan

Open **Konsole** (the terminal) and run, one at a time:

```sh
sudo apt update && sudo apt full-upgrade -y
```

```sh
sudo ubuntu-drivers install
```

```sh
sudo apt install -y libvulkan1 vulkan-tools openssh-server
```

Then restart. If a blue **«Perform MOK management»** screen appears on the way up (only when the driver needed its own
signature), choose **Enroll MOK → Continue → Yes**, type the password chosen during the installation (nothing shows while
typing) and **Reboot**. Skipping it leaves the driver unloaded.

After the restart, in Konsole:

```sh
nvidia-smi
```

```sh
vulkaninfo --summary | grep -i devicename
```

`nvidia-smi` must show the RTX 3080 with a driver of 570.124.06 or later, and `vulkaninfo` must list the RTX 3080.

**Sleep:** in System Settings → Power Management, on AC power, set the screen and the computer not to suspend, so a long
download or test run over SSH is not cut.

## 5. Connecting the two PCs (preferred: SSH with a key)

1. On Kubuntu, note the address and the user:

   ```sh
   hostname -I
   ```

   ```sh
   whoami
   ```

   The address is the first number, such as `192.168.1.x`. Reserving it in the router keeps it the same.
2. On the Windows PC, in PowerShell, create a key used only for this PC (press Enter at the passphrase questions):

   ```powershell
   ssh-keygen -t ed25519 -f $env:USERPROFILE\.ssh\clipper_kubuntu -C clipper-kubuntu
   ```

3. Copy its public half to Kubuntu, replacing `USER` and `ADDRESS`. The first connection asks to trust the PC (answer
   `yes`), then the Kubuntu user's password, once; `tr` drops the Windows line ends PowerShell adds:

   ```powershell
   type $env:USERPROFILE\.ssh\clipper_kubuntu.pub | ssh USER@ADDRESS "mkdir -p ~/.ssh && chmod 700 ~/.ssh && tr -d '\r' >> ~/.ssh/authorized_keys && chmod 600 ~/.ssh/authorized_keys"
   ```

4. Check it opens without a password:

   ```powershell
   ssh -i $env:USERPROFILE\.ssh\clipper_kubuntu USER@ADDRESS "uname -a"
   ```

5. Note the user and the address. From then on I copy `l1-linux.tar.gz` and my Tarkov
   videos (`.local/datasets/my-tarkov-voicelines`, 74 MB) to `~/clipper-bench/`, run `run-suite.sh` and `run-live.sh`
   as that user and bring `evidence/` back. Removing the key's line from `~/.ssh/authorized_keys` ends that access.

**Without SSH:** copy `artifacts/candidates/l1-linux.tar.gz` and the Tarkov videos with a USB stick, follow
`tools/candidate/linux/README.md` in Konsole, and bring the `evidence/` folder back the same way.

## 6. What comes next

With the PC ready, I run L1's Linux evidence (the suite, the engine's download and check, S5's chain on the
Tarkov videos) and write L0's measurement report: the engine on Linux, the RTX 3080 against the GPU floor (D62), and how
the run compares with S5's on Windows. L1 and L0 then close on that report.
