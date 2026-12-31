import 'package:shop_app/core/error/result.dart';
import 'package:shop_app/features/products/domain/entities/delete_product_params.dart';
import 'package:shop_app/features/products/domain/repositories/products_repository.dart';

class DeleteProduct {
  const DeleteProduct(this._repository);

  final ProductsRepository _repository;

  Future<Result<void>> call(DeleteProductParams params) =>
      _repository.deleteProduct(params);
}
