#!/bin/bash
set -eu
# Run from solution root. Supply matching signing settings to xcodebuild for device builds.
sdk=${1:-iphonesimulator}
shift || true
case "$sdk" in
  iphonesimulator) triple=arm64-apple-ios18.0-simulator ;;
  iphoneos) triple=arm64-apple-ios18.0 ;;
  *) exit 2 ;;
esac
out="$PWD/KhaoJai.App/obj/capture-$sdk"
src="$PWD/KhaoJai.Native/iOS/KhaoJaiWidget"
mkdir -p "$out" "$src/obj"
dotnet run --project KhaoJai.Native/iOS/ExportSnippets -c Release -- "$src/obj/Snippets.json"
xcodebuild -project "$src/KhaoJaiWidget.xcodeproj" -target KhaoJaiWidget -configuration Release \
  -sdk "$sdk" ARCHS=arm64 CONFIGURATION_BUILD_DIR="$out" "$@" build
share="$PWD/KhaoJai.Native/iOS/KhaoJaiShare"
xcodebuild -project "$share/KhaoJaiShare.xcodeproj" -target KhaoJaiShare -configuration Release \
  -sdk "$sdk" ARCHS=arm64 CONFIGURATION_BUILD_DIR="$out" "$@" build
if [ "$sdk" = iphoneos ]; then
  codesign -d --entitlements :- "$out/KhaoJaiShare.appex" > "$out/KhaoJaiShare.entitlements"
  plutil -lint "$out/KhaoJaiShare.entitlements"
  # MAUI re-signs the embedded extension. Preserve Xcode's expanded device entitlements.
  codesign -d --entitlements :- "$out/KhaoJaiWidget.appex" > "$out/KhaoJaiWidget.entitlements"
  plutil -lint "$out/KhaoJaiWidget.entitlements"
fi
root=$(xcrun --sdk "$sdk" --show-sdk-path)
echo '["AppIntent","OpenIntent","AppEnum","AppShortcutsProvider"]' > "$out/protocols.json"
echo "$src/KhaoJaiWidget.swift" > "$out/sources"
echo "$out/Capture.swiftconstvalues" > "$out/values"
xcrun swiftc -sdk "$root" -target "$triple" -parse-as-library -module-name KhaoJaiCapture \
  -D KHAOJAI_HOST -emit-object "$src/KhaoJaiWidget.swift" -o "$out/Capture.o" \
  -Xfrontend -const-gather-protocols-file -Xfrontend "$out/protocols.json" \
  -Xfrontend -emit-const-values-path -Xfrontend "$out/Capture.swiftconstvalues"
xcrun libtool -static -o "$out/libCapture.a" "$out/Capture.o"
xcrun appintentsmetadataprocessor --toolchain-dir "$(dirname "$(dirname "$(dirname "$(xcrun -f swiftc)")")")" --xcode-version "$(xcodebuild -version | awk '/Build version/{print $3}')" --module-name KhaoJaiCapture --sdk-root "$root" \
  --platform-family iOS --deployment-target 18.0 --bundle-identifier com.khaojai.app \
  --output "$out" --target-triple "$triple" --source-file-list "$out/sources" \
  --swift-const-vals-list "$out/values" --compile-time-extraction --deployment-aware-processing --no-app-shortcuts-localization
test -s "$out/Metadata.appintents/extract.actionsdata"
