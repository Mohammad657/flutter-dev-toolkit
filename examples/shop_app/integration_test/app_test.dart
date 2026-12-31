import 'package:flutter_test/flutter_test.dart';
import 'package:integration_test/integration_test.dart';
import 'package:material_ui/material_ui.dart';
import 'package:shop_app/app/injection.dart';
import 'package:shop_app/core/config/environment.dart';
import 'package:shop_app/core/offline/local_store.dart';
import 'package:shop_app/core/offline/outbox.dart';
import 'package:shop_app/core/session/session_manager.dart';
import 'package:shop_app/main.dart' as app;

void main() {
  IntegrationTestWidgetsFlutterBinding.ensureInitialized();
  // Needs the test server, and an app without a session:
  // adb shell pm clear com.example.shop_app.dev
  testWidgets('on a real Android', (t) async {
    Future<void> see(Finder f, [String? why]) async {
      for (var i = 0; i < 150 && f.evaluate().isEmpty; i++) {
        await t.pump(const Duration(milliseconds: 100));
      }
      expect(f, findsWidgets, reason: why);
      await t.pump(const Duration(milliseconds: 400));
    }

    app.main();
    await see(find.byType(TextFormField));
    expect(
      Environment.current,
      Environment.dev,
      reason: 'the flavor chose the backend',
    );
    await t.enterText(find.byType(TextFormField).at(0), 'user@example.com');
    await t.enterText(find.byType(TextFormField).at(1), 'secret123');
    await t.tap(find.byType(FilledButton));
    await see(find.text('Products'));
    await t.tap(find.text('Products'));
    await see(find.text('Pen 1'));
    await t.tap(find.byIcon(Icons.add));
    await see(find.byType(TextFormField));
    await t.enterText(find.byType(TextFormField).at(0), 'Phone lamp');
    await t.enterText(find.byType(TextFormField).at(1), '7');
    await t.tap(find.byType(FilledButton));
    await see(find.text('Phone lamp'), 'added');
    await t.tap(find.byType(BackButton));
    await see(find.text('Support chat'));
    await t.tap(find.text('Support chat'));
    await see(find.byType(TextField));
    await t.pump(const Duration(seconds: 2));
    await t.enterText(find.byType(TextField), 'Hello');
    for (var i = 0; i < 60; i++) {
      await t.pump(const Duration(milliseconds: 100));
    }
    await t.tap(find.byIcon(Icons.send));
    await see(find.widgetWithText(ListTile, 'Hello'), 'WebSocket');
    await t.tap(find.byType(BackButton));
    await see(find.text('Products'));
    // The real store on the device.
    final again = SessionManager(getIt());
    await again.restore();
    expect(
      again.accessToken,
      isNotNull,
      reason: 'the token is in the keystore',
    );
    expect(getIt<Outbox>().waiting, isEmpty);
    expect(
      await getIt.get<LocalStore>(instanceName: answersStore).readAll(),
      isNotEmpty,
      reason: 'answers are kept',
    );
  });
}
