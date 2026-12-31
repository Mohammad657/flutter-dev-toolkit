import 'dart:async';
import 'dart:convert';
import 'dart:math';

import 'package:dio/dio.dart';
import 'package:flutter/foundation.dart';
import 'package:shop_app/core/error/error_mapper.dart';
import 'package:shop_app/core/offline/local_store.dart';
import 'package:shop_app/core/session/session_manager.dart';

/// A change that waits until there is a connection.
class PendingChange {
  const PendingChange({
    required this.id,
    required this.owner,
    required this.method,
    required this.url,
    required this.data,
    required this.contentType,
    this.error,
  });

  factory PendingChange.fromJson(Map<String, dynamic> json) => PendingChange(
    id: json['id'] as String,
    owner: json['owner'] as String,
    method: json['method'] as String,
    url: json['url'] as String,
    data: json['data'],
    contentType: json['contentType'] as String?,
    error: json['error'] as String?,
  );

  /// Later changes have a greater id.
  final String id;

  /// The user who made the change. Nobody else sends it.
  final String owner;
  final String method;
  final String url;
  final Object? data;
  final String? contentType;

  /// Why the server refused it. Such a change is not sent again by itself.
  final String? error;

  Map<String, dynamic> toJson() => {
    'id': id,
    'owner': owner,
    'method': method,
    'url': url,
    'data': data,
    'contentType': contentType,
    'error': error,
  };

  PendingChange refused(String reason) => PendingChange(
    id: id,
    owner: owner,
    method: method,
    url: url,
    data: data,
    contentType: contentType,
    error: reason,
  );
}

/// Keeps the changes that could not be sent, and sends them in their order.
class Outbox extends ChangeNotifier {
  Outbox(this._store, this._session, this._dio) {
    _session.addListener(_onSession);
    unawaited(_load());
  }

  /// Requests with this header may come twice. A backend that knows the header
  /// carries them out once.
  static const idHeader = 'Idempotency-Key';

  /// Marks requests that may wait in the outbox.
  static const extra = 'offline';

  final LocalStore _store;
  final SessionManager _session;

  /// A function, because the client itself needs the outbox.
  final Dio Function() _dio;

  List<PendingChange> _changes = [];
  Future<void>? _loading;
  Future<void>? _sending;
  bool _offline = false;

  List<PendingChange> get waiting => [
    for (final change in _changes)
      if (change.error == null) change,
  ];
  List<PendingChange> get refused => [
    for (final change in _changes)
      if (change.error != null) change,
  ];

  /// The last request found no connection.
  bool get offline => _offline;

  String get _owner => _session.userJson ?? '';

  static String newId() {
    final time = DateTime.now().microsecondsSinceEpoch.toRadixString(16);
    final random = Random.secure().nextInt(1 << 32).toRadixString(16);
    return '${time.padLeft(14, '0')}-${random.padLeft(8, '0')}';
  }

  /// True when the change is safe on the device.
  Future<bool> add(RequestOptions request) async {
    // A file cannot be kept here.
    if (request.data is FormData) return false;
    final change = PendingChange(
      id: '${request.headers[idHeader] ?? newId()}',
      owner: _owner,
      method: request.method,
      url: '${request.uri}',
      data: request.data,
      contentType: request.contentType,
    );
    try {
      await _load();
      await _store.write(change.id, jsonEncode(change));
    } on Object catch (e) {
      debugPrint('Could not keep a change: $e');
      return false;
    }
    _changes = [..._changes, change];
    notifyListeners();
    return true;
  }

  /// Every answer of the server also shows whether there is a connection.
  void connection({required bool works}) {
    if (_offline == works) {
      _offline = !works;
      notifyListeners();
    }
    if (works && waiting.isNotEmpty) unawaited(sync());
  }

  /// Sends what waits. Callers at the same time share one round.
  Future<void> sync() =>
      _sending ??= _sync().whenComplete(() => _sending = null);

  Future<void> _sync() async {
    await _load();
    for (final change in waiting) {
      if (_session.status != SessionStatus.signedIn) return;
      if (change.owner != _owner) continue;
      try {
        await _dio().request<dynamic>(
          change.url,
          data: change.data,
          options: Options(
            method: change.method,
            contentType: change.contentType,
            headers: {idHeader: change.id},
          ),
        );
        await discard(change);
      } on DioException catch (e) {
        final status = e.response?.statusCode ?? 0;
        // No connection, signed out, or a server that has trouble: later.
        const later = [401, 408, 425, 429];
        if (status < 400 || status >= 500 || later.contains(status)) return;
        await _refuse(change, serverMessage(e.response?.data) ?? '$status');
      }
    }
  }

  Future<void> _refuse(PendingChange change, String reason) async {
    final refused = change.refused(reason);
    await _store.write(change.id, jsonEncode(refused));
    _changes = [for (final c in _changes) c.id == change.id ? refused : c];
    notifyListeners();
  }

  Future<void> discard(PendingChange change) async {
    await _store.delete(change.id);
    _changes = [
      for (final c in _changes)
        if (c.id != change.id) c,
    ];
    notifyListeners();
  }

  Future<void> _load() => _loading ??= _read();

  Future<void> _read() async {
    try {
      final all = await _store.readAll();
      _changes = [
        for (final id in all.keys.toList()..sort())
          PendingChange.fromJson(jsonDecode(all[id]!) as Map<String, dynamic>),
      ];
      if (_session.status == SessionStatus.signedIn) await _keepOwn();
      if (_changes.isNotEmpty) notifyListeners();
    } on Object catch (e) {
      debugPrint('Could not read the waiting changes: $e');
    }
  }

  Future<void> _onSession() async {
    if (_session.status == SessionStatus.unknown) return;
    await _load();
    if (_session.status == SessionStatus.signedOut) {
      // Without a name nobody knows whether the next user is the same one.
      for (final change in [..._changes]) {
        if (change.owner.isEmpty) await discard(change);
      }
      return;
    }
    await _keepOwn();
    notifyListeners();
    await sync();
  }

  /// Changes of another user must never be sent with this account.
  Future<void> _keepOwn() async {
    for (final change in _changes) {
      if (change.owner != _owner) await _store.delete(change.id);
    }
    _changes = [
      for (final change in _changes)
        if (change.owner == _owner) change,
    ];
  }

  @override
  void dispose() {
    _session.removeListener(_onSession);
    super.dispose();
  }
}
