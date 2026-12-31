import 'package:flutter_bloc/flutter_bloc.dart';
import 'package:shop_app/core/error/result.dart';
import 'package:shop_app/core/presentation/request_state.dart';
import 'package:shop_app/features/products/domain/entities/product.dart';
import 'package:shop_app/features/products/domain/entities/update_product_params.dart';
import 'package:shop_app/features/products/domain/usecases/update_product.dart';

class UpdateProductCubit extends Cubit<RequestState<Product>> {
  UpdateProductCubit(this._updateProduct) : super(const RequestInitial());

  final UpdateProduct _updateProduct;

  Future<void> submit(UpdateProductParams params) async {
    if (state is RequestLoading<Product>) return;
    emit(const RequestLoading());
    final result = await _updateProduct(params);
    if (isClosed) return;
    emit(switch (result) {
      Ok(:final value) => RequestSuccess(value),
      Err(:final failure) => RequestFailure(failure),
    });
  }
}
