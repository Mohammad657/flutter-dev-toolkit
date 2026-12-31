#!/bin/sh
# Makes the .pkg installer. Usage: build.sh <folder with the programs> <file to write> <version>
# The package is not signed, so macOS asks before it opens it.
set -e
from=$1; out=$2; version=$3; here=$(cd "$(dirname "$0")" && pwd); assets=$here/../../shared/assets
work=$(mktemp -d); trap 'rm -rf "$work"' EXIT; app="$work/root/Applications/Flutter Dev Toolkit.app/Contents"
mkdir -p "$app/MacOS" "$app/Resources" "$work/root/usr/local/bin" "$work/icon.iconset"
cp -R "$from/." "$app/MacOS"; sed "s|@version@|$version|g" "$here/Info.plist" > "$app/Info.plist"
for s in 16 32 128 256; do sips -z $s $s "$assets/workspace.png" --out "$work/icon.iconset/icon_${s}x$s.png" > /dev/null; done
iconutil -c icns "$work/icon.iconset" -o "$app/Resources/icon.icns"
for p in authgen authserver androidsdk projectdoctor apicontract flutterenv workspace; do
  case $p in workspace) name=flutter-workspace;; *) name=$p;; esac; ln -s "/Applications/Flutter Dev Toolkit.app/Contents/MacOS/$p" "$work/root/usr/local/bin/$name"
done
# Otherwise the installer would put the app where an older copy lies, for example in the Downloads folder.
pkgbuild --analyze --root "$work/root" "$work/parts.plist" > /dev/null
plutil -replace 0.BundleIsRelocatable -bool NO "$work/parts.plist"
pkgbuild --root "$work/root" --component-plist "$work/parts.plist" --identifier io.github.mohammad657.flutter-dev-toolkit --version "$version" --install-location / "$out" > /dev/null
