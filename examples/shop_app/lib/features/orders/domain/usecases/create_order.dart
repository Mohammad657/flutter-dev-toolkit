import 'package:shop_app/core/error/result.dart';
import 'package:shop_app/features/orders/domain/entities/order.dart';
import 'package:shop_app/features/orders/domain/entities/create_order_params.dart';
import 'package:shop_app/features/orders/domain/repositories/orders_repository.dart';

class CreateOrder {
  const CreateOrder(this._repository);

  final OrdersRepository _repository;

  Future<Result<Order>> call(CreateOrderParams params) =>
      _repository.createOrder(params);
}
