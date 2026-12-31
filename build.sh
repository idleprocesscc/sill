#!/bin/bash
# Build Sill.app into dist/. Needs Xcode command line tools and Node (for esbuild).
set -e
cd "$(dirname "$0")"
rm -rf dist && mkdir -p dist/tmp
npx --yes esbuild web/pet.js --bundle --format=iife --minify --charset=utf8 --alias:three=./web/three.module.min.js --outfile=dist/tmp/out.js --log-level=warning
python3 - <<'E'
js = open('dist/tmp/out.js').read().replace('</script', '<\\/script')
open('dist/tmp/index.html', 'w').write(open('web/index.src.html').read().replace('/*JS*/', js))
E
for a in arm64 x86_64; do swiftc -O -target $a-apple-macos13.0 app/*.swift -o dist/tmp/Sill-$a; done
A=dist/Sill.app
mkdir -p $A/Contents/MacOS $A/Contents/Resources
lipo -create dist/tmp/Sill-arm64 dist/tmp/Sill-x86_64 -output $A/Contents/MacOS/Sill
cp dist/tmp/index.html web/words.json web/stations.json $A/Contents/Resources/
cp -R web/thumbs $A/Contents/Resources/
cat > $A/Contents/Info.plist <<'E'
<?xml version="1.0" encoding="UTF-8"?>
<plist version="1.0"><dict>
<key>CFBundleExecutable</key><string>Sill</string>
<key>NSAppleEventsUsageDescription</key><string>To answer an agent's permission prompt for you, Sill first finds that terminal tab and checks the prompt is still there.</string>
<key>CFBundleIdentifier</key><string>app.sill.desktop</string>
<key>CFBundleName</key><string>Sill</string>
<key>CFBundlePackageType</key><string>APPL</string>
<key>CFBundleShortVersionString</key><string>0.1.33</string>
<key>CFBundleVersion</key><string>29</string>
<key>LSMinimumSystemVersion</key><string>13.0</string>
<key>LSUIElement</key><true/>
<key>NSHighResolutionCapable</key><true/>
<key>NSAppTransportSecurity</key><dict><key>NSAllowsArbitraryLoadsForMedia</key><true/><key>NSAllowsArbitraryLoadsInMedia</key><true/></dict>
</dict></plist>
E
# A fixed identity keeps the Accessibility grant across updates; without one it falls back to ad-hoc.
codesign -s "${SILL_SIGN:--}" ${SILL_KEYCHAIN:+--keychain "$SILL_KEYCHAIN"} -f -o runtime $A
rm -rf dist/tmp
ditto -c -k --keepParent $A dist/Sill.zip
