# Components · Состав

IsaacLAN.exe is the original 2.0 launcher. The console and return Lua scripts are embedded. LAN Personal Treasure lives under mods. Starter.dat is the bundled starter profile. No campaign folders are included.

## Required external files

- Game\isaac-ng.exe and its game files, Windows J374.
- runtime\LabLaunch.exe, winmm.dll, winmm-mods.dll and their adjacent .sha256 files.
- runtime\steam_api.dll from the matching customized runtime. A stock upstream DLL is not interchangeable. This repository does not distribute that runtime or provide a standalone installer.

## Build the launcher

From src run .\Build.ps1 in Windows PowerShell with the .NET Framework 4 compiler installed. This writes IsaacLAN.exe in the parent folder. Rebuilding the launcher does not build the external runtime.

## Credits

Independent fan project. The Binding of Isaac belongs to its respective owners. No affiliation or endorsement.

- [Isaac LAN by BMingSY](https://github.com/BMingSY/isaac-lan) · [terms](https://github.com/BMingSY/isaac-lan/blob/main/LICENSE). Required Notice: Copyright (c) 2026 Isaac LAN contributors
- [steamemu](https://github.com/partyessenist/steamemu) · upstream of the external network module.
- [External Item Descriptions](https://github.com/wofsauge/External-Item-Descriptions) · optional, installed separately.

## SHA-256 · original 2.0 files

- IsaacLAN.exe  6D4500D32C9D3912DB15F05F047C771796DE2D99795704C389CB3ED09B5262D0
- isaac-ng.exe  FEF87FC813AC4A6938BF61995AF63226ACEBDEBC2D5116F2B114EE3645275A87
- LabLaunch.exe  1D9803D7E45B9452B65E821AEFA99E3425D824F2D636D0E6C2A9E0C13D221518
- LabLaunch.exe.sha256  C973288A4219FDC73C68C61B9FC40C1F1A56C40727CE000F4BCB9852244E5124
- steam_api.dll  E7C7BB6B40083D98F8097C9E5F3D4C37BE82EDA28864BA24D79D9B41D2AF1B22
- winmm-mods.dll  32DF2A17C0B16F52BB9085C3E2AE1D7DA110382F475BA49A380296AB42F04CAA
- winmm-mods.dll.sha256  6919CC1E98EDA6AEE3BA831B83524CC00A5B752F00D4F0CA3152222317041C0C
- winmm.dll  6FDC65B32E4266A15B2F4773E610FD7335959C8AE6CB5ECE43FC8221F6B5F185
- winmm.dll.sha256  F9B7F697348FA308F618092976BA04D2439E8AD0840755C4D843EFE7387B2975
