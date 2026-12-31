import 'package:dio/dio.dart';
import 'package:shop_app/core/error/failure.dart';
import 'package:shop_app/core/offline/offline_interceptor.dart';

/// The server answered 2xx, but the body reports an error or has no token.
class ApiException implements Exception {
  const ApiException([this.message]);

  final String? message;

  @override
  String toString() => 'ApiException: $message';
}

/// Some APIs answer 200 with `success: false` or `status: false`.
void ensureSuccess(Object? data) {
  if (data is Map && (data['success'] == false || data['status'] == false)) {
    throw ApiException(serverMessage(data));
  }
}

Failure mapDioException(DioException e) {
  if (e.error is KeptForLater) return const KeptOffline();
  final response = e.response;
  if (response == null) {
    return switch (e.type) {
      DioExceptionType.connectionTimeout ||
      DioExceptionType.sendTimeout ||
      DioExceptionType.receiveTimeout ||
      DioExceptionType.connectionError => const NetworkFailure(),
      _ => const ServerFailure(),
    };
  }
  final code = response.statusCode ?? 0;
  if (code == 401) {
    return UnauthorizedFailure(message: serverMessage(response.data));
  }
  return ServerFailure(
    statusCode: code,
    // 5xx bodies are technical and not meant for users.
    message: code < 500 ? serverMessage(response.data) : null,
  );
}

/// Finds the error text in the usual places: field errors first, then
/// `message`, `detail`, `error` and similar.
String? serverMessage(Object? data) {
  if (data is! Map) return null;
  const keys = [
    'errors',
    'message',
    'msg',
    'detail',
    'error_description',
    'error',
    'title',
  ];
  for (final key in keys) {
    final text = _firstText(data[key]);
    if (text != null) return text;
  }
  return null;
}

String? _firstText(Object? value) {
  if (value is String) return value.trim().isEmpty ? null : value;
  if (value is Map) {
    return serverMessage(value) ?? _firstOf(value.values);
  }
  if (value is List) return _firstOf(value);
  return null;
}

String? _firstOf(Iterable<dynamic> values) {
  for (final Object? value in values) {
    final text = _firstText(value);
    if (text != null) return text;
  }
  return null;
}
