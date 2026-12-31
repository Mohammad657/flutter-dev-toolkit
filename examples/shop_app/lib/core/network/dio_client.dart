import 'package:dio/dio.dart';
import 'package:flutter/foundation.dart';
import 'package:shop_app/core/network/api_endpoints.dart';

Dio createDio({Interceptor? authInterceptor, Interceptor? offline}) {
  final dio = Dio(
    BaseOptions(
      baseUrl: ApiEndpoints.baseUrl,
      connectTimeout: const Duration(seconds: 15),
      receiveTimeout: const Duration(seconds: 30),
      headers: {'Accept': 'application/json'},
    ),
  );
  if (authInterceptor != null) dio.interceptors.add(authInterceptor);
  if (offline != null) dio.interceptors.add(offline);
  if (kDebugMode) dio.interceptors.add(_DebugLogInterceptor());
  return dio;
}

/// Logs method, path and status only: headers and bodies hold tokens and
/// passwords.
class _DebugLogInterceptor extends Interceptor {
  @override
  void onResponse(
    Response<dynamic> response,
    ResponseInterceptorHandler handler,
  ) {
    final request = response.requestOptions;
    debugPrint('${request.method} ${request.path} -> ${response.statusCode}');
    handler.next(response);
  }

  @override
  void onError(DioException err, ErrorInterceptorHandler handler) {
    final request = err.requestOptions;
    final result = err.response?.statusCode ?? err.type.name;
    debugPrint('${request.method} ${request.path} -> $result');
    handler.next(err);
  }
}
