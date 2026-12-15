set -e
B=sdk/android-15
J=sdk/android-35/android.jar
mkdir -p classes dex
java -jar sdk/ecj*.jar -1.8 -encoding UTF-8 -classpath $J -d classes Lumi/*.java
$B/d8 --lib $J --min-api 26 --output dex classes/app/lumifairy/pet/*.class
$B/aapt2 compile --dir Lumi/res -o res.zip
$B/aapt2 link -I $J --manifest Lumi/AndroidManifest.xml -A Lumi/assets -o base.apk res.zip
(cd dex && zip -q ../base.apk classes.dex)
$B/zipalign -f 4 base.apk aligned.apk
test -f signing.jks || keytool -genkeypair -keystore signing.jks -storepass "$PASS" -keyalg RSA -keysize 3072 -validity 10000 -alias lumi -dname CN=Lumi
$B/apksigner sign --ks signing.jks --ks-pass env:PASS --out Lumi-Android.apk aligned.apk
$B/apksigner verify -v Lumi-Android.apk
$B/aapt dump badging Lumi-Android.apk|head
