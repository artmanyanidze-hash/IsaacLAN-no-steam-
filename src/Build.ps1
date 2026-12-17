$ErrorActionPreference='Stop'
$cc="$env:WINDIR\Microsoft.NET\Framework\v4.0.30319\csc.exe"
$flags='/nologo /target:winexe /platform:x86 /reference:System.Windows.Forms.dll /reference:System.Drawing.dll /resource:save-crc-table.json,crc.json /resource:Starter.dat,Starter.dat /resource:Noir.png,Noir.png /resource:Intro.wav,Intro.wav /resource:Reconnect.lua,Reconnect.lua CoopLauncher.cs CoopUi.cs CoopSave.cs Release.cs Design.cs ReturnTest.cs Progress.cs Extras.cs ConsoleBridge.cs /resource:Commands.lua,Commands.lua'.Split(' ')
& $cc /out:..\IsaacLAN.exe @flags
if($LASTEXITCODE){throw "Build failed"}
