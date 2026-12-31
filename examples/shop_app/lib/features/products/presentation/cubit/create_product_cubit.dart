import 'package:flutter_bloc/flutter_bloc.dart';
import 'package:shop_app/core/error/result.dart';
import 'package:shop_app/core/presentation/request_state.dart';
import 'package:shop_app/features/products/domain/entities/product.dart';
import 'package:shop_app/features/products/domain/entities/create_product_params.dart';
import 'package:shop_app/features/products/domain/usecases/create_product.dart';

class CreateProductCubit extends Cubit<RequestState<Product>> {
  CreateProductCubit(this._createProduct) : super(const RequestInitial());

  final CreateProduct _createProduct;

  Future<void> submit(CreateProductParams params) async {
    if (state is RequestLoading<Product>) return;
    emit(const RequestLoading());
    final result = await _createProduct(params);
    if (isClosed) return;
    emit(switch (result) {
      Ok(:final value) => RequestSuccess(value),
      Err(:final failure) => RequestFailure(failure),
    });
  }
}
