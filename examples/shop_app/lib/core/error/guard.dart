import 'package:dio/dio.dart';
import 'package:shop_app/core/error/error_mapper.dart';
import 'package:shop_app/core/error/failure.dart';
import 'package:shop_app/core/error/result.dart';

/// Runs a request and turns its exceptions into a [Failure].
Future<Result<T>> guard<T>(Future<T> Function() action) async {
  try {
    return Ok(await action());
  } on DioException catch (e) {
    return Err(mapDioException(e));
  } on ApiException catch (e) {
    return Err(ServerFailure(message: e.message));
  }
}
