import 'package:flutter_bloc/flutter_bloc.dart';
import 'package:shop_app/core/error/result.dart';
import 'package:shop_app/core/presentation/request_state.dart';
import 'package:shop_app/features/orders/domain/entities/order.dart';
import 'package:shop_app/features/orders/domain/usecases/get_orders.dart';

class GetOrdersCubit extends Cubit<RequestState<List<Order>>> {
  GetOrdersCubit(this._getOrders) : super(const RequestInitial());

  final GetOrders _getOrders;
  int _latest = 0;

  Future<void> load() async {
    final request = ++_latest;
    // Pull to refresh keeps the old data visible.
    if (state is! RequestSuccess<List<Order>>) {
      emit(const RequestLoading());
    }
    final result = await _getOrders();
    // The page was closed, or a newer request is running.
    if (isClosed || request != _latest) return;
    emit(switch (result) {
      Ok(:final value) => RequestSuccess(value),
      Err(:final failure) => RequestFailure(failure),
    });
  }
}
