import 'dart:convert';

import 'package:dio/dio.dart';
import 'package:shop_app/core/error/error_mapper.dart';
import 'package:shop_app/core/error/failure.dart';
import 'package:shop_app/core/error/result.dart';
import 'package:shop_app/core/session/session_manager.dart';
import 'package:shop_app/features/auth/data/datasources/auth_remote_data_source.dart';
import 'package:shop_app/features/auth/data/models/auth_response_model.dart';
import 'package:shop_app/features/auth/data/models/user_model.dart';
import 'package:shop_app/features/auth/domain/entities/user.dart';
import 'package:shop_app/features/auth/domain/entities/sign_in_params.dart';
import 'package:shop_app/features/auth/domain/repositories/auth_repository.dart';

class AuthRepositoryImpl implements AuthRepository {
  AuthRepositoryImpl(this._remote, this._session);

  final AuthRemoteDataSource _remote;
  final SessionManager _session;

  @override
  User? get currentUser {
    final json = _session.userJson;
    if (json == null) return null;
    return UserModel.fromJson(jsonDecode(json) as Map<String, dynamic>);
  }

  @override
  Future<Result<void>> signIn(SignInParams params) =>
      _guard(() async => _startSession(await _remote.signIn(params)));

  @override
  Future<void> signOut() async {
    try {
      await _remote.signOut().timeout(const Duration(seconds: 5));
    } on Exception {
      // Offline or already expired: still sign out on this device.
    }
    await _session.end();
  }

  Future<void> _startSession(AuthResponseModel response) => _session.start(
    accessToken: response.accessToken,
    refreshToken: response.refreshToken,
    userJson: response.user == null ? null : jsonEncode(response.user),
  );

  Future<Result<void>> _guard(Future<void> Function() action) async {
    try {
      await action();
      return const Ok(null);
    } on DioException catch (e) {
      return Err(mapDioException(e));
    } on ApiException catch (e) {
      return Err(ServerFailure(message: e.message));
    }
  }
}
