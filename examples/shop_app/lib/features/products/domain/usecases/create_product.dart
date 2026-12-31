import 'package:shop_app/core/error/result.dart';
import 'package:shop_app/features/products/domain/entities/product.dart';
import 'package:shop_app/features/products/domain/entities/create_product_params.dart';
import 'package:shop_app/features/products/domain/repositories/products_repository.dart';

class CreateProduct {
  const CreateProduct(this._repository);

  final ProductsRepository _repository;

  Future<Result<Product>> call(CreateProductParams params) =>
      _repository.createProduct(params);
}
