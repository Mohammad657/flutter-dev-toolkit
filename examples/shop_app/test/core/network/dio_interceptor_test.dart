import 'dart:convert';
import 'dart:typed_data';

import 'package:dio/dio.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:shop_app/core/network/api_endpoints.dart';
import 'package:shop_app/core/network/dio_interceptor.dart';
import 'package:shop_app/core/network/token_refresher.dart';
import 'package:shop_app/core/session/session_manager.dart';
import 'package:shop_app/core/storage/secure_store.dart';

class _MemoryStore implements SecureStore {
  final values = <String, String>{};

  @override
  Future<String?> read(String key) async => values[key];

  @override
  Future<void> write(String key, String value) async => values[key] = value;

  @override
  Future<void> delete(String key) async => values.remove(key);
}

class _FakeAdapter implements HttpClientAdapter {
  _FakeAdapter(this.respond);

  final Future<ResponseBody> Function(RequestOptions options) respond;

  @override
  Future<ResponseBody> fetch(
    RequestOptions options,
    Stream<Uint8List>? requestStream,
    Future<void>? cancelFuture,
  ) => respond(options);

  @override
  void close({bool force = false}) {}
}

ResponseBody _json(int status, Object body) => ResponseBody.fromString(
  jsonEncode(body),
  status,
  headers: {
    Headers.contentTypeHeader: [Headers.jsonContentType],
  },
);

void main() {
  late SessionManager session;
  late Dio dio;
  late int refreshCalls;
  late Future<ResponseBody> Function(RequestOptions options) onRefresh;

  setUp(() async {
    session = SessionManager(_MemoryStore());
    await session.start(accessToken: 'old', refreshToken: 'refresh-1');

    Future<ResponseBody> respond(RequestOptions options) async {
      if (options.path == ApiEndpoints.refreshToken) {
        refreshCalls++;
        await Future<void>.delayed(const Duration(milliseconds: 10));
        return onRefresh(options);
      }
      final valid = options.headers[authHeader] == '${authPrefix}new';
      return _json(valid ? 200 : 401, {'ok': valid});
    }

    final adapter = _FakeAdapter(respond);
    refreshCalls = 0;
    onRefresh = (_) async => _json(200, {'access_token': 'new'});
    final publicDio = Dio(BaseOptions(baseUrl: 'https://example.com/'))
      ..httpClientAdapter = adapter;
    dio = Dio(BaseOptions(baseUrl: 'https://example.com/'))
      ..httpClientAdapter = adapter;
    dio.interceptors.add(
      DioInterceptor(session, TokenRefresher(publicDio, session), publicDio),
    );
  });

  test('parallel 401 responses cause one refresh', () async {
    final responses = await Future.wait([
      dio.get<dynamic>('a'),
      dio.get<dynamic>('b'),
      dio.get<dynamic>('c'),
    ]);

    expect(responses.map((r) => r.statusCode), everyElement(200));
    expect(refreshCalls, 1);
    expect(session.accessToken, 'new');
  });

  test('a rejected refresh ends the session', () async {
    onRefresh = (_) async => _json(401, {'message': 'expired'});

    await expectLater(dio.get<dynamic>('a'), throwsA(isA<DioException>()));

    expect(session.status, SessionStatus.signedOut);
    expect(session.accessToken, isNull);
  });

  test('a network error during refresh keeps the session', () async {
    onRefresh = (options) async => throw DioException.connectionError(
      requestOptions: options,
      reason: 'offline',
    );

    await expectLater(dio.get<dynamic>('a'), throwsA(isA<DioException>()));

    expect(session.status, SessionStatus.signedIn);
    expect(session.accessToken, 'old');
  });

  test('another server never gets the token', () async {
    Object? sent = 'no request';
    dio.httpClientAdapter = _FakeAdapter((options) async {
      sent = options.headers[authHeader];
      return _json(200, {});
    });

    await dio.get<dynamic>('https://other.example/a');

    expect(sent, isNull);
  });
}
