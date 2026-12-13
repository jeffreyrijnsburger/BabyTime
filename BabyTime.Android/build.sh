#!/usr/bin/env bash
set -euo pipefail

project=$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)
build="$project/build"
: "${ANDROID_JAR:?Set ANDROID_JAR to the Android 36 platform android.jar}"
: "${R8_JAR:?Set R8_JAR to a recent D8/R8 jar}"
: "${JAVA_HOME:?Set JAVA_HOME to JDK 17}"
aapt2=${AAPT2:-aapt2}
zipalign=${ZIPALIGN:-zipalign}
mkdir -p "$build"/{classes,generated,dex}

"$aapt2" compile --dir "$project/src/main/res" -o "$build/resources.zip"
"$aapt2" link -I "$ANDROID_JAR" --manifest "$project/src/main/AndroidManifest.xml" \
    --java "$build/generated" -o "$build/resources.apk" "$build/resources.zip"

find "$project/src/main/java" "$build/generated" -type f -name '*.java' -print0 > "$build/sources.list"
mapfile -d '' -t sources < "$build/sources.list"
"$JAVA_HOME/bin/javac" --release 11 -classpath "$ANDROID_JAR" -d "$build/classes" "${sources[@]}"
find "$build/classes" -type f -name '*.class' -print0 > "$build/classes.list"
mapfile -d '' -t classes < "$build/classes.list"
"$JAVA_HOME/bin/java" -XX:ActiveProcessorCount=2 -Xmx512m -cp "$R8_JAR" com.android.tools.r8.D8 \
    --release --min-api 30 --lib "$ANDROID_JAR" --output "$build/dex" "${classes[@]}"
cp "$build/resources.apk" "$build/unaligned.apk"
zip -q -j "$build/unaligned.apk" "$build/dex/classes.dex"
"$zipalign" -f -p 4 "$build/unaligned.apk" "$build/BabyTime-unsigned.apk"
