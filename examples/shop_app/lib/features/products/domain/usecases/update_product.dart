import 'package:shop_app/core/error/result.dart';
import 'package:shop_app/features/products/domain/entities/product.dart';
import 'package:shop_app/features/products/domain/entities/update_product_params.dart';
import 'package:shop_app/features/products/domain/repositories/products_repository.dart';

class UpdateProduct {
  const UpdateProduct(this._repository);

  final ProductsRepository _repository;

  Future<Result<Product>> call(UpdateProductParams params) =>
      _repository.updateProduct(params);
}
