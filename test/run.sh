set -e
cd "$(dirname "$0")/.."; O=$(mktemp -d)
mcs -nologo -out:$O/server.exe pc/Core.cs test/Server.cs
javac -encoding utf-8 -d $O/j android/src/de/moonvault/Core.java test/Client.java
mono $O/server.exe $O/pc & S=$!
java -cp $O/j Client $O/phone $O/pc
wait $S
diff $O/pc/pc.txt $O/phone/handy.txt && echo "OK   PC und Handy sind identisch (gleiche IDs und Hashes)"
