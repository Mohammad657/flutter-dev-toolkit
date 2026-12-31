import 'package:flutter_test/flutter_test.dart';
import 'package:shop_app/core/error/error_mapper.dart';
import 'package:shop_app/features/auth/data/models/auth_response_model.dart';

void main() {
  test('reads the tokens of a sign-in response', () {
    final model = AuthResponseModel.fromSignIn({
      'access_token': 'access-1',
      'refresh_token': 'refresh-1',
    });

    expect(model.accessToken, 'access-1');
    expect(model.refreshToken, 'refresh-1');
  });

  test('a response without a token is an error with the server text', () {
    expect(
      () => AuthResponseModel.fromSignIn({'message': 'blocked'}),
      throwsA(
        isA<ApiException>().having((e) => e.message, 'message', 'blocked'),
      ),
    );
  });
}
