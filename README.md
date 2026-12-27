# Fingerprint Approval

An Antigravity plugin for Windows. Before the AI agent runs a risky command, such as deleting files or pushing to GitHub, Windows Hello asks for your fingerprint, face or PIN.

![Windows Hello asking for a fingerprint, with the command shown in the prompt](images/windows-hello.png)

## How it works

1. The agent asks to run a command.
2. The plugin checks it against `risky-commands.txt`.
3. If it matches, Windows Hello shows the command and asks for you. A command that is too long for that prompt opens in its own window first, so you can read all of it.
4. If you approve, it runs. If you cancel, close the prompt or don't answer within 90 seconds, it's blocked.

This is the window for long commands:

![The window for long commands, with Block and Continue buttons](images/approval-window.png)

Other commands go through Antigravity's normal checks.

## Install

You need Windows 11, [Windows Hello](https://support.microsoft.com/windows/configure-windows-hello-dae28983-8242-bb2a-d3d1-87c9d265a5f0) and Git. Run this in PowerShell:

```powershell
git clone https://github.com/olorunfemidavis/FingerprintApproval "$HOME\.gemini\config\plugins\fingerprint-approval"
```

Then restart Antigravity. To remove the plugin, delete that folder.

To see the prompt without Antigravity, run `try-it.ps1`. It uses a pretend command, so nothing is deleted.

## Choose what is risky

Edit `risky-commands.txt`. Each line is a regular expression.

## Limits

- It checks terminal commands only. It doesn't check file edits or other tools.
- It looks at the command's text. A script with a harmless name can still do something risky.
- Antigravity lets a command run if a hook can't start or times out. The program blocks when something goes wrong inside it, but it can't help if it's missing or removed.
- The short prompt shows the command, but not the folder it runs in.
- Use it as an extra check, not as your only protection.

## It only asks for a PIN

Windows chooses between face, fingerprint and PIN. If it keeps asking for your PIN, lock your PC with **Windows + L**, sign in with your PIN, then try again.

## Build and test

You need the .NET SDK.

```powershell
.\build.ps1
.\tests\run-tests.ps1
```
