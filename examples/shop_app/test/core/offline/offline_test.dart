import 'dart:convert';
import 'dart:typed_data';

import 'package:dio/dio.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:shop_app/core/error/error_mapper.dart';
import 'package:shop_app/core/error/failure.dart';
import 'package:shop_app/core/offline/local_store.dart';
import 'package:shop_app/core/offline/offline_interceptor.dart';
import 'package:shop_app/core/offline/outbox.dart';
import 'package:shop_app/core/session/session_manager.dart';
import 'package:shop_app/core/storage/secure_store.dart';

class _Secure implements SecureStore {
  @override
  Future<String?> read(String key) async => null;

  @override
  Future<void> write(String key, String value) async {}

  @override
  Future<void> delete(String key) async {}
}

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

class _Server implements HttpClientAdapter {
  bool reachable = true;
  int status = 200;
  final got = <RequestOptions>[];

  @override
  Future<ResponseBody> fetch(
    RequestOptions options,
    Stream<Uint8List>? requestStream,
    Future<void>? cancelFuture,
  ) async {
    if (!reachable) {
      throw DioException.connectionError(
        requestOptions: options,
        reason: 'offline',
      );
    }
    got.add(options);
    return ResponseBody.fromString(
      jsonEncode({'message': 'hello'}),
      status,
      headers: {
        Headers.contentTypeHeader: [Headers.jsonContentType],
      },
    );
  }

  @override
  void close({bool force = false}) {}
}

void main() {
  late SessionManager session;
  late _Memory cache;
  late _Memory kept;
  late _Server server;
  late Outbox outbox;
  late Dio dio;

  /// What a start of the app does.
  void open() {
    outbox = Outbox(kept, session, () => dio);
    dio = Dio(BaseOptions(baseUrl: 'https://example.com/'))
      ..httpClientAdapter = server
      ..interceptors.add(OfflineInterceptor(cache, outbox, session));
  }

  Future<Failure> change(Object data) async {
    try {
      await dio.post<dynamic>(
        'notes',
        data: data,
        options: Options(extra: {Outbox.extra: true}),
      );
    } on DioException catch (e) {
      return mapDioException(e);
    }
    fail('The change was sent');
  }

  setUp(() async {
    session = SessionManager(_Secure());
    await session.start(accessToken: 'a', userJson: '{"id":1}');
    cache = _Memory();
    kept = _Memory();
    server = _Server();
    open();
  });

  test('reading without a connection gives the last answer', () async {
    await dio.get<dynamic>('notes');
    server.reachable = false;

    final response = await dio.get<dynamic>('notes');

    expect(response.data, {'message': 'hello'});
    expect(outbox.offline, isTrue);
    await expectLater(dio.get<dynamic>('other'), throwsA(isA<DioException>()));
  });

  test('changes wait and are sent once, in their order', () async {
    server.reachable = false;
    expect(await change({'n': 1}), isA<KeptOffline>());
    expect(await change({'n': 2}), isA<KeptOffline>());
    open();
    server.reachable = true;
    await outbox.sync();

    expect(server.got.map((r) => r.data), [
      {'n': 1},
      {'n': 2},
    ]);
    expect(
      server.got.map((r) => r.headers[Outbox.idHeader]).toSet(),
      hasLength(2),
    );
    expect(kept.values, isEmpty);
  });

  test('a refused change stays until the user has seen it', () async {
    server.reachable = false;
    await change({'n': 1});
    server
      ..reachable = true
      ..status = 422;
    await outbox.sync();
    await outbox.sync();

    expect(server.got, hasLength(1));
    expect(outbox.refused.single.error, 'hello');
    await outbox.discard(outbox.refused.single);
    expect(kept.values, isEmpty);
  });

  test('a server with trouble gets the change later', () async {
    server.reachable = false;
    await change({'n': 1});
    server
      ..reachable = true
      ..status = 503;
    await outbox.sync();

    expect(outbox.waiting, hasLength(1));
  });

  test('another user sees no old data and sends no old change', () async {
    await dio.get<dynamic>('notes');
    server.reachable = false;
    await change({'n': 1});
    await session.end();
    await Future<void>.delayed(Duration.zero);
    expect(cache.values, isEmpty);

    server
      ..reachable = true
      ..got.clear();
    await session.start(accessToken: 'b', userJson: '{"id":2}');
    await Future<void>.delayed(Duration.zero);
    await outbox.sync();

    expect(server.got, isEmpty);
    expect(kept.values, isEmpty);
  });
}
