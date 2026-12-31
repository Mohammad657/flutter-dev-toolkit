import 'package:flutter_bloc/flutter_bloc.dart';
import 'package:shop_app/core/error/result.dart';
import 'package:shop_app/core/presentation/request_state.dart';
import 'package:shop_app/features/products/domain/entities/product.dart';
import 'package:shop_app/features/products/domain/entities/get_product_params.dart';
import 'package:shop_app/features/products/domain/usecases/get_product.dart';

class GetProductCubit extends Cubit<RequestState<Product>> {
  GetProductCubit(this._getProduct) : super(const RequestInitial());

  final GetProduct _getProduct;
  int _latest = 0;

  Future<void> load(GetProductParams params) async {
    final request = ++_latest;
    // Pull to refresh keeps the old data visible.
    if (state is! RequestSuccess<Product>) {
      emit(const RequestLoading());
    }
    final result = await _getProduct(params);
    // The page was closed, or a newer request is running.
    if (isClosed || request != _latest) return;
    emit(switch (result) {
      Ok(:final value) => RequestSuccess(value),
      Err(:final failure) => RequestFailure(failure),
    });
  }
}
