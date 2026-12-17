#!/bin/sh
# Baut die APK auf Ubuntu/Debian: apt install android-sdk-platform-23 aapt dalvik-exchange zipalign apksigner openjdk-17-jdk-headless
set -e
cd "$(dirname "$0")"
JAR=/usr/lib/android-sdk/platforms/android-23/android.jar
OUT=$(mktemp -d); mkdir -p $OUT/classes ../dist
javac -nowarn -encoding utf-8 -source 8 -target 8 -bootclasspath $JAR -d $OUT/classes src/de/moonvault/*.java
dalvik-exchange --dex --output=$OUT/classes.dex $OUT/classes
aapt package -f -M AndroidManifest.xml -S res -I $JAR --min-sdk-version 23 --target-sdk-version 33 -F $OUT/u.apk
(cd $OUT && aapt add u.apk classes.dex >/dev/null)
zipalign -f 4 $OUT/u.apk $OUT/a.apk
# Eigener Signierschlüssel. Wird beim ersten Mal erzeugt, gut aufheben und nie hochladen.
KEY=${KEYSTORE:-../moonvault.keystore}
: "${KEYSTORE_PASS:?Bitte zuerst ein eigenes Passwort setzen: export KEYSTORE_PASS=...}"
export KEYSTORE_PASS
[ -f "$KEY" ] || keytool -genkeypair -keystore "$KEY" -storepass:env KEYSTORE_PASS -alias moonvault -keyalg RSA -keysize 3072 -validity 10000 -dname CN=Moonvault
apksigner sign --ks "$KEY" --ks-pass env:KEYSTORE_PASS --out ../dist/Moonvault.apk $OUT/a.apk
rm -f ../dist/Moonvault.apk.idsig
apksigner verify --verbose ../dist/Moonvault.apk | head -4
