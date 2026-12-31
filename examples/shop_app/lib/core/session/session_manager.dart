import 'package:flutter/foundation.dart';
import 'package:shop_app/core/storage/secure_store.dart';

enum SessionStatus { unknown, signedIn, signedOut }

/// The single source of truth for the signed-in state. The router listens to
/// it and moves between the auth pages and the app.
class SessionManager extends ChangeNotifier {
  SessionManager(this._store);

  static const _accessKey = 'access_token';
  static const _refreshKey = 'refresh_token';
  static const _userKey = 'user';

  final SecureStore _store;

  SessionStatus _status = SessionStatus.unknown;
  String? _accessToken;
  String? _refreshToken;
  String? _userJson;

  SessionStatus get status => _status;
  String? get accessToken => _accessToken;
  String? get refreshToken => _refreshToken;
  String? get userJson => _userJson;

  /// Reads the saved session. Call once at startup.
  Future<void> restore() async {
    try {
      final access = await _store.read(_accessKey);
      final refresh = await _store.read(_refreshKey);
      final user = await _store.read(_userKey);
      _accessToken = access;
      _refreshToken = refresh;
      _userJson = user;
    } on Exception catch (e) {
      // For example, the encryption key was lost after a device restore.
      debugPrint('Could not read the session: $e');
    }
    _setStatus(
      _accessToken == null ? SessionStatus.signedOut : SessionStatus.signedIn,
    );
  }

  Future<void> start({
    required String accessToken,
    String? refreshToken,
    String? userJson,
  }) async {
    _accessToken = accessToken;
    _refreshToken = refreshToken;
    _userJson = userJson;
    await _save(_accessKey, accessToken);
    await _save(_refreshKey, refreshToken);
    await _save(_userKey, userJson);
    _setStatus(SessionStatus.signedIn);
  }

  /// Keeps the old refresh token when [refreshToken] is null.
  Future<void> updateTokens({
    required String accessToken,
    String? refreshToken,
  }) async {
    _accessToken = accessToken;
    if (refreshToken != null) _refreshToken = refreshToken;
    await _save(_accessKey, accessToken);
    if (refreshToken != null) await _save(_refreshKey, refreshToken);
  }

  Future<void> end() async {
    _accessToken = null;
    _refreshToken = null;
    _userJson = null;
    await _save(_accessKey, null);
    await _save(_refreshKey, null);
    await _save(_userKey, null);
    _setStatus(SessionStatus.signedOut);
  }

  /// A storage error must not block requests: the session goes on in memory.
  Future<void> _save(String key, String? value) async {
    try {
      if (value == null) {
        await _store.delete(key);
      } else {
        await _store.write(key, value);
      }
    } on Exception catch (e) {
      debugPrint('Could not save $key: $e');
    }
  }

  void _setStatus(SessionStatus value) {
    if (_status == value) return;
    _status = value;
    notifyListeners();
  }
}
