import 'dart:convert';
import 'dart:io';

import 'package:flutter_secure_storage/flutter_secure_storage.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:go_router/go_router.dart';
import 'package:material_ui/material_ui.dart';
import 'package:shop_app/app/app.dart';
import 'package:shop_app/app/injection.dart';
import 'package:shop_app/app/router.dart';
import 'package:shop_app/core/error/result.dart';
import 'package:shop_app/core/files/app_file.dart';
import 'package:shop_app/features/orders/domain/entities/download_invoice_params.dart';
import 'package:shop_app/features/orders/domain/usecases/download_invoice.dart';
import 'package:shop_app/features/products/domain/entities/create_photo_params.dart';
import 'package:shop_app/features/products/domain/usecases/create_photo.dart';
import 'package:shop_app/core/session/session_manager.dart';

const base = String.fromEnvironment('API_BASE_URL');
void main() {
  testWidgets('a person uses the shop', (t) async {
    HttpOverrides.global = null;
    FlutterSecureStorage.setMockInitialValues({});
    await t.binding.setSurfaceSize(const Size(420, 800));
    // Real requests need real time.
    Future<void> settle([int times = 6]) async {
      for (var i = 0; i < times; i++) {
        await t.runAsync(
          () => Future<void>.delayed(const Duration(milliseconds: 60)),
        );
        await t.pump(const Duration(milliseconds: 120));
      }
    }

    Future<Object?> api(
      String method,
      String path, [
      Object? body,
      String? token,
    ]) async => t.runAsync(() async {
      final c = HttpClient();
      final r = await c.openUrl(method, Uri.parse('$base$path'));
      if (token != null) r.headers.set('Authorization', 'Bearer $token');
      if (body != null) {
        r.headers.contentType = ContentType.json;
        r.write(jsonEncode(body));
      }
      final a = await r.close();
      final s = await utf8.decodeStream(a);
      return s.isEmpty ? null : jsonDecode(s);
    });
    configureDependencies();
    await t.runAsync(() => getIt<SessionManager>().restore());
    await t.pumpWidget(const App());
    await settle();
    await t.enterText(find.byType(TextFormField).at(0), 'user@example.com');
    await t.enterText(find.byType(TextFormField).at(1), 'secret123');
    await t.tap(find.byType(FilledButton));
    await settle(10);
    final token = getIt<SessionManager>().accessToken;
    expect(token, isNotNull, reason: 'signed in');
    for (var i = 1; i <= 45; i++) {
      await api('POST', 'products', {
        'title': 'Item ${i.toString().padLeft(2, '0')}',
        'price': i,
        'in_stock': true,
      }, token);
    }

    final context = t.element(find.byType(Scaffold).last);
    context.push(Routes.getProducts);
    await settle(8);
    expect(find.text('Pen 1'), findsOneWidget);
    final list = find.byType(ListView);
    for (var i = 0; i < 40 && find.text('Item 45').evaluate().isEmpty; i++) {
      await t.drag(list, const Offset(0, -500));
      await settle(4);
    }
    expect(
      find.text('Item 45'),
      findsOneWidget,
      reason: 'all pages were loaded',
    );

    await t.enterText(find.byType(TextField), 'Item 3');
    await t.pump(const Duration(milliseconds: 500));
    await settle(8);
    expect(find.text('Item 30'), findsOneWidget);
    expect(find.text('Item 45'), findsNothing);
    await t.enterText(find.byType(TextField), '');
    await t.pump(const Duration(milliseconds: 500));
    await settle(8);
    await t.tap(find.byIcon(Icons.filter_list));
    await settle(6);
    await t.tap(find.byType(DropdownButtonFormField<String?>));
    await settle(6);
    await t.tap(find.text('-price').last);
    await settle(6);
    await t.enterText(find.byType(TextFormField).last, '40');
    await t.tap(find.byType(FilledButton));
    await settle(10);
    expect(find.text('Item 45'), findsOneWidget, reason: 'sorted');
    expect(find.text('Item 39'), findsNothing);

    await t.tap(find.byIcon(Icons.add));
    await settle(8);
    await t.enterText(find.byType(TextFormField).at(0), 'Lamp');
    await t.enterText(find.byType(TextFormField).at(1), '99.5');
    await t.tap(find.byType(FilledButton));
    await settle(12);
    expect(
      find.text('Lamp'),
      findsOneWidget,
      reason: 'the list shows the new item',
    );

    await t.tap(find.text('Lamp'));
    await settle(8);
    expect(find.text('99.5'), findsOneWidget);
    await t.tap(find.byIcon(Icons.edit));
    await settle(8);
    expect(
      find.widgetWithText(TextFormField, 'Lamp'),
      findsOneWidget,
      reason: 'the form starts with the item',
    );
    await t.enterText(find.byType(TextFormField).at(0), 'Desk lamp');
    await t.tap(find.byType(FilledButton));
    await settle(12);
    expect(
      find.text('Desk lamp'),
      findsOneWidget,
      reason: 'the details are new',
    );
    await t.tap(find.byType(BackButton));
    await settle(12);
    expect(find.text('Desk lamp'), findsOneWidget, reason: 'the list is new');
    expect(find.text('Lamp'), findsNothing);
    await t.tap(find.text('Desk lamp'));
    await settle(8);
    await t.tap(find.byIcon(Icons.delete));
    await settle(6);
    await t.tap(
      find.descendant(
        of: find.byType(AlertDialog),
        matching: find.byType(FilledButton),
      ),
    );
    await settle(12);
    expect(find.text('Item 45'), findsOneWidget);
    expect(find.text('Desk lamp'), findsNothing, reason: 'deleted');

    await t.tap(find.byType(BackButton));
    await settle(6);
    t.element(find.byType(Scaffold).last).push(Routes.getOrders);
    await settle(8);
    await t.tap(find.byIcon(Icons.add));
    await settle(6);
    await t.enterText(find.byType(TextFormField).at(0), 'Huda');
    await t.tap(find.byType(FilledButton));
    await settle(12);
    expect(
      find.text('Huda'),
      findsOneWidget,
      reason: 'an order without the optional note',
    );

    await t.tap(find.byType(BackButton));
    await settle(6);
    t.element(find.byType(Scaffold).last).push(Routes.watchOrderEvents);
    await settle(25);
    expect(
      find.text("Sara"),
      findsOneWidget,
      reason: "an event became an order",
    );
    expect(find.byType(LinearProgressIndicator), findsNothing);
    await t.tap(find.byType(BackButton));
    await settle(6);
    t.element(find.byType(Scaffold).last).push(Routes.watchChat);
    await settle(12);
    await t.enterText(find.byType(TextField), "Hello all");
    await t.tap(find.byIcon(Icons.send));
    await settle(10);
    expect(
      find.widgetWithText(ListTile, "Hello all"),
      findsOneWidget,
      reason: "the server sends it to everybody",
    );
    await t.tap(find.byType(BackButton));
    await settle(8);

    final steps = <double>[];
    final sent = await t.runAsync(
      () => getIt<CreatePhoto>()(
        CreatePhotoParams(
          id: "1",
          photo: AppFile.bytes("me.png", List.filled(3000000, 7)),
          caption: "x",
        ),
        onProgress: (done, total) => steps.add(done / total),
      ),
    );
    expect(sent, isA<Ok<Object?>>());
    expect(steps.last, 1.0);
    expect(steps.length, greaterThan(2), reason: "progress comes in steps");
    final folder = Directory.systemTemp.createTempSync("inv");
    final got = await t.runAsync(
      () => getIt<DownloadInvoice>()(
        const DownloadInvoiceParams(id: "1"),
        folder: folder.path,
      ),
    );
    expect(File((got! as Ok<String>).value).existsSync(), isTrue);
    folder.deleteSync(recursive: true);
  }, skip: base.isEmpty);
}
