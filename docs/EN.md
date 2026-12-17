# IsaacLAN 2.0 · Windows

[Русский](../README.md) · [Files and build](FILES.md) · [Changes](../CHANGELOG.md)

![Launcher](launcher.png)

Offline LAN co-op for Repentance+ 1.9.7.15 J374. Two players were the main test case. Slots P3 and P4 are available.

**Requires the matching 2.0 runtime and your own compatible game. Neither is included. This checkout alone cannot launch a session.** Stock Steam compatibility is unverified.

1. On each PC put Game, runtime and mods next to IsaacLAN.exe. Use a separate game copy because the launcher writes into Game.
2. Before first launch, back up your shared folder and local profiles. Copy each existing Data\PlayerN\profile to the same relative path on that PC. Missing profiles may receive a starter save.
3. Connect to the same LAN. Pick P1 as host and a different slot per guest. Use matching mods. Guests can enter the host IPv4 or leave it blank for discovery. Start with input delay 1.
4. Click Играть. Open slot 1 → Online → Public Match. P1 creates a lobby. Guests join, pick characters and press Tab.
5. F6 pauses the session. Wait through brief outages. The host can press F8 to continue without a guest. After a crash, rejoin with the same slot and press Tab. Check the next floor for re-entry. Immediate mid-room recovery is unsupported.

## Shared progress

Select the same writable share on every PC. Keep Isaac-J374-unlocks.dat. With the game closed, click Синхронизировать прогресс on P1, P2, then P1 again. For larger groups sync everyone twice. This merges slot 1 unlocks, marks, collections, bestiary and challenges. Active runs stay local. Clear the share field to play offline or before restoring a local backup via Восстановить из копии.

## Host console

Enable it on all PCs and use a common writable share. Press F10 on P1. Enter one command at a time.

| Command | Effect |
|---|---|
| ping | Check command delivery |
| give i 105 2 | Give item 105 to P2 |
| give k 3 1 | Give P1 three keys. Use b for bombs or m for coins |
| give h_r 2 1 | Heal one red heart. Use h_b for soul or h_d for black hearts. Units are half hearts |
| damage 2.5 2 | Add 2.5 damage to P2 |
| god | Toggle invulnerability for everyone |
| stage 3a | Change floor |
| restart | Restart this floor |

When reporting bugs, include the build, slot, player count and reproduction steps. Remove identifying information from logs.
