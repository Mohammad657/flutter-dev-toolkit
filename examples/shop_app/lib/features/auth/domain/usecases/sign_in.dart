import 'package:shop_app/core/error/result.dart';
import 'package:shop_app/features/auth/domain/entities/sign_in_params.dart';
import 'package:shop_app/features/auth/domain/repositories/auth_repository.dart';

class SignIn {
  const SignIn(this._repository);

  final AuthRepository _repository;

  Future<Result<void>> call(SignInParams params) => _repository.signIn(params);
}
