import 'package:dio/dio.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:shop_app/core/error/failure.dart';
import 'package:shop_app/core/error/result.dart';
import 'package:shop_app/features/products/data/datasources/products_remote_data_source.dart';
import 'package:shop_app/features/products/data/repositories/products_repository_impl.dart';
import 'package:shop_app/features/products/domain/entities/product.dart';
import 'package:shop_app/features/products/domain/entities/get_product_params.dart';

import '../../helpers/fake_adapter.dart';

void main() {
  ProductsRepositoryImpl repository(FakeAdapter adapter) =>
      ProductsRepositoryImpl(
        ProductsRemoteDataSource(
          Dio(BaseOptions(baseUrl: 'https://example.com/'))
            ..httpClientAdapter = adapter,
        ),
      );

  test('getProduct sends the request and reads the response', () async {
    final adapter = FakeAdapter(200, {
      'data': {
        'id': 1,
        'category': {'id': 1, 'name': 'Office'},
        'tags': ['blue'],
        'made_at': '2026-01-15',
        'title': 'Pen',
        'price': 2.5,
        'in_stock': true,
      },
    });

    final result = await repository(adapter)
        .getProduct(const GetProductParams(id: '1'));

    final sent = adapter.sent;
    expect(sent.method, 'GET');
    expect(sent.path, 'products/1');
    final value = (result as Ok<Product>).value;
    expect(value.id, 1);
  });

  test('getProduct gives a failure with the server text', () async {
    final adapter = FakeAdapter(422, {'message': 'not allowed'});

    final result = await repository(adapter)
        .getProduct(const GetProductParams(id: '1'));

    expect(
      result,
      isA<Err<Product>>().having(
        (e) => e.failure,
        'failure',
        isA<ServerFailure>().having((f) => f.message, 'message', 'not allowed'),
      ),
    );
  });
}
