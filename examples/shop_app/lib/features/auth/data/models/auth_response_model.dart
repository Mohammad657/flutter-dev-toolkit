import 'package:shop_app/core/error/error_mapper.dart';
import 'package:shop_app/core/utils/json_reader.dart';
import 'package:shop_app/features/auth/data/models/user_model.dart';

class AuthResponseModel {
  const AuthResponseModel({
    required this.accessToken,
    this.refreshToken,
    this.user,
  });

  factory AuthResponseModel.fromSignIn(Object? json) => AuthResponseModel._read(
    json,
    accessPath: const <String>['access_token'],
    refreshPath: const <String>['refresh_token'],
    userPath: const <String>['user'],
  );

  factory AuthResponseModel._read(
    Object? json, {
    required List<String> accessPath,
    List<String>? refreshPath,
    List<String>? userPath,
  }) {
    ensureSuccess(json);
    final access = readString(readPath(json, accessPath));
    if (access == null || access.isEmpty) {
      throw ApiException(serverMessage(json));
    }
    final user = userPath == null ? null : readMap(readPath(json, userPath));
    return AuthResponseModel(
      accessToken: access,
      refreshToken: refreshPath == null
          ? null
          : readString(readPath(json, refreshPath)),
      user: user == null ? null : UserModel.fromJson(user),
    );
  }

  final String accessToken;
  final String? refreshToken;
  final UserModel? user;
}
