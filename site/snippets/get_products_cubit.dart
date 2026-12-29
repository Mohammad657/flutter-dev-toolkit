import 'package:flutter_bloc/flutter_bloc.dart';
import 'package:my_shop/core/error/result.dart';
import 'package:my_shop/core/presentation/request_state.dart';
import 'package:my_shop/features/products/domain/entities/product.dart';
import 'package:my_shop/features/products/domain/entities/get_products_params.dart';
import 'package:my_shop/features/products/domain/usecases/get_products.dart';

class GetProductsCubit extends Cubit<RequestState<List<Product>>> {
  GetProductsCubit(this._getProducts) : super(const RequestInitial());

  final GetProducts _getProducts;
  int _latest = 0;

  Future<void> load(GetProductsParams params) async {
    final request = ++_latest;
    // Pull to refresh keeps the old data visible.
    if (state is! RequestSuccess<List<Product>>) {
      emit(const RequestLoading());
    }
    final result = await _getProducts(params);
    // The page was closed, or a newer request is running.
    if (isClosed || request != _latest) return;
    emit(switch (result) {
      Ok(:final value) => RequestSuccess(value),
      Err(:final failure) => RequestFailure(failure),
    });
  }
}
