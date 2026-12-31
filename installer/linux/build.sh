#!/bin/sh
# Makes the .deb package. Usage: build.sh <folder with the programs> <file to write> <version>
set -e
from=$1; out=$2; version=$3; here=$(cd "$(dirname "$0")" && pwd); assets=$here/../../shared/assets
root=$(mktemp -d); trap 'rm -rf "$root"' EXIT; app=$root/opt/flutter-dev-toolkit
mkdir -p "$app" "$root/DEBIAN" "$root/usr/bin" "$root/usr/share/applications" "$root/usr/share/icons/hicolor/256x256/apps"
cp -R "$from/." "$app"; find "$app" -type d -exec chmod 755 {} +; find "$app" -type f -exec chmod 644 {} +
entry() { # program, name, comment, icon
  chmod 755 "$app/$1"
  sed "s|@program@|$1|g; s|@name@|$2|; s|@comment@|$3|; s|@icon@|flutter-dev-toolkit-$4|" "$here/app.desktop" > "$root/usr/share/applications/flutter-dev-toolkit-$4.desktop"
  cp "$assets/$4.png" "$root/usr/share/icons/hicolor/256x256/apps/flutter-dev-toolkit-$4.png"
}
entry WorkspaceApp 'Flutter Dev Toolkit' 'From an API contract to a tested Flutter app' workspace
entry AuthGeneratorApp 'Flutter Auth Generator' 'Makes Flutter projects with sign-in, and adds features' auth
entry AuthServersApp 'Auth Test Servers' 'Local servers for every kind of sign-in' server
entry AndroidSdkApp 'Flutter Environment Manager' 'Flutter, Android SDK, JDK, devices and disk space' sdk
entry ProjectDoctorApp 'Project Doctor' 'Compares a Flutter project with this computer' doctor
for p in authgen authserver androidsdk projectdoctor apicontract flutterenv workspace; do
  chmod 755 "$app/$p"; case $p in workspace) name=flutter-workspace;; *) name=$p;; esac; ln -s "/opt/flutter-dev-toolkit/$p" "$root/usr/bin/$name"
done
[ ! -f "$app/createdump" ] || chmod 755 "$app/createdump"
size=$(du -sk "$app" | cut -f1); arch=$(dpkg --print-architecture)
sed "s|@version@|$version|; s|@size@|$size|; s|@arch@|$arch|" "$here/control" > "$root/DEBIAN/control"
dpkg-deb --root-owner-group -Zxz --build "$root" "$out" > /dev/null
