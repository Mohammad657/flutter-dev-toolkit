import 'package:flutter/foundation.dart';
import 'package:flutter/services.dart';

/// The backends of the app.
enum Environment {
  dev('http://10.0.2.2:8001/'),
  prod('https://api.example.com/');

  const Environment(this.baseUrl);

  /// Keep the trailing slash.
  final String baseUrl;

  static final Environment current = choose(
    // `flutter run --flavor dev` on Android, or on other systems
    // `flutter run --dart-define=FLAVOR=dev`
    const String.fromEnvironment('FLAVOR', defaultValue: appFlavor ?? ''),
    release: kReleaseMode,
  );

  /// Without a name, a release talks to the real backend and nothing else does.
  static Environment choose(String name, {required bool release}) {
    for (final e in values) {
      if (e.name == name) return e;
    }
    if (name.isNotEmpty) throw ArgumentError.value(name, 'FLAVOR');
    return release ? prod : dev;
  }
}
