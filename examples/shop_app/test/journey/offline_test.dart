import 'dart:io';
import 'dart:typed_data';

import 'package:dio/dio.dart';
import 'package:dio/io.dart';
import 'package:flutter_secure_storage/flutter_secure_storage.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:go_router/go_router.dart';
import 'package:material_ui/material_ui.dart';
import 'package:shop_app/app/app.dart';
import 'package:shop_app/app/injection.dart';
import 'package:shop_app/app/router.dart';
import 'package:shop_app/core/constants/app_strings.dart';
import 'package:shop_app/core/offline/local_store.dart';
import 'package:shop_app/core/offline/outbox.dart';
import 'package:shop_app/core/session/session_manager.dart';

class _Memory implements LocalStore {
  final values = <String, String>{};
  @override
  Future<String?> read(String key) async => values[key];
  @override
  Future<Map<String, String>> readAll() async => {...values};
  @override
  Future<void> write(String key, String value) async => values[key] = value;
  @override
  Future<void> delete(String key) async => values.remove(key);
  @override
  Future<void> clear() async => values.clear();
}

/// The real network, with a switch.
class _Switch implements HttpClientAdapter {
  final _real = IOHttpClientAdapter();
  bool on = true;
  @override
  Future<ResponseBody> fetch(
    RequestOptions options,
    Stream<Uint8List>? stream,
    Future<void>? cancel,
  ) => on
      ? _real.fetch(options, stream, cancel)
      : throw DioException.connectionError(
          requestOptions: options,
          reason: 'offline',
        );
  @override
  void close({bool force = false}) => _real.close(force: force);
}

const base = String.fromEnvironment('API_BASE_URL');

void main() {
  testWidgets('a person loses the connection and gets it back', (t) async {
    HttpOverrides.global = null;
    FlutterSecureStorage.setMockInitialValues({});
    await t.binding.setSurfaceSize(const Size(420, 800));
    Future<void> settle([int times = 8]) async {
      for (var i = 0; i < times; i++) {
        await t.runAsync(
          () => Future<void>.delayed(const Duration(milliseconds: 60)),
        );
        await t.pump(const Duration(milliseconds: 120));
      }
    }

    configureDependencies();
    getIt.allowReassignment = true;
    final changes = _Memory();
    getIt.registerSingleton<LocalStore>(_Memory(), instanceName: answersStore);
    getIt.registerSingleton<LocalStore>(changes, instanceName: changesStore);
    final network = _Switch();
    getIt<Dio>().httpClientAdapter = network;
    await t.runAsync(() => getIt<SessionManager>().restore());
    await t.pumpWidget(const App());
    await settle();
    await t.enterText(find.byType(TextFormField).at(0), 'user@example.com');
    await t.enterText(find.byType(TextFormField).at(1), 'secret123');
    await t.tap(find.byType(FilledButton));
    await settle(12);
    t.element(find.byType(Scaffold).last).push(Routes.getProducts);
    await settle(10);
    expect(find.text('Pen 1'), findsOneWidget);
    await t.tap(find.text('Pen 1'));
    await settle(8);
    await t.tap(find.byType(BackButton));
    await settle(6);
    await t.tap(find.byType(BackButton));
    await settle(6);

    network.on = false;
    t.element(find.byType(Scaffold).last).push(Routes.getProducts);
    await settle(10);
    expect(find.text('Pen 1'), findsOneWidget, reason: 'the list is known');
    expect(find.textContaining(AppStrings.offlineNow), findsOneWidget);
    await t.tap(find.text('Pen 1'));
    await settle(8);
    expect(find.byType(ListTile), findsWidgets, reason: 'and so is the item');
    await t.tap(find.byType(BackButton));
    await settle(6);
    await t.tap(find.byIcon(Icons.add));
    await settle(8);
    await t.enterText(find.byType(TextFormField).at(0), 'Offline lamp');
    await t.enterText(find.byType(TextFormField).at(1), '7');
    await t.tap(find.byType(FilledButton).last);
    await settle(12);
    expect(getIt<Outbox>().waiting, hasLength(1));
    expect(changes.values, hasLength(1));
    expect(
      find.textContaining('${AppStrings.changesWaiting} 1'),
      findsOneWidget,
    );
    expect(
      find.byType(TextFormField),
      findsNothing,
      reason: 'the form is closed',
    );

    network.on = true;
    await t.tap(find.text(AppStrings.sendNow));
    await settle(12);
    expect(changes.values, isEmpty);
    expect(find.textContaining(AppStrings.offlineNow), findsNothing);
    await t.enterText(find.byType(TextField), 'Offline');
    await t.pump(const Duration(milliseconds: 500));
    await settle(14);
    expect(
      find.text('Offline lamp'),
      findsOneWidget,
      reason: 'the server has it',
    );
  }, skip: base.isEmpty);
}
