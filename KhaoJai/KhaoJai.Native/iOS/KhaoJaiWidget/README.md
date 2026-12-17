# KhaoJaiWidget

The medium and rectangular widgets use neutral links. Two Control Centre buttons use a typed OpenCapture intent. The Swift source is compiled into both the extension and host. In the host, a process-local notification enters the same allowlisted scene router as the URL and icon shortcuts. App Shortcuts use the same typed intent. No App Group, shared history, permission requests or automatic recording.

The separate Thai snippets widget uses the same two families. The build script runs the .NET 11 [exporter](../ExportSnippets/Program.cs) before Xcode to generate obj/Snippets.json. Xcode copies it into the extension resources. Rebuild both products after changing Core content or rotation. See [Stage 5.11](../../../Docs/Stage-5.11.md) for per-widget settings and simulator checks.

## Apple Silicon simulator

From the solution root on the Mac with the iOS workload and matching Xcode selected, set NativeLicenseFile to the path of your existing external licence file. Never put the key on the command line.

```sh
bash KhaoJai.Native/iOS/build-capture.sh iphonesimulator CODE_SIGNING_ALLOWED=NO
dotnet build KhaoJai.App -c Debug -r iossimulator-arm64 \
  -p:WidgetProductsDir="$PWD/KhaoJai.App/obj/capture-iphonesimulator"
```

The script builds the extension, host static library and App Intents metadata. On iphoneos it also extracts the signed widget entitlements into KhaoJaiWidget.entitlements so MAUI can re-sign the embedded extension with its own application identifier. Check for PlugIns/KhaoJaiWidget.appex and Metadata.appintents in the app and extension. Without WidgetProductsDir the MAUI build omits the optional Swift components. Run the script again after editing Swift.

For a signed phone use iphoneos and pass your signing settings to the script after the SDK argument. Use the capture-iphoneos directory, ios-arm64 runtime and matching team, provisioning profiles and version for both targets. Verify signatures, Siri, both controls, widget links and icon shortcuts from cold, warm, locked and unlocked states. The provisional bundle identifiers are com.khaojai.app and com.khaojai.app.widget. No profiles are included.

