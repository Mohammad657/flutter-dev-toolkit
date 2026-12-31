import 'package:dio/dio.dart';
import 'package:shop_app/core/network/token_refresher.dart';
import 'package:shop_app/core/session/session_manager.dart';

/// Where the server looks for the credential of the session.
const authHeader = 'Authorization';
const authPrefix = 'Bearer ';

/// False for a full URL of another server, which must never see the token.
bool _isApi(RequestOptions options) {
  final api = Uri.parse(options.baseUrl);
  final uri = options.uri;
  return uri.scheme == api.scheme &&
      uri.host == api.host &&
      uri.port == api.port;
}

/// Adds the access token to each request. When the token has expired, gets a
/// new one through [TokenRefresher] and sends the request again once.
class DioInterceptor extends Interceptor {
  DioInterceptor(this._session, this._refresher, this._retryDio);

  final SessionManager _session;
  final TokenRefresher _refresher;

  /// Has no auth interceptor, so a retried request cannot loop.
  final Dio _retryDio;

  @override
  Future<void> onRequest(
    RequestOptions options,
    RequestInterceptorHandler handler,
  ) async {
    if (!_isApi(options)) {
      handler.next(options);
      return;
    }
    var token = _session.accessToken;
    if (token != null && _refresher.isExpired(token)) {
      // When offline this gives null and the old token is still there.
      token = await _refresher.refresh(token) ?? _session.accessToken;
    }
    if (token != null) options.headers[authHeader] = '$authPrefix$token';
    handler.next(options);
  }

  @override
  Future<void> onError(
    DioException err,
    ErrorInterceptorHandler handler,
  ) async {
    final request = err.requestOptions;
    final sent = request.headers[authHeader];
    if (err.response?.statusCode != 401 ||
        !_isApi(request) ||
        sent is! String ||
        !sent.startsWith(authPrefix)) {
      handler.next(err);
      return;
    }

    final token = await _refresher.refresh(sent.substring(authPrefix.length));
    if (token == null) {
      handler.next(err);
      return;
    }

    request.headers[authHeader] = '$authPrefix$token';
    final body = request.data;
    // A FormData can be sent only once.
    if (body is FormData) request.data = body.clone();
    try {
      handler.resolve(await _retryDio.fetch<dynamic>(request));
    } on DioException catch (e) {
      handler.next(e);
    }
  }
}
