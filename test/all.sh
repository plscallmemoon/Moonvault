#!/bin/bash
# Alle Tests: Kreuz-Sync, Blackbox, Zufallstests, C#=Java
cd "$(dirname "$0")/.."; set -o pipefail; export LANG=C.UTF-8; O=$(mktemp -d); rc=0
mcs -nologo -sdk:4.5 -codepage:utf8 -target:winexe -out:dist/Moonvault.exe -r:System.Windows.Forms.dll -r:System.Drawing.dll pc/Core.cs pc/Ui.cs || exit 1
echo "== Sync C# <-> Java"; timeout 200 bash test/run.sh || rc=1
echo "== Blackbox (gegen die fertige Moonvault.exe)"; cp dist/Moonvault.exe $O/; mcs -nologo -sdk:4.5 -r:$O/Moonvault.exe -out:$O/h.exe test/Harness.cs && timeout 600 python3 test/blackbox.py $O/h.exe || rc=1
echo "== Zufallstests"; mcs -nologo -nowarn:219 -out:$O/p.exe pc/Core.cs test/Props.cs && timeout 600 mono $O/p.exe $O/vec.bin || rc=1
echo "== C# gegen Java"; javac -nowarn -encoding utf-8 -d $O/j android/src/de/moonvault/Core.java test/Cross.java && timeout 300 java -cp $O/j Cross $O/vec.bin || rc=1
[ $rc = 0 ] && echo "ALLES BESTANDEN" || echo "FEHLER"; exit $rc
