import 'package:dio/dio.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:shop_app/core/error/failure.dart';
import 'package:shop_app/core/error/result.dart';
import 'package:shop_app/features/orders/data/datasources/orders_remote_data_source.dart';
import 'package:shop_app/features/orders/data/repositories/orders_repository_impl.dart';
import 'package:shop_app/features/orders/domain/entities/order.dart';
import 'package:shop_app/features/orders/domain/entities/create_order_params.dart';

import '../../helpers/fake_adapter.dart';

void main() {
  OrdersRepositoryImpl repository(FakeAdapter adapter) => OrdersRepositoryImpl(
    OrdersRemoteDataSource(
      Dio(BaseOptions(baseUrl: 'https://example.com/'))
        ..httpClientAdapter = adapter,
    ),
  );

  test('createOrder sends the request and reads the response', () async {
    final adapter = FakeAdapter(200, {
      'data': {
        'id': 1,
        'customer': 'Sara',
        'total': 12.5,
        'created_at': '2026-01-15T10:30:00Z',
        'lines': [
          {'product_id': 1, 'title': 'Pen', 'count': 2},
        ],
        'extra': null,
      },
    });

    final result = await repository(
      adapter,
    ).createOrder(const CreateOrderParams(customer: 'customer', note: 'note'));

    final sent = adapter.sent;
    expect(sent.method, 'POST');
    expect(sent.path, 'orders');
    final value = (result as Ok<Order>).value;
    expect(sent.data, {'customer': 'customer', 'note': 'note'});
    expect(value.id, 1);
  });

  test('createOrder gives a failure with the server text', () async {
    final adapter = FakeAdapter(422, {'message': 'not allowed'});

    final result = await repository(
      adapter,
    ).createOrder(const CreateOrderParams(customer: 'customer', note: 'note'));

    expect(
      result,
      isA<Err<Order>>().having(
        (e) => e.failure,
        'failure',
        isA<ServerFailure>().having((f) => f.message, 'message', 'not allowed'),
      ),
    );
  });
}
