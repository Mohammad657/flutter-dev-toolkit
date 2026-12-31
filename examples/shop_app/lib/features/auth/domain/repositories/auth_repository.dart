import 'package:shop_app/core/error/result.dart';
import 'package:shop_app/features/auth/domain/entities/sign_in_params.dart';
import 'package:shop_app/features/auth/domain/entities/user.dart';

abstract interface class AuthRepository {
  /// The user that came with the last sign-in, or null.
  User? get currentUser;

  Future<Result<void>> signIn(SignInParams params);
  Future<void> signOut();
}
