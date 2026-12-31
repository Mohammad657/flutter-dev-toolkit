import 'package:flutter_bloc/flutter_bloc.dart';
import 'package:shop_app/core/error/result.dart';
import 'package:shop_app/core/presentation/request_state.dart';
import 'package:shop_app/features/orders/domain/entities/order.dart';
import 'package:shop_app/features/orders/domain/entities/create_order_params.dart';
import 'package:shop_app/features/orders/domain/usecases/create_order.dart';

class CreateOrderCubit extends Cubit<RequestState<Order>> {
  CreateOrderCubit(this._createOrder) : super(const RequestInitial());

  final CreateOrder _createOrder;

  Future<void> submit(CreateOrderParams params) async {
    if (state is RequestLoading<Order>) return;
    emit(const RequestLoading());
    final result = await _createOrder(params);
    if (isClosed) return;
    emit(switch (result) {
      Ok(:final value) => RequestSuccess(value),
      Err(:final failure) => RequestFailure(failure),
    });
  }
}
