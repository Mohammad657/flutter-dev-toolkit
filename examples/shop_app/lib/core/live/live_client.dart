import 'dart:async';
import 'dart:convert';
import 'dart:io';
import 'dart:math';

import 'package:dio/dio.dart';
import 'package:flutter/foundation.dart';
import 'package:shop_app/core/error/error_mapper.dart';
import 'package:shop_app/core/error/failure.dart';
import 'package:shop_app/core/live/live_feed.dart';
import 'package:shop_app/core/network/dio_interceptor.dart';
import 'package:shop_app/core/network/token_refresher.dart';
import 'package:shop_app/core/session/session_manager.dart';

/// Opens Server-Sent Events and WebSockets with the session of the user.
class LiveClient {
  const LiveClient(this._dio, this._session, this._refresher);

  final Dio _dio;
  final SessionManager _session;
  final TokenRefresher _refresher;

  /// [read] gives null for a message that this feed does not know.
  LiveFeed<T> open<T extends Object>(
    String path, {
    required T? Function(Object? data) read,
    Map<String, Object?> query = const {},
    bool socket = false,
  }) => _Feed(this, path, query, read, socket: socket);

  /// True when there is another token than the one that was refused.
  Future<bool> _renewed(Map<String, String> sent) async {
    final token = sent[authHeader]?.substring(authPrefix.length);
    return token != null && await _refresher.refresh(token) != null;
  }

  Future<Map<String, String>> _headers() async {
    var token = _session.accessToken;
    if (token != null && _refresher.isExpired(token)) {
      token = await _refresher.refresh(token) ?? _session.accessToken;
    }
    return {if (token != null) authHeader: '$authPrefix$token'};
  }
}

class _Feed<T extends Object> implements LiveFeed<T> {
  _Feed(
    this._client,
    this._path,
    this._query,
    this._read, {
    required this.socket,
  }) {
    _messages = StreamController(onListen: () => unawaited(_run()));
  }

  final LiveClient _client;
  final String _path;
  final Map<String, Object?> _query;
  final T? Function(Object? data) _read;
  final bool socket;

  late final StreamController<LiveMessage<T>> _messages;
  final _status = ValueNotifier(LiveStatus.connecting);
  final _stop = CancelToken();
  final _closed = Completer<void>();
  WebSocket? _open;
  String? _lastId;

  @override
  Stream<LiveMessage<T>> get messages => _messages.stream;

  @override
  ValueListenable<LiveStatus> get status => _status;

  bool get _ended => _closed.isCompleted;

  @override
  bool send(Object data) {
    final open = _open;
    if (open == null || open.readyState != WebSocket.open) return false;
    open.add(data is String ? data : jsonEncode(data));
    return true;
  }

  @override
  Future<void> close() async {
    if (_ended) return;
    _closed.complete();
    _stop.cancel();
    await _open?.close();
    _status.dispose();
    // Not awaited: it ends only when somebody listened.
    unawaited(_messages.close());
  }

  void _show(LiveStatus status) {
    if (!_ended) _status.value = status;
  }

  Future<void> _run() async {
    for (var failed = 0; !_ended; failed++) {
      _show(LiveStatus.connecting);
      final since = Stopwatch()..start();
      final failure = await (socket ? _socket() : _events());
      if (_ended) return;
      if (failure != null) {
        _show(LiveStatus.ended);
        _messages.addError(failure);
        return;
      }
      // A connection that worked for a while starts again with short waits.
      if (since.elapsed > const Duration(seconds: 10)) failed = 0;
      _show(LiveStatus.waiting);
      final seconds = min(30, 1 << min(failed, 5));
      await Future.any([
        Future<void>.delayed(
          Duration(milliseconds: seconds * 1000 + Random().nextInt(500)),
        ),
        _closed.future,
      ]);
    }
  }

  /// Null when it is worth trying again.
  Failure? _final(int? status, Object? body) => switch (status) {
    401 || 403 => UnauthorizedFailure(message: serverMessage(body)),
    != null && >= 400 && < 500 && != 408 && != 429 => ServerFailure(
      statusCode: status,
      message: serverMessage(body),
    ),
    _ => null,
  };

  Future<Failure?> _socket() async {
    final headers = await _client._headers();
    try {
      final uri = Uri.parse(_client._dio.options.baseUrl).resolve(_path);
      final open = _open = await WebSocket.connect(
        '${uri.replace(scheme: uri.scheme == 'https' ? 'wss' : 'ws', queryParameters: _query.isEmpty ? null : _text(_query))}',
        headers: headers,
      ).timeout(const Duration(seconds: 15));
      if (_ended) {
        await open.close();
        return null;
      }
      // Finds a connection that is gone without a word.
      open.pingInterval = const Duration(seconds: 20);
      _show(LiveStatus.open);
      await for (final Object? text in open) {
        if (text is! String) continue;
        final json = _json(text);
        final named =
            json is Map && json.length == 2 && json.containsKey('data');
        if (named && json['event'] is String) {
          _add(json['event'] as String, json['data']);
        } else {
          _add('message', json);
        }
      }
    } on WebSocketException catch (e) {
      if (e.httpStatusCode == 401 && await _client._renewed(headers)) {
        return null;
      }
      return _final(e.httpStatusCode, null);
    } on IOException catch (e) {
      debugPrint('Live connection: $e');
    } on TimeoutException {
      debugPrint('Live connection: no answer');
    }
    return null;
  }

  static Map<String, String> _text(Map<String, Object?> query) => {
    for (final MapEntry(:key, :value) in query.entries)
      if (value != null) key: '$value',
  };

  Future<Failure?> _events() async {
    try {
      final response = await _client._dio.get<ResponseBody>(
        _path,
        queryParameters: _query,
        cancelToken: _stop,
        options: Options(
          responseType: ResponseType.stream,
          // Servers send a sign of life more often than this.
          receiveTimeout: const Duration(seconds: 60),
          headers: {'Accept': 'text/event-stream', 'Last-Event-ID': ?_lastId},
        ),
      );
      _show(LiveStatus.open);
      var name = '';
      final data = <String>[];
      final lines = response.data!.stream
          .cast<List<int>>()
          .transform(utf8.decoder)
          .transform(const LineSplitter());
      await for (final line in lines) {
        if (_ended) return null;
        if (line.isEmpty) {
          if (data.isNotEmpty) {
            _add(name.isEmpty ? 'message' : name, _json(data.join('\n')));
          }
          name = '';
          data.clear();
          continue;
        }
        final colon = line.indexOf(':');
        if (colon == 0) continue; // a sign of life
        final field = colon < 0 ? line : line.substring(0, colon);
        var value = colon < 0 ? '' : line.substring(colon + 1);
        if (value.startsWith(' ')) value = value.substring(1);
        switch (field) {
          case 'event':
            name = value;
          case 'data':
            data.add(value);
          case 'id':
            _lastId = value;
        }
      }
    } on DioException catch (e) {
      return _final(e.response?.statusCode, null);
    }
    return null;
  }

  Object? _json(String text) {
    try {
      return jsonDecode(text);
    } on FormatException {
      return text;
    }
  }

  void _add(String event, Object? data) {
    if (_ended) return;
    final value = _read(data);
    if (value != null) _messages.add(LiveMessage(event, value));
  }
}
