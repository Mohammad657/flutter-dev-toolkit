import 'dart:convert';

import 'package:dio/dio.dart';
import 'package:shop_app/core/network/api_endpoints.dart';
import 'package:shop_app/core/session/session_manager.dart';
import 'package:shop_app/core/utils/json_reader.dart';

/// Gets a new access token. Parallel callers share one refresh request.
class TokenRefresher {
  TokenRefresher(this._dio, this._session);

  /// Must not use the auth interceptor.
  final Dio _dio;
  final SessionManager _session;

  Future<String?>? _inFlight;
  String? _lastRefreshed;

  /// Reads the `exp` claim of a JWT. False for tokens that are not a JWT.
  bool isExpired(String token) {
    // If a brand-new token looks expired, the device clock is wrong. Rely on
    // the 401 from the server instead of refreshing before every request.
    if (token == _lastRefreshed) return false;
    final expiry = _jwtExpiry(token);
    return expiry != null &&
        DateTime.now().isAfter(expiry.subtract(const Duration(seconds: 10)));
  }

  /// Returns a token to use instead of [staleToken], or null when there is
  /// none. The session ends only if the server rejects the refresh, not when
  /// the network fails.
  Future<String?> refresh(String staleToken) {
    final current = _session.accessToken;
    if (current == null) return Future.value();
    if (current != staleToken) return Future.value(current);
    return _inFlight ??= _refresh(current).whenComplete(() {
      _inFlight = null;
    });
  }

  Future<String?> _refresh(String accessToken) async {
    final refreshToken = _session.refreshToken;
    if (refreshToken == null) {
      await _session.end();
      return null;
    }
    try {
      final response = await _dio.post<dynamic>(
        ApiEndpoints.refreshToken,
        data: {'refresh_token': refreshToken},
      );
      // Signed out, or another user signed in, while waiting.
      if (_session.accessToken != accessToken) return null;

      final newAccess = readString(
        readPath(response.data, const <String>['access_token']),
      );
      if (newAccess == null || newAccess.isEmpty) return null;
      _lastRefreshed = newAccess;
      await _session.updateTokens(
        accessToken: newAccess,
        // Null when the server did not send a new one: the old one stays.
        refreshToken: readString(
          readPath(response.data, const <String>['refresh_token']),
        ),
      );
      return newAccess;
    } on DioException catch (e) {
      final rejected = const [400, 401, 403].contains(e.response?.statusCode);
      if (rejected && _session.accessToken == accessToken) {
        await _session.end();
      }
      return null;
    }
  }

  DateTime? _jwtExpiry(String token) {
    final parts = token.split('.');
    if (parts.length != 3) return null;
    try {
      final payload = jsonDecode(
        utf8.decode(base64Url.decode(base64Url.normalize(parts[1]))),
      );
      final exp = payload is Map<String, dynamic> ? payload['exp'] : null;
      if (exp is! num) return null;
      return DateTime.fromMillisecondsSinceEpoch((exp * 1000).toInt());
    } on FormatException {
      return null;
    }
  }
}
