import 'dart:convert';
import 'dart:io';

import 'package:dio/dio.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:shop_app/core/error/failure.dart';
import 'package:shop_app/core/live/live_client.dart';
import 'package:shop_app/core/live/live_feed.dart';
import 'package:shop_app/core/network/dio_interceptor.dart';
import 'package:shop_app/core/network/token_refresher.dart';
import 'package:shop_app/core/session/session_manager.dart';
import 'package:shop_app/core/storage/secure_store.dart';

class _NoStore implements SecureStore {
  @override
  Future<String?> read(String key) async => null;

  @override
  Future<void> write(String key, String value) async {}

  @override
  Future<void> delete(String key) async {}
}

void main() {
  late HttpServer server;
  late LiveClient client;
  late void Function(HttpRequest request) answer;
  final got = <HttpRequest>[];

  setUp(() async {
    got.clear();
    server = await HttpServer.bind(InternetAddress.loopbackIPv4, 0);
    server.listen((request) {
      got.add(request);
      answer(request);
    });
    final session = SessionManager(_NoStore());
    await session.start(accessToken: 'token-1');
    final dio = Dio(BaseOptions(baseUrl: 'http://127.0.0.1:${server.port}/'));
    client = LiveClient(dio, session, TokenRefresher(dio, session));
  });
  tearDown(() => server.close(force: true));

  test('reads events, and goes on after the last one', () async {
    answer = (request) async {
      request.response
        ..headers.contentType = ContentType('text', 'event-stream')
        ..write(': hello\n\n')
        ..write(
          'id: ${got.length}\nevent: order\ndata: {"n":${got.length}}\n\n',
        );
      await request.response.close();
    };
    final feed = client.open<Object>('events', read: (data) => data);

    final two = await feed.messages.take(2).toList();
    await feed.close();

    expect(two.map((m) => m.event), ['order', 'order']);
    expect(two.map((m) => m.data), [
      {'n': 1},
      {'n': 2},
    ]);
    expect(got.last.headers.value('last-event-id'), '1');
  });

  test('a WebSocket sends the token and speaks both ways', () async {
    answer = (request) async {
      final socket = await WebSocketTransformer.upgrade(request);
      socket.listen((Object? text) {
        socket.add(jsonEncode({'event': 'echo', 'data': text}));
      });
    };
    final feed = client.open<Object>(
      'chat',
      read: (data) => data,
      socket: true,
    );
    final first = feed.messages.first;
    while (feed.status.value != LiveStatus.open) {
      await Future<void>.delayed(const Duration(milliseconds: 5));
    }

    expect(feed.send('hi'), isTrue);
    final message = await first;
    await feed.close();

    expect(message.event, 'echo');
    expect(message.data, 'hi');
    expect(got.single.headers.value(authHeader), '${authPrefix}token-1');
  });

  test('does not ask again when the server says no', () async {
    answer = (request) async {
      request.response.statusCode = 403;
      await request.response.close();
    };
    for (final socket in [true, false]) {
      got.clear();
      final feed = client.open<Object>(
        'events',
        read: (data) => data,
        socket: socket,
      );

      await expectLater(feed.messages, emitsError(isA<Failure>()));
      expect(got, hasLength(1));
      await feed.close();
    }
  });
}
