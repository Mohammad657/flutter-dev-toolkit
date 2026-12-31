import 'package:flutter_bloc/flutter_bloc.dart';
import 'package:shop_app/core/error/result.dart';
import 'package:shop_app/core/presentation/request_state.dart';
import 'package:shop_app/features/products/domain/entities/delete_product_params.dart';
import 'package:shop_app/features/products/domain/usecases/delete_product.dart';

class DeleteProductCubit extends Cubit<RequestState<void>> {
  DeleteProductCubit(this._deleteProduct) : super(const RequestInitial());

  final DeleteProduct _deleteProduct;

  Future<void> submit(DeleteProductParams params) async {
    if (state is RequestLoading<void>) return;
    emit(const RequestLoading());
    final result = await _deleteProduct(params);
    if (isClosed) return;
    emit(switch (result) {
      Ok() => const RequestSuccess(null),
      Err(:final failure) => RequestFailure(failure),
    });
  }
}
