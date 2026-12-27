# Fingerprint Approval

An Antigravity plugin for Windows. Before the AI agent runs a risky command, such as deleting files or pushing to GitHub, Windows Hello asks for your fingerprint, face or PIN.

![The window for long commands, with Block and Continue buttons](images/approval-window.png)

## How it works

1. The agent asks to run a command.
2. The plugin checks it against `risky-commands.txt`.
3. If it matches, Windows Hello shows the command and asks for you. A command that is too long for that prompt opens in its own window first, so you can read all of it.
4. If you approve, it runs. If you cancel, close the prompt or don't answer within 90 seconds, it's blocked.

Other commands go through Antigravity's normal checks.

## Install

You need Windows 11 with Windows Hello set up. Copy this folder to:

```
%USERPROFILE%\.gemini\config\plugins\fingerprint-approval
```

Then restart Antigravity.

## Choose what is risky

Edit `risky-commands.txt`. Each line is a regular expression.

## Limits

- It checks terminal commands only. It doesn't check file edits or other tools.
- It looks at the command's text. A script with a harmless name can still do something risky.
- Antigravity lets a command run if a hook can't start or times out. The program blocks when something goes wrong inside it, but it can't help if it's missing or removed.
- Use it as an extra check, not as your only protection.

## Build and test

You need the .NET SDK.

```powershell
.\build.ps1
.\tests\run-tests.ps1
```
