import 'package:dio/dio.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:shop_app/core/error/failure.dart';
import 'package:shop_app/core/error/result.dart';
import 'package:shop_app/features/products/data/datasources/products_remote_data_source.dart';
import 'package:shop_app/features/products/data/repositories/products_repository_impl.dart';

import 'package:shop_app/features/products/domain/entities/delete_product_params.dart';

import '../../helpers/fake_adapter.dart';

void main() {
  ProductsRepositoryImpl repository(FakeAdapter adapter) =>
      ProductsRepositoryImpl(
        ProductsRemoteDataSource(
          Dio(BaseOptions(baseUrl: 'https://example.com/'))
            ..httpClientAdapter = adapter,
        ),
      );

  test('deleteProduct sends the request and reads the response', () async {
    final adapter = FakeAdapter(200, <String, dynamic>{});

    final result = await repository(adapter)
        .deleteProduct(const DeleteProductParams(id: '1'));

    final sent = adapter.sent;
    expect(sent.method, 'DELETE');
    expect(sent.path, 'products/1');
    expect(result, isA<Ok<void>>());
  });

  test('deleteProduct gives a failure with the server text', () async {
    final adapter = FakeAdapter(422, {'message': 'not allowed'});

    final result = await repository(adapter)
        .deleteProduct(const DeleteProductParams(id: '1'));

    expect(
      result,
      isA<Err<void>>().having(
        (e) => e.failure,
        'failure',
        isA<ServerFailure>().having((f) => f.message, 'message', 'not allowed'),
      ),
    );
  });
}
