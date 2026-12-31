import 'dart:async';
import 'dart:convert';

import 'package:dio/dio.dart';
import 'package:flutter/foundation.dart';
import 'package:shop_app/core/offline/local_store.dart';
import 'package:shop_app/core/offline/outbox.dart';
import 'package:shop_app/core/session/session_manager.dart';

/// The change was kept and will be sent later.
class KeptForLater implements Exception {
  const KeptForLater();
}

/// Without a connection, reading gives the last answer that is known, and
/// changes wait in the [Outbox].
class OfflineInterceptor extends Interceptor {
  OfflineInterceptor(this._cache, this._outbox, SessionManager session) {
    // The next user must not see the data of this one.
    session.addListener(() {
      if (session.status == SessionStatus.signedOut) unawaited(_forget());
    });
  }

  final LocalStore _cache;
  final Outbox _outbox;

  @override
  Future<void> onRequest(
    RequestOptions options,
    RequestInterceptorHandler handler,
  ) async {
    if (options.extra[Outbox.extra] == true) {
      options.headers[Outbox.idHeader] ??= Outbox.newId();
      // A new change must not overtake the older ones.
      if (_outbox.waiting.isNotEmpty) await _outbox.sync();
    }
    handler.next(options);
  }

  @override
  Future<void> onResponse(
    Response<dynamic> response,
    ResponseInterceptorHandler handler,
  ) async {
    final request = response.requestOptions;
    final json = response.data;
    if (request.method == 'GET' && (json is Map || json is List)) {
      try {
        await _cache.write('${request.uri}', jsonEncode(json));
      } on Object catch (e) {
        debugPrint('Could not keep an answer: $e');
      }
    }
    handler.next(response);
    _outbox.connection(works: true);
  }

  @override
  Future<void> onError(
    DioException err,
    ErrorInterceptorHandler handler,
  ) async {
    // Only errors that show that the request never arrived.
    final noConnection =
        err.type == DioExceptionType.connectionError ||
        err.type == DioExceptionType.connectionTimeout;
    if (!noConnection) {
      handler.next(err);
      if (err.response != null) _outbox.connection(works: true);
      return;
    }
    _outbox.connection(works: false);
    final request = err.requestOptions;
    if (request.method == 'GET') {
      final known = await _read('${request.uri}');
      if (known != null) {
        handler.resolve(
          Response(requestOptions: request, statusCode: 200, data: known),
        );
        return;
      }
    } else if (request.extra[Outbox.extra] == true &&
        await _outbox.add(request)) {
      handler.next(err.copyWith(error: const KeptForLater()));
      return;
    }
    handler.next(err);
  }

  Future<Object?> _read(String key) async {
    try {
      final text = await _cache.read(key);
      return text == null ? null : jsonDecode(text);
    } on Object catch (e) {
      debugPrint('Could not read a kept answer: $e');
      return null;
    }
  }

  Future<void> _forget() async {
    try {
      await _cache.clear();
    } on Object catch (e) {
      debugPrint('Could not delete the kept answers: $e');
    }
  }
}
