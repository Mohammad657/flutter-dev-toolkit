import 'package:dio/dio.dart';
import 'package:shop_app/core/network/api_endpoints.dart';
import 'package:shop_app/features/auth/data/models/auth_response_model.dart';
import 'package:shop_app/features/auth/domain/entities/sign_in_params.dart';

class AuthRemoteDataSource {
  AuthRemoteDataSource({required this.publicDio, required this.dio});

  /// Sends no token.
  final Dio publicDio;
  final Dio dio;

  Future<AuthResponseModel> signIn(SignInParams params) async {
    final response = await publicDio.post<dynamic>(
      ApiEndpoints.signIn,
      data: {'email': params.email, 'password': params.password},
    );
    return AuthResponseModel.fromSignIn(response.data);
  }

  Future<void> signOut() => dio.post<dynamic>(ApiEndpoints.signOut);
}
